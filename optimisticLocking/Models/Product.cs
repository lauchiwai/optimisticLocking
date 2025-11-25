namespace optimisticLocking.Models;

public class Product
{
    public int ProductId { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public int Price { get; set; }

    public int Stock { get; set; }

    public int Version { get; set; }
}
