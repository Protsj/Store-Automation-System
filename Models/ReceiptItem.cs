namespace StoreAutomatization.Models;

/// <summary>
/// Represents a single line item (product, quantity, and unit price snapshot) inside a receipt.
/// </summary>
public class ReceiptItem : BaseEntity
{
    public int receipt_id { get; set; }
    public int product_id { get; set; }
    public int count { get; set; }
    public decimal price { get; set; }
}
