namespace StoreAutomatization.Services;

using System.Text.RegularExpressions;
using StoreAutomatization.Data;
using StoreAutomatization.Infrastructure.Logging;
using StoreAutomatization.Models;
using StoreAutomatization.Repositories;

/// <summary>
/// Implements store business logic, input validation, inventory reservation, and audit logging.
/// </summary>
public class StoreService : IStoreService
{
    private readonly IStoreRepository _repo;

    public StoreService(IStoreRepository repo) { _repo = repo; }

    /////////////////////////////////////////////////////////////////////////////////
    // CATEGORIES
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Returns all product categories.
    /// </summary>
    public List<Category> GetAllCategories() => _repo.GetAllCategories();

    /// <summary>
    /// Validates and creates a new unique product category.
    /// </summary>
    public Category AddNewCategory(string name)
    {
        string cleanName = (name ?? string.Empty).Trim();
        if (cleanName.Length < 2)
            throw new ArgumentException("Назва категорії має містити щонайменше 2 символи.");
        if (!Regex.IsMatch(cleanName, @"^[А-Яа-яІіЇїЄєҐґA-Za-z0-9\s\-'’"",()]+$"))
            throw new ArgumentException("Назва категорії містить недопустимі символи.");
        if (Regex.IsMatch(cleanName, @"^\d+$"))
            throw new ArgumentException("Назва категорії не може складатися лише з цифр.");
        if (_repo.GetAllCategories().Any(c => c.name.Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Категорія '{cleanName}' вже існує.");

        var category = new Category { name = cleanName };
        _repo.AddCategory(category);
        Logger.LogInfo("Адміністратор створив категорію: '{CategoryName}' (ID: {Id}).", category.name, category.id);
        return category;
    }

    /// <summary>
    /// Deletes a category if no products are assigned to it.
    /// </summary>
    public void DeleteCategory(int categoryId)
    {
        var category = _repo.GetCategoryById(categoryId)
            ?? throw new InvalidOperationException($"Категорію #{categoryId} не знайдено.");

        if (_repo.GetAllProducts().Any(p => p.category_id == categoryId))
            throw new InvalidOperationException($"Неможливо видалити категорію '{category.name}', оскільки в ній є товари.");

        _repo.DeleteCategory(categoryId);
        Logger.LogInfo("Адміністратор видалив категорію: '{CategoryName}' (ID: {Id}).", category.name, categoryId);
    }

    /// <summary>
    /// Deletes all categories when the product catalog is empty.
    /// </summary>
    public void DeleteAllCategories()
    {
        var categories = _repo.GetAllCategories();
        if (categories.Count == 0)
            throw new InvalidOperationException("Список категорій вже порожній.");

        if (_repo.GetAllProducts().Count > 0)
            throw new InvalidOperationException("Неможливо видалити всі категорії, поки існують прив'язані до них товари.");

        _repo.DeleteAllCategories();
        Logger.LogInfo("Адміністратор видалив усі категорії ({Count} шт.).", categories.Count);
    }

    /////////////////////////////////////////////////////////////////////////////////
    // PRODUCTS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Returns all products along with their extended nutritional and storage info.
    /// </summary>
    public List<Product> GetAllProducts() => _repo.GetAllProducts();

    /// <summary>
    /// Validates and creates a new product with initial stock, price, and metadata.
    /// </summary>
    public Product AddNewProduct(string name, int categoryId, int count, decimal price, string composition, int calories, string storageConditions)
    {
        string cleanName = (name ?? string.Empty).Trim();
        if (cleanName.Length < 2)
            throw new ArgumentException("Назва товару має містити щонайменше 2 символи.");
        if (Regex.IsMatch(cleanName, @"^\d+$"))
            throw new ArgumentException("Назва товару не може складатися лише з цифр.");
        if (_repo.GetCategoryById(categoryId) == null)
            throw new InvalidOperationException("Оберіть коректну категорію товару.");
        if (count <= 0)
            throw new ArgumentException("Початкова кількість товару має бути більшою за 0.");
        if (price <= 0)
            throw new ArgumentException("Ціна товару має бути більшою за 0.");
        if (calories < 0)
            throw new ArgumentException("Калорійність не може бути від'ємною.");

        var product = new Product
        {
            name = cleanName,
            category_id = categoryId,
            count = count,
            price = price
        };
        product.SetInfo((composition ?? string.Empty).Trim(), calories, (storageConditions ?? string.Empty).Trim());
        _repo.AddProduct(product);

        Logger.LogInfo("Адміністратор додав товар: '{ProductName}' ({Count} шт., {Price} грн).", cleanName, count, price);
        return product;
    }

    /// <summary>
    /// Adds incoming stock quantity to an existing product and optionally updates its price.
    /// </summary>
    public Product RestockProduct(int productId, int addedCount, decimal? newPrice)
    {
        var product = _repo.GetProductById(productId)
            ?? throw new InvalidOperationException($"Товар #{productId} не знайдено.");

        if (addedCount < 0)
            throw new ArgumentException("Кількість поповнення не може бути від'ємною.");

        product.count += addedCount;
        if (newPrice.HasValue && newPrice.Value > 0)
            product.price = newPrice.Value;

        _repo.UpdateProduct(product);
        Logger.LogInfo("Адміністратор оновив товар '{ProductName}': +{Added} шт. (залишок: {Count} шт., ціна: {Price} грн).",
            product.name, addedCount, product.count, product.price);
        return product;
    }

    /// <summary>
    /// Updates all fields of an existing product including name, category, stock addition, price, and metadata.
    /// </summary>
    public Product EditProduct(int productId, string name, int categoryId, int addedCount, decimal price, string composition, int calories, string storageConditions)
    {
        var product = _repo.GetProductById(productId)
            ?? throw new InvalidOperationException($"Товар #{productId} не знайдено.");

        string cleanName = (name ?? string.Empty).Trim();
        if (cleanName.Length < 2)
            throw new ArgumentException("Назва товару має містити щонайменше 2 символи.");
        if (Regex.IsMatch(cleanName, @"^\d+$"))
            throw new ArgumentException("Назва товару не може складатися лише з цифр.");
        if (_repo.GetCategoryById(categoryId) == null)
            throw new InvalidOperationException("Оберіть коректну категорію товару.");
        if (addedCount < 0)
            throw new ArgumentException("Кількість поповнення не може бути від'ємною.");
        if (price <= 0)
            throw new ArgumentException("Ціна товару має бути більшою за 0.");
        if (calories < 0)
            throw new ArgumentException("Калорійність не може бути від'ємною.");

        product.name = cleanName;
        product.category_id = categoryId;
        product.count += addedCount;
        product.price = price;
        product.SetInfo((composition ?? string.Empty).Trim(), calories, (storageConditions ?? string.Empty).Trim());

        _repo.UpdateProduct(product);
        Logger.LogInfo("Адміністратор відредагував товар '{ProductName}' (ID: {Id}): залишок {Count} шт., ціна {Price} грн.",
            product.name, product.id, product.count, product.price);

        return product;
    }

    /// <summary>
    /// Deletes a product if it is not referenced in any historical receipt.
    /// </summary>
    public void DeleteProduct(int productId)
    {
        var product = _repo.GetProductById(productId)
            ?? throw new InvalidOperationException($"Товар #{productId} не знайдено.");

        if (_repo.GetAllReceipts().Any(r => r.items.Any(i => i.product_id == productId)))
            throw new InvalidOperationException($"Неможливо видалити '{product.name}', оскільки цей товар є в історії чеків.");

        _repo.DeleteProduct(productId);
        Logger.LogInfo("Адміністратор видалив товар: '{ProductName}' (ID: {Id}).", product.name, productId);
    }

    /// <summary>
    /// Deletes all products from the catalog if no receipts exist in the database.
    /// </summary>
    public void DeleteAllProducts()
    {
        var products = _repo.GetAllProducts();
        if (products.Count == 0)
            throw new InvalidOperationException("Каталог товарів вже порожній.");

        if (_repo.GetAllReceipts().Count > 0)
            throw new InvalidOperationException("Неможливо видалити всі товари, поки в базі існують чеки. Спочатку видаліть чеки.");

        _repo.DeleteAllProducts();
        Logger.LogInfo("Адміністратор видалив усі товари ({Count} шт.).", products.Count);
    }

    /////////////////////////////////////////////////////////////////////////////////
    // RECEIPTS (POS & HISTORY)
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Returns all receipts in the system.
    /// </summary>
    public List<Receipt> GetAllReceipts() => _repo.GetAllReceipts();

    /// <summary>
    /// Returns a specific receipt by ID or null if not found.
    /// </summary>
    public Receipt? GetReceiptById(int id) => _repo.GetReceiptById(id);

    /// <summary>
    /// Opens a new empty receipt for a specific customer at a selected shop branch.
    /// </summary>
    public Receipt OpenNewReceipt(int customerId, int shopId)
    {
        var customer = _repo.GetCustomerById(customerId)
            ?? throw new InvalidOperationException($"Покупця з ID {customerId} не знайдено.");
        var shop = _repo.GetShopById(shopId)
            ?? throw new InvalidOperationException($"Магазин з ID {shopId} не знайдено.");

        var receipt = new Receipt
        {
            time = DateTime.Now,
            customer_id = customerId,
            shop_id = shopId,
            customer = customer,
            shop = shop
        };

        _repo.AddReceipt(receipt);
        Logger.LogInfo("Касир відкрив новий чек #{ReceiptId} | Магазин: {ShopName} | Покупець: {CustomerName}.",
            receipt.id, shop.name, customer.name);

        return _repo.GetReceiptById(receipt.id)!;
    }

    /// <summary>
    /// Scans a product into an open receipt and deducts the requested quantity from warehouse stock.
    /// </summary>
    public Receipt ScanProductToReceipt(int receiptId, int productId, int countToBuy)
    {
        var receipt = _repo.GetReceiptById(receiptId)
            ?? throw new InvalidOperationException($"Чек #{receiptId} не знайдено.");
        var product = _repo.GetProductById(productId)
            ?? throw new InvalidOperationException($"Товар #{productId} не знайдено.");

        if (product.count < countToBuy)
        {
            Logger.LogError("Недостатньо товару '{ProductName}'. В наявності: {Available}, Замовлено: {Count}.",
                product.name, product.count, countToBuy);
            throw new InvalidOperationException($"Недостатньо товару '{product.name}' (в наявності: {product.count} шт.).");
        }

        receipt.AddItem(productId, countToBuy, product.price);
        product.count -= countToBuy;

        _repo.UpdateProduct(product);
        _repo.UpdateReceipt(receipt);

        Logger.LogInfo("До чека #{ReceiptId} додано '{ProductName}' ({Count} шт. x {Price} грн).",
            receiptId, product.name, countToBuy, product.price);

        return _repo.GetReceiptById(receiptId)!;
    }

    /// <summary>
    /// Removes or decreases a line item in an open receipt and returns stock back to inventory.
    /// </summary>
    public Receipt RemoveItemFromReceipt(int receiptId, int productId, int countToRemove)
    {
        var receipt = _repo.GetReceiptById(receiptId)
            ?? throw new InvalidOperationException($"Чек #{receiptId} не знайдено.");
        var product = _repo.GetProductById(productId)
            ?? throw new InvalidOperationException($"Товар #{productId} не знайдено.");

        int removed = receipt.RemoveOrDecreaseItem(productId, countToRemove);
        product.count += removed;

        _repo.UpdateProduct(product);
        _repo.UpdateReceipt(receipt);

        Logger.LogInfo("З чека #{ReceiptId} повернуто '{ProductName}' ({Count} шт.) на склад.",
            receiptId, product.name, removed);

        return _repo.GetReceiptById(receiptId)!;
    }

    /// <summary>
    /// Finalizes payment for an open receipt and calculates customer change.
    /// </summary>
    public (Receipt receipt, decimal change) CloseReceipt(int receiptId, decimal cashTendered)
    {
        var receipt = _repo.GetReceiptById(receiptId)
            ?? throw new InvalidOperationException($"Чек #{receiptId} не знайдено.");

        decimal total = receipt.GetTotal();
        if (cashTendered < total)
        {
            Logger.LogError("Недостатньо коштів для чека #{ReceiptId}. До сплати: {Total} грн, надано: {Cash} грн.",
                receiptId, total, cashTendered);
            throw new InvalidOperationException($"Недостатньо готівки. До сплати: {total:F2} грн.");
        }

        receipt.Pay();
        _repo.UpdateReceipt(receipt);
        decimal change = cashTendered - total;

        Logger.LogInfo("Чек #{ReceiptId} ОПЛАЧЕНО. Сума: {Total} грн | Внесено: {Cash} грн | Решта: {Change} грн.",
            receiptId, total, cashTendered, change);

        return (_repo.GetReceiptById(receiptId)!, change);
    }

    /// <summary>
    /// Cancels an open receipt and restores all reserved item quantities back to stock.
    /// </summary>
    public Receipt CancelReceipt(int receiptId)
    {
        var receipt = _repo.GetReceiptById(receiptId)
            ?? throw new InvalidOperationException($"Чек #{receiptId} не знайдено.");

        receipt.Cancel();
        foreach (var item in receipt.items)
        {
            var product = _repo.GetProductById(item.product_id);
            if (product != null)
            {
                product.count += item.count;
                _repo.UpdateProduct(product);
                Logger.LogInfo("Повернено на склад: '{ProductName}' (+{Count} шт.).", product.name, item.count);
            }
        }

        _repo.UpdateReceipt(receipt);
        Logger.LogInfo("Чек #{ReceiptId} СКАСОВАНО.", receiptId);
        return _repo.GetReceiptById(receiptId)!;
    }

    /// <summary>
    /// Deletes a single receipt; restores inventory if the deleted receipt was still open.
    /// </summary>
    public void DeleteReceipt(int receiptId)
    {
        var receipt = _repo.GetReceiptById(receiptId)
            ?? throw new InvalidOperationException($"Чек #{receiptId} не знайдено.");

        if (receipt.state == ReceiptState.Open)
        {
            foreach (var item in receipt.items)
            {
                var product = _repo.GetProductById(item.product_id);
                if (product != null)
                {
                    product.count += item.count;
                    _repo.UpdateProduct(product);
                }
            }
        }

        _repo.DeleteReceipt(receiptId);
        Logger.LogInfo("Адміністратор видалив чек #{ReceiptId}.", receiptId);
    }

    /// <summary>
    /// Deletes all receipts in the database and restores stock for any open receipts.
    /// </summary>
    public void DeleteAllReceipts()
    {
        var all = _repo.GetAllReceipts();
        if (all.Count == 0)
            throw new InvalidOperationException("Список чеків вже порожній.");

        foreach (var receipt in all.Where(r => r.state == ReceiptState.Open))
        {
            foreach (var item in receipt.items)
            {
                var product = _repo.GetProductById(item.product_id);
                if (product != null)
                {
                    product.count += item.count;
                    _repo.UpdateProduct(product);
                }
            }
        }

        _repo.DeleteAllReceipts();
        Logger.LogInfo("Адміністратор видалив усі чеки ({Count} шт.).", all.Count);
    }

    /////////////////////////////////////////////////////////////////////////////////
    // CUSTOMERS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Returns all registered customers.
    /// </summary>
    public List<Customer> GetAllCustomers() => _repo.GetAllCustomers();

    /// <summary>
    /// Validates name and Ukrainian phone format (+380XXXXXXXXX or 0XXXXXXXXX) and registers a new customer.
    /// </summary>
    public Customer AddNewCustomer(string name, string phone)
    {
        string cleanName = (name ?? string.Empty).Trim();
        string cleanPhone = Regex.Replace((phone ?? string.Empty).Trim(), @"[\s\-()]", "");

        if (cleanName.Length < 2 || !Regex.IsMatch(cleanName, @"^[А-Яа-яІіЇїЄєҐґA-Za-z\s\-'’]+$"))
            throw new ArgumentException("Ім'я та прізвище можуть містити лише літери, пробіл, дефіс або апостроф.");

        if (!Regex.IsMatch(cleanPhone, @"^(\+380\d{9}|0\d{9})$"))
            throw new ArgumentException("Введіть коректний номер телефону у форматі +380XXXXXXXXX або 0XXXXXXXXX.");

        if (_repo.GetAllCustomers().Any(c => Regex.Replace(c.phone, @"[\s\-()]", "") == cleanPhone))
            throw new InvalidOperationException($"Покупець із номером '{cleanPhone}' вже зареєстрований.");

        var customer = new Customer { name = cleanName, phone = cleanPhone };
        _repo.AddCustomer(customer);
        Logger.LogInfo("Зареєстровано нового покупця: {Name} ({Phone}).", customer.name, customer.phone);
        return customer;
    }

    /// <summary>
    /// Deletes a customer if they have no associated receipts.
    /// </summary>
    public void DeleteCustomer(int customerId)
    {
        var customer = _repo.GetCustomerById(customerId)
            ?? throw new InvalidOperationException($"Покупця #{customerId} не знайдено.");

        if (_repo.GetAllReceipts().Any(r => r.customer_id == customerId))
            throw new InvalidOperationException($"Неможливо видалити покупця '{customer.name}', оскільки у нього є чеки.");

        _repo.DeleteCustomer(customerId);
        Logger.LogInfo("Адміністратор видалив покупця: '{Name}' (ID: {Id}).", customer.name, customerId);
    }

    /// <summary>
    /// Deletes all customers when no receipts exist in the database.
    /// </summary>
    public void DeleteAllCustomers()
    {
        var customers = _repo.GetAllCustomers();
        if (customers.Count == 0)
            throw new InvalidOperationException("База покупців вже порожня.");

        if (_repo.GetAllReceipts().Count > 0)
            throw new InvalidOperationException("Неможливо видалити всіх покупців, поки в базі існують чеки з ними.");

        _repo.DeleteAllCustomers();
        Logger.LogInfo("Адміністратор видалив усіх покупців ({Count} шт.).", customers.Count);
    }

    /////////////////////////////////////////////////////////////////////////////////
    // SHOPS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Returns all store branches.
    /// </summary>
    public List<Shop> GetAllShops() => _repo.GetAllShops();

    /// <summary>
    /// Validates and creates a new store branch.
    /// </summary>
    public Shop AddNewShop(string name, string address)
    {
        string cleanName = (name ?? string.Empty).Trim();
        string cleanAddr = (address ?? string.Empty).Trim();

        if (cleanName.Length < 2 || Regex.IsMatch(cleanName, @"^\d+$"))
            throw new ArgumentException("Введіть коректну назву магазину (мінімум 2 символи, не лише цифри).");
        if (cleanAddr.Length < 5)
            throw new ArgumentException("Адреса магазину має містити щонайменше 5 символів.");

        var shop = new Shop { name = cleanName, address = cleanAddr };
        _repo.AddShop(shop);
        Logger.LogInfo("Адміністратор додав новий магазин: '{Name}' ({Address}).", shop.name, shop.address);
        return shop;
    }

    /// <summary>
    /// Deletes a store branch if no receipts are linked to it.
    /// </summary>
    public void DeleteShop(int shopId)
    {
        var shop = _repo.GetShopById(shopId)
            ?? throw new InvalidOperationException($"Магазин #{shopId} не знайдено.");

        if (_repo.GetAllReceipts().Any(r => r.shop_id == shopId))
            throw new InvalidOperationException($"Неможливо видалити магазин '{shop.name}', оскільки в ньому оформлені чеки.");

        _repo.DeleteShop(shopId);
        Logger.LogInfo("Адміністратор видалив магазин: '{Name}' (ID: {Id}).", shop.name, shopId);
    }

    /// <summary>
    /// Deletes all store branches when no receipts exist in the database.
    /// </summary>
    public void DeleteAllShops()
    {
        var shops = _repo.GetAllShops();
        if (shops.Count == 0)
            throw new InvalidOperationException("Список магазинів вже порожній.");

        if (_repo.GetAllReceipts().Count > 0)
            throw new InvalidOperationException("Неможливо видалити всі магазини, поки в базі існують оформлені в них чеки.");

        _repo.DeleteAllShops();
        Logger.LogInfo("Адміністратор видалив усі магазини ({Count} шт.).", shops.Count);
    }

    /////////////////////////////////////////////////////////////////////////////////
    // SYSTEM & SEEDING
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Populates an empty database with sample customers, shops, categories, products, and receipts.
    /// </summary>
    public void SeedTestData()
    {
        MockData.Initialize(_repo);
        Logger.LogInfo("Адміністратор завантажив пакет тестових даних у базу даних.");
    }
}
