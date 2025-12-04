public class PurchaseRightInfo
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int ProductPrice { get; set; }
    public int Quantity { get; set; }
    public DateTime AcquiredAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string PurchaseToken { get; set; } = string.Empty;
    public int ProductVersion { get; set; } 
}