namespace optimisticLocking.Data.Dtos.RedisPurchase;

public class PurchaseResult
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public int TotalPrice { get; set; }
    public int RemainingStock { get; set; }
    public DateTime PurchasedAt { get; set; }
}