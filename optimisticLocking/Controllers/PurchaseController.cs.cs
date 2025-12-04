using Microsoft.AspNetCore.Mvc;
using optimisticLocking.Data.Dtos.RedisPurchase;
using optimisticLocking.Services;

namespace optimisticLocking.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchaseController : ControllerBase
{
    private readonly IRedisPurchaseService _purchaseService;
    private readonly ILogger<PurchaseController> _logger;

    public PurchaseController(
        IRedisPurchaseService purchaseService,
        ILogger<PurchaseController> logger)
    {
        _purchaseService = purchaseService;
        _logger = logger;
    }

    [HttpPost("acquire-right")]
    public async Task<IActionResult> AcquirePurchaseRight([FromBody] AcquirePurchaseRightRequest request)
    {
        var result = await _purchaseService.AcquirePurchaseRightAsync(
            request.ProductId, request.Quantity);

        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("purchase")]
    public async Task<IActionResult> CompletePurchase([FromBody] PurchaseRequest request)
    {
        var result = await _purchaseService.CompletePurchaseAsync(request);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("cache-all")]
    public async Task<IActionResult> CacheAllProducts()
    {
        var result = await _purchaseService.CacheAllProductsAsync();
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("clear-cache")]
    public async Task<IActionResult> ClearAllCache()
    {
        var result = await _purchaseService.ClearAllProductCacheAsync();
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
