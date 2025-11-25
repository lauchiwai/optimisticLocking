namespace optimisticLocking.Data.Dtos.Product.Request;

public class UpdateProductRequest
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Price { get; set; }
    public int Stock { get; set; }
    public int Version { get; set; } 
}