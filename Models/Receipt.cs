namespace StoreAutomatization.Models;

/// <summary>
/// Represents a fiscal receipt linking a customer, a shop, line items, and payment state.
/// </summary>
public class Receipt : BaseEntity
{
	public int customer_id { get; set; }
	public int shop_id { get; set; }
    public ReceiptState state { get; private set; } = ReceiptState.Open;
    public DateTime time { get; set; }
    public List<ReceiptItem> items { get; set; } = new List<ReceiptItem>();
	public Customer? customer { get; set; }
	public Shop? shop { get; set; }

    /////////////////////////////////////////////////////////////////////////////////
    // STATE INITIALIZATION
    /////////////////////////////////////////////////////////////////////////////////
    
    /// <summary>
    /// Restores the persisted receipt status when loading records from the database.
    /// </summary>
    public void SetStateFromDb(ReceiptState dbState) => state = dbState;

    /////////////////////////////////////////////////////////////////////////////////
    // LINE ITEM MANAGEMENT
    /////////////////////////////////////////////////////////////////////////////////
    
    /// <summary>
    /// Adds a product to an open receipt or increments its quantity if already present.
    /// </summary>
    public void AddItem(int productId, int count, decimal price)
	{
		if (state != ReceiptState.Open)
			throw new InvalidOperationException("Неможливо додати товар: чек вже закритий або скасований.");
		if(count <= 0)
            throw new ArgumentException("Кількість має бути більшою за 0.");

		var existing = items.FirstOrDefault(i => i.product_id == productId);
        if (existing != null)
        {
            existing.count += count;
            existing.price = price;
            return;
        }

        var newItem = new ReceiptItem
		{
			id = items.Count + 1,
			receipt_id = this.id,
			product_id = productId,
			count = count,
			price = price
		};
		items.Add(newItem);
	}

    /// <summary>
    /// Decreases the quantity of a product in an open receipt or removes the line item completely.
    /// </summary>
    public int RemoveOrDecreaseItem(int productId, int countToRemove)
    {
        if (state != ReceiptState.Open)
            throw new InvalidOperationException("Неможливо змінити чек: він вже закритий або скасований.");

        var existing = items.FirstOrDefault(i => i.product_id == productId)
            ?? throw new InvalidOperationException("Товар відсутній у цьому чеку.");

        int actuallyRemoved = Math.Min(existing.count, countToRemove);
        existing.count -= actuallyRemoved;
        if (existing.count <= 0)
            items.Remove(existing);

        return actuallyRemoved;
    }

    /// <summary>
    /// Removes all line items from the receipt collection.
    /// </summary>
    public void ClearItems() { items.Clear(); }

    //////////////////////////////////////////////////////////////////////////////////
    // CALCULATIONS & LIFECYCLE TRANSITIONS
    //////////////////////////////////////////////////////////////////////////////////
    
    /// <summary>
    /// Calculates the total monetary amount across all line items in the receipt.
    /// </summary>
    public decimal GetTotal()
	{
		return items.Sum(item => item.price * item.count);
	}

    /// <summary>
    /// Marks a non-empty open receipt as paid.
    /// </summary>
	public void Pay()
	{
		if (state != ReceiptState.Open)
            throw new InvalidOperationException("Оплатити можна лише відкритий чек.");
		if (items.Count == 0)
            throw new InvalidOperationException("Неможливо оплатити порожній чек (потрібен хоча б 1 товар).");

        state = ReceiptState.Paid;
	}

    /// <summary>
    /// Transitions an open receipt to the canceled state.
    /// </summary>
	public void Cancel()
    {
        if (state != ReceiptState.Open)
            throw new InvalidOperationException("Скасувати можна лише відкритий чек.");
        state = ReceiptState.Canceled;
    }
}
