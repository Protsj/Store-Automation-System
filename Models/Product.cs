namespace StoreAutomatization.Models;

/// <summary>
/// Represents a store product with stock quantity, unit price, and nutritional/storage details.
/// </summary>
public class Product : BaseEntity
{
    public int category_id { get; set; }
    public string name { get; set; }
	public int count { get; set; }
    public decimal price { get; set; }

    // Extended product specification (composition, calories, storage conditions)
    public ProductInfo info { get; private set; }

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Attaches or updates extended nutritional and storage metadata for the product.
    /// </summary>
    public void SetInfo(string compositions, int calories, string storage_conditions)
    {
        this.info = new ProductInfo
        {
            product_id = this.id,
            compositions = compositions,
            calories = calories,
            storage_conditions = storage_conditions
        };
    }
}
