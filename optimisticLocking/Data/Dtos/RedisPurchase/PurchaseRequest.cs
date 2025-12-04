namespace optimisticLocking.Data.Dtos.RedisPurchase;

public class PurchaseRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string PurchaseToken { get; set; } = string.Empty;
}
