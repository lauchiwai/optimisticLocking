namespace optimisticLocking.Data.Dtos.RedisPurchase;

public class CachedProduct
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Price { get; set; }
    public int Stock { get; set; }
    public int Version { get; set; }
}