namespace StoreAutomatization.Models;

/// <summary>
/// Defines the lifecycle states of a customer receipt.
/// </summary>
public enum ReceiptState
{
    Open = 1,
    Paid = 2,
    Canceled = 3
}
