using Microsoft.AspNetCore.Mvc;
using optimisticLocking.Data.Dtos;
using optimisticLocking.Data.Dtos.Product.Request;
using optimisticLocking.Models;
using optimisticLocking.Services;

namespace Controllers.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<Result<List<Product>>>> GetAllProducts()
    {
        var result = await _productService.GetProductsAsync();
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Result<Product>>> GetProductById(int id)
    {
        var result = await _productService.GetProductAsync(id);
        return Ok(result);
    }

    [HttpPost("create")]
    public async Task<ActionResult<Result<Product>>> CreateNewProduct([FromBody] CreateProductRequest request)
    {
        var result = await _productService.CreateProductAsync(request);
        return Ok(result);
    }

    [HttpPut("update")]
    public async Task<ActionResult<Result>> UpdateExistingProduct([FromBody] UpdateProductRequest request)
    {
        var result = await _productService.UpdateProductAsync(request);
        return Ok(result);
    }

    [HttpDelete("delete/{id}")]
    public async Task<ActionResult<Result>> RemoveProduct(int id)
    {
        var result = await _productService.DeleteProductAsync(id);
        return Ok(result);
    }

    [HttpPost("stock/reduce")]
    public async Task<ActionResult<Result<Product>>> ReduceProductStock([FromBody] DeductStockRequest request)
    {
        var result = await _productService.DeductStockAsync(request);
        return Ok(result);
    }
}