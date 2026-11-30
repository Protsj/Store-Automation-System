namespace StoreAutomatization.Models;

/// <summary>
/// Base abstract class for all database entities containing a primary key identifier.
/// </summary>
public abstract class BaseEntity
{
    public int id { get; set; }
}
