namespace optimisticLocking.Data.Dtos.Product.Request;

public class DeductStockRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public int ExpectedVersion { get; set; }  
}