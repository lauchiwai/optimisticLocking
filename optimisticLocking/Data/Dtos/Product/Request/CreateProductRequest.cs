namespace optimisticLocking.Data.Dtos.Product.Request;

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Price { get; set; }
    public int Stock { get; set; }
}