namespace StoreAutomatization.Models;

/// <summary>
/// Represents a registered customer with contact phone number.
/// </summary>
public class Customer : BaseEntity
{
    public string name { get; set; } = string.Empty;
    public string phone { get; set; } = string.Empty;
}
