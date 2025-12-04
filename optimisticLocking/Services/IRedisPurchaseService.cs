using optimisticLocking.Data.Dtos;
using optimisticLocking.Data.Dtos.RedisPurchase;

namespace optimisticLocking.Services;

public interface IRedisPurchaseService
{
    Task<Result<PurchaseRightInfo>> AcquirePurchaseRightAsync(int productId, int quantity);
    Task<Result> CacheAllProductsAsync();
    Task<Result> ClearAllProductCacheAsync();
    Task<Result> CacheSingleProductAsync(int productId);
    Task<Result<PurchaseResult>> CompletePurchaseAsync(PurchaseRequest request);
}