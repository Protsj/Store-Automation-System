namespace StoreAutomatization.Models;

/// <summary>
/// Represents a retail store branch with its name and physical street address.
/// </summary>
public class Shop : BaseEntity
{
    public string name { get; set; } = string.Empty;
    public string address { get; set; } = string.Empty;
}
