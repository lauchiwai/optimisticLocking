namespace optimisticLocking.Data.Dtos.RedisPurchase;

public class AcquirePurchaseRightRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
