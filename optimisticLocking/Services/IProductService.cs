using optimisticLocking.Data.Dtos;
using optimisticLocking.Data.Dtos.Product.Request;
using optimisticLocking.Models;

namespace optimisticLocking.Services
{
    public interface IProductService
    {
        Task<Result<List<Product>>> GetProductsAsync();
        Task<Result<Product>> GetProductAsync(int id);
        Task<Result<Product>> CreateProductAsync(CreateProductRequest request);
        Task<Result> UpdateProductAsync(UpdateProductRequest request);
        Task<Result> DeleteProductAsync(int id);
        Task<Result<Product>> DeductStockAsync(DeductStockRequest request);
    }
}