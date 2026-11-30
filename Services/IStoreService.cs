using StoreAutomatization.Models;

namespace StoreAutomatization.Services;

/// <summary>
/// Defines business logic operations, validation rules, and POS workflows for the store system.
/// </summary>
public interface IStoreService
{
    /////////////////////////////////////////////////////////////////////////////////
    // CATEGORIES
    /////////////////////////////////////////////////////////////////////////////////
    List<Category> GetAllCategories();
    Category AddNewCategory(string name);
    void DeleteCategory(int categoryId);
    void DeleteAllCategories();

    /////////////////////////////////////////////////////////////////////////////////
    // PRODUCTS
    /////////////////////////////////////////////////////////////////////////////////
    List<Product> GetAllProducts();
    Product AddNewProduct(string name, int categoryId, int count, decimal price, string composition, int calories, string storageConditions);
    Product RestockProduct(int productId, int addedCount, decimal? newPrice);
    Product EditProduct(int productId, string name, int categoryId, int addedCount, decimal price, string composition, int calories, string storageConditions);
    void DeleteProduct(int productId);
    void DeleteAllProducts();

    /////////////////////////////////////////////////////////////////////////////////
    // RECEIPTS (POS & HISTORY)
    /////////////////////////////////////////////////////////////////////////////////
    List<Receipt> GetAllReceipts();
    Receipt? GetReceiptById(int id);
    Receipt OpenNewReceipt(int customerId, int shopId);
    Receipt ScanProductToReceipt(int receiptId, int productId, int countToBuy);
    Receipt RemoveItemFromReceipt(int receiptId, int productId, int countToRemove);
    (Receipt receipt, decimal change) CloseReceipt(int receiptId, decimal cashTendered);
    Receipt CancelReceipt(int receiptId);
    void DeleteReceipt(int receiptId);
    void DeleteAllReceipts();

    /////////////////////////////////////////////////////////////////////////////////
    // CUSTOMERS
    /////////////////////////////////////////////////////////////////////////////////
    List<Customer> GetAllCustomers();
    Customer AddNewCustomer(string name, string phone);
    void DeleteCustomer(int customerId);
    void DeleteAllCustomers();

    /////////////////////////////////////////////////////////////////////////////////
    // SHOPS
    /////////////////////////////////////////////////////////////////////////////////
    List<Shop> GetAllShops();
    Shop AddNewShop(string name, string address);
    void DeleteShop(int shopId);
    void DeleteAllShops();

    /////////////////////////////////////////////////////////////////////////////////
    // SYSTEM & SEEDING
    /////////////////////////////////////////////////////////////////////////////////
    void SeedTestData();
}
