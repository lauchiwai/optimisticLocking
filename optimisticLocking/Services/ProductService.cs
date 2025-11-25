using Microsoft.EntityFrameworkCore;
using optimisticLocking.Data.Dtos;
using optimisticLocking.Data.Dtos.Product.Request;
using optimisticLocking.Models;

namespace optimisticLocking.Services;

public class ProductService : IProductService
{
    private readonly Context _context;
    private readonly ILogger<ProductService> _logger;

    public ProductService(Context context, ILogger<ProductService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<List<Product>>> GetProductsAsync()
    {
        try
        {
            var products = await _context.Products.ToListAsync();
            return Result<List<Product>>.Success(products, "Products retrieved successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get products");
            return Result<List<Product>>.Failure($"Error retrieving products: {ex.Message}");
        }
    }

    public async Task<Result<Product>> GetProductAsync(int id)
    {
        try
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return Result<Product>.Failure("Product not found.");
            }
            return Result<Product>.Success(product, "Product retrieved successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get product: {ProductId}", id);
            return Result<Product>.Failure($"Error retrieving product: {ex.Message}");
        }
    }

    public async Task<Result<Product>> CreateProductAsync(CreateProductRequest request)
    {
        try
        {
            var product = new Product
            {
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                Stock = request.Stock,
                Version = 1
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Product created: {ProductId} - {ProductName}", product.ProductId, product.Name);
            return Result<Product>.Success(product, "Product created successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create product: {ProductName}", request.Name);
            return Result<Product>.Failure($"Error creating product: {ex.Message}");
        }
    }

    public async Task<Result> UpdateProductAsync(UpdateProductRequest request)
    {
        try
        {
            var existingProduct = await _context.Products.FindAsync(request.ProductId);
            if (existingProduct == null)
            {
                return Result.Failure("Product not found.");
            }

            if (existingProduct.Version != request.Version)
            {
                return Result.Failure($"Concurrency conflict: Current version: {existingProduct.Version}, Your version: {request.Version}");
            }

            existingProduct.Name = request.Name;
            existingProduct.Description = request.Description;
            existingProduct.Price = request.Price;
            existingProduct.Stock = request.Stock;
            existingProduct.Version++;

            await _context.SaveChangesAsync();
            return Result.Success("Product updated successfully.");
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogError(ex, "Concurrency conflict: {ProductId}", request.ProductId);
            return Result.Failure($"Concurrency conflict during update: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update product: {ProductId}", request.ProductId);
            return Result.Failure($"Error updating product: {ex.Message}");
        }
    }

    public async Task<Result> DeleteProductAsync(int id)
    {
        try
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return Result.Failure("Product not found.");
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return Result.Success("Product deleted successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete product: {ProductId}", id);
            return Result.Failure($"Error deleting product: {ex.Message}");
        }
    }

    public async Task<Result<Product>> DeductStockAsync(DeductStockRequest request)
    {
        const int maxRetries = 3;
        const int timeoutSeconds = 5;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
                var result = await ExecuteDeductStockWithRetryAsync(request, timeoutCts.Token);

                if (attempt > 1)
                {
                    _logger.LogInformation("Retry successful on attempt {Attempt}", attempt);
                }

                return result;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning("Concurrency conflict on attempt {Attempt}/{MaxRetries}", attempt, maxRetries);

                if (attempt == maxRetries)
                {
                    _logger.LogError(ex, "All retry attempts failed due to concurrency conflicts");
                    return Result<Product>.Failure($"Operation failed after {maxRetries} attempts due to concurrency conflicts");
                }

                await Task.Delay(TimeSpan.FromSeconds(1));
            }
            catch (OperationCanceledException)
            {
                _logger.LogError("Operation timeout on attempt {Attempt}", attempt);
                return Result<Product>.Failure("Operation timed out");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error on attempt {Attempt}", attempt);
                return Result<Product>.Failure($"Operation failed: {ex.Message}");
            }
        }

        return Result<Product>.Failure("Unexpected error in retry logic");
    }

    private async Task<Result<Product>> ExecuteDeductStockWithRetryAsync(DeductStockRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var product = await _context.Products
                .Where(p => p.ProductId == request.ProductId)
                .FirstOrDefaultAsync(cancellationToken);

            if (product == null)
            {
                await transaction.RollbackAsync();
                return Result<Product>.Failure("Product not found.");
            }

            if (product.Version != request.ExpectedVersion)
            {
                await transaction.RollbackAsync();
                return Result<Product>.Failure($"Concurrency conflict: Current version: {product.Version}, Expected: {request.ExpectedVersion}");
            }

            if (product.Stock < request.Quantity)
            {
                await transaction.RollbackAsync();
                return Result<Product>.Failure($"Insufficient stock. Available: {product.Stock}, Requested: {request.Quantity}");
            }

            product.Stock -= request.Quantity;
            product.Version++;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<Product>.Success(product, "Stock deducted successfully.");
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            throw;
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}