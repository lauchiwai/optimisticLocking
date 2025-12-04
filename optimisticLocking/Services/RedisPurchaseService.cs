using optimisticLocking.Data.Dtos;
using optimisticLocking.Data.Dtos.Product.Request;
using optimisticLocking.Data.Dtos.RedisPurchase;
using optimisticLocking.Models;
using StackExchange.Redis;
using System.Text.Json;

namespace optimisticLocking.Services;

public class RedisPurchaseService : IRedisPurchaseService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisPurchaseService> _logger;
    private readonly IProductService _productService;

    public RedisPurchaseService(
        IConnectionMultiplexer redis,
        ILogger<RedisPurchaseService> logger,
        IProductService productService)
    {
        _redis = redis;
        _logger = logger;
        _productService = productService;
    }


    public async Task<Result<PurchaseRightInfo>> AcquirePurchaseRightAsync(int productId, int quantity)
    {
        var db = _redis.GetDatabase();
        var stockKey = $"stock:{productId}";

        try
        {
            // 1. First ensure product information is synchronized to Redis
            var product = await GetAndCacheProductInfoAsync(productId);
            if (product == null)
            {
                return Result<PurchaseRightInfo>.Failure("Product does not exist");
            }

            // 2. Check if stock is sufficient
            if (product.Stock < quantity)
            {
                return Result<PurchaseRightInfo>.Failure($"Insufficient stock. Available: {product.Stock}, Required: {quantity}");
            }

            // 3. Atomically deduct Redis stock
            var remainingStock = (long)await db.StringDecrementAsync(stockKey, quantity);

            if (remainingStock < 0)
            {
                // Insufficient stock, restore stock
                await db.StringIncrementAsync(stockKey, quantity);
                return Result<PurchaseRightInfo>.Failure("Insufficient stock");
            }

            // 4. Generate purchase right (including version number)
            var purchaseToken = Guid.NewGuid().ToString();
            var purchaseInfo = new PurchaseRightInfo
            {
                ProductId = productId,
                ProductName = product.Name,
                ProductPrice = product.Price,
                Quantity = quantity,
                AcquiredAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                PurchaseToken = purchaseToken,
                ProductVersion = product.Version // Save current version number
            };

            // 5. Save purchase right to Redis
            var purchaseKey = $"purchase:{purchaseToken}";
            var purchaseJson = JsonSerializer.Serialize(purchaseInfo);
            await db.StringSetAsync(purchaseKey, purchaseJson, TimeSpan.FromMinutes(5));

            _logger.LogInformation(
                "Purchase right acquired successfully: Product {ProductId}, Quantity {Quantity}, Version {Version}, Remaining stock {RemainingStock}",
                productId, quantity, product.Version, remainingStock);

            return Result<PurchaseRightInfo>.Success(purchaseInfo, "Purchase right acquired successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error acquiring purchase right: Product {ProductId}", productId);
            return Result<PurchaseRightInfo>.Failure($"Failed to acquire purchase right: {ex.Message}");
        }
    }

    public async Task<Result<PurchaseResult>> CompletePurchaseAsync(PurchaseRequest request)
    {
        var db = _redis.GetDatabase();

        try
        {
            // 1. Verify purchase right
            var purchaseKey = $"purchase:{request.PurchaseToken}";
            var purchaseJson = await db.StringGetAsync(purchaseKey);

            if (purchaseJson.IsNullOrEmpty)
            {
                return Result<PurchaseResult>.Failure("Purchase right does not exist or has expired");
            }

            var purchaseInfo = JsonSerializer.Deserialize<PurchaseRightInfo>(purchaseJson!);
            if (purchaseInfo == null)
            {
                return Result<PurchaseResult>.Failure("Purchase right information format error");
            }

            // 2. Check if purchase right has expired
            if (purchaseInfo.ExpiresAt < DateTime.UtcNow)
            {
                await db.KeyDeleteAsync(purchaseKey);
                // Restore Redis stock
                var stockKey = $"stock:{request.ProductId}";
                await db.StringIncrementAsync(stockKey, request.Quantity);
                return Result<PurchaseResult>.Failure("Purchase right has expired");
            }

            // 3. Verify purchase information
            if (purchaseInfo.ProductId != request.ProductId || purchaseInfo.Quantity != request.Quantity)
            {
                return Result<PurchaseResult>.Failure("Purchase information does not match");
            }

            // 4. Update database stock (pass correct version number)
            var deductResult = await _productService.DeductStockAsync(new DeductStockRequest
            {
                ProductId = request.ProductId,
                Quantity = request.Quantity,
                ExpectedVersion = purchaseInfo.ProductVersion // Pass saved version number
            });

            // 5. Clean up purchase right
            await db.KeyDeleteAsync(purchaseKey);

            if (deductResult.IsSuccess)
            {
                var product = deductResult.Data;

                // 6. Update Redis product cache to synchronize latest status
                await CacheSingleProductAsync(request.ProductId);

                var purchaseResult = new PurchaseResult
                {
                    ProductId = request.ProductId,
                    Quantity = request.Quantity,
                    TotalPrice = purchaseInfo.ProductPrice * request.Quantity,
                    RemainingStock = product.Stock,
                    PurchasedAt = DateTime.UtcNow
                };

                _logger.LogInformation(
                    "Purchase successful: Product {ProductId}, Quantity {Quantity}, Total price {TotalPrice}, New version {NewVersion}",
                    request.ProductId, request.Quantity, purchaseResult.TotalPrice, product.Version);

                return Result<PurchaseResult>.Success(purchaseResult, "Purchase successful");
            }
            else
            {
                // Database update failed, restore Redis stock
                var stockKey = $"stock:{request.ProductId}";
                await db.StringIncrementAsync(stockKey, request.Quantity);

                _logger.LogWarning(
                    "Purchase failed: Product {ProductId}, Error: {Error}",
                    request.ProductId, deductResult.Message);

                return Result<PurchaseResult>.Failure($"Purchase failed: {deductResult.Message}");
            }
        }
        catch (Exception ex)
        {
            await db.KeyDeleteAsync($"purchase:{request.PurchaseToken}");
            _logger.LogError(ex, "Error during purchase process: Product {ProductId}", request.ProductId);
            return Result<PurchaseResult>.Failure($"Error during purchase process: {ex.Message}");
        }
    }
    public async Task<Result> CacheAllProductsAsync()
    {
        var db = _redis.GetDatabase();

        try
        {
            var productsResult = await _productService.GetProductsAsync();
            if (!productsResult.IsSuccess)
            {
                return Result.Failure("Unable to get product data from database");
            }

            foreach (var product in productsResult.Data)
            {
                await CacheProductToRedisAsync(db, product);
            }

            _logger.LogInformation("Successfully cached all products to Redis, total {Count} products", productsResult.Data.Count);
            return Result.Success($"Successfully cached {productsResult.Data.Count} products");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching all products");
            return Result.Failure($"Failed to cache all products: {ex.Message}");
        }
    }

    public async Task<Result> CacheSingleProductAsync(int productId)
    {
        var db = _redis.GetDatabase();

        try
        {
            var productResult = await _productService.GetProductAsync(productId);
            if (!productResult.IsSuccess)
            {
                return Result.Failure("Product does not exist");
            }

            await CacheProductToRedisAsync(db, productResult.Data);
            return Result.Success("Product cached successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching single product: Product {ProductId}", productId);
            return Result.Failure($"Failed to cache product: {ex.Message}");
        }
    }

    public async Task<Result> ClearAllProductCacheAsync()
    {
        try
        {
            var db = _redis.GetDatabase();
            var endpoints = _redis.GetEndPoints();
            var server = _redis.GetServer(endpoints.First());

            var productKeys = server.Keys(pattern: "product:*").ToArray();
            var stockKeys = server.Keys(pattern: "stock:*").ToArray();
            var purchaseKeys = server.Keys(pattern: "purchase:*").ToArray();

            var allKeys = productKeys.Concat(stockKeys).Concat(purchaseKeys).ToArray();

            if (allKeys.Length == 0)
            {
                return Result.Success("No cache to clean");
            }

            var deletedCount = await db.KeyDeleteAsync(allKeys);
            return Result.Success($"Successfully cleared {deletedCount} cache items");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing cache");
            return Result.Failure($"Failed to clear cache: {ex.Message}");
        }
    }

    private async Task<Product?> GetAndCacheProductInfoAsync(int productId)
    {
        var db = _redis.GetDatabase();
        var productKey = $"product:{productId}";

        // First get from Redis cache
        var productJson = await db.StringGetAsync(productKey);
        if (!productJson.IsNullOrEmpty)
        {
            var cachedProduct = JsonSerializer.Deserialize<CachedProduct>(productJson!);
            if (cachedProduct != null)
            {
                return new Product
                {
                    ProductId = cachedProduct.ProductId,
                    Name = cachedProduct.Name,
                    Price = cachedProduct.Price,
                    Stock = cachedProduct.Stock,
                    Version = cachedProduct.Version
                };
            }
        }

        // Get from database and update cache
        var productResult = await _productService.GetProductAsync(productId);
        if (productResult.IsSuccess)
        {
            await CacheProductToRedisAsync(db, productResult.Data);
            return productResult.Data;
        }

        return null;
    }

    private async Task CacheProductToRedisAsync(IDatabase db, Product product)
    {
        var productKey = $"product:{product.ProductId}";
        var stockKey = $"stock:{product.ProductId}";

        var productJson = JsonSerializer.Serialize(new CachedProduct
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Price = product.Price,
            Stock = product.Stock,
            Version = product.Version
        });

        await db.StringSetAsync(productKey, productJson, TimeSpan.FromHours(1));
        await db.StringSetAsync(stockKey, product.Stock, TimeSpan.FromHours(1));
    }
}