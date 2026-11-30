namespace StoreAutomatization.Repositories;

using StoreAutomatization.Models;

/// <summary>
/// Defines data persistence operations for all store domain entities.
/// </summary>
public interface IStoreRepository
{
    /////////////////////////////////////////////////////////////////////////////////
    // CATEGORIES
    /////////////////////////////////////////////////////////////////////////////////
    List<Category> GetAllCategories();
    Category? GetCategoryById(int id);
    void AddCategory(Category category);
    void DeleteCategory(int id);
    void DeleteAllCategories();

    /////////////////////////////////////////////////////////////////////////////////
    // PRODUCTS
    /////////////////////////////////////////////////////////////////////////////////
    List<Product> GetAllProducts();
    Product? GetProductById(int id);
    void AddProduct(Product product);
    void UpdateProduct(Product product);
    void DeleteProduct(int id);
    void DeleteAllProducts();

    /////////////////////////////////////////////////////////////////////////////////
    // RECEIPTS
    /////////////////////////////////////////////////////////////////////////////////
    List<Receipt> GetAllReceipts();
    Receipt? GetReceiptById(int id);
    void AddReceipt(Receipt receipt);
    void UpdateReceipt(Receipt receipt);
    void DeleteReceipt(int id);
    void DeleteAllReceipts();

    /////////////////////////////////////////////////////////////////////////////////
    // CUSTOMERS
    /////////////////////////////////////////////////////////////////////////////////
    List<Customer> GetAllCustomers();
    Customer? GetCustomerById(int id);
    void AddCustomer(Customer customer);
    void UpdateCustomer(Customer customer);
    void DeleteCustomer(int id);
    void DeleteAllCustomers();

    /////////////////////////////////////////////////////////////////////////////////
    // SHOPS
    /////////////////////////////////////////////////////////////////////////////////
    List<Shop> GetAllShops();
    Shop? GetShopById(int id);
    void AddShop(Shop shop);
    void UpdateShop(Shop shop);
    void DeleteShop(int id);
    void DeleteAllShops();
}
