namespace StoreAutomatization.Repositories;

using Npgsql;
using StoreAutomatization.Models;

/// <summary>
/// PostgreSQL implementation of IStoreRepository using parameterized Npgsql queries and transactions.
/// </summary>
public class PostgresStoreRepository : IStoreRepository
{
    private readonly string _connectionString;
    public PostgresStoreRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    /////////////////////////////////////////////////////////////////////////////////
    // CATEGORIES
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Retrieves all product categories ordered by ID.
    /// </summary>
    public List<Category> GetAllCategories()
    {
        var list = new List<Category>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT id, name FROM categories ORDER BY id", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Category { id = r.GetInt32(0), name = r.GetString(1) });
        return list;
    }

    /// <summary>
    /// Finds a category by its primary key ID.
    /// </summary>
    public Category? GetCategoryById(int id) => GetAllCategories().FirstOrDefault(c => c.id == id);

    /// <summary>
    /// Inserts a new category and assigns the generated database ID back to the entity.
    /// </summary>
    public void AddCategory(Category category)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("INSERT INTO categories (name) VALUES (@name) RETURNING id", conn);
        cmd.Parameters.AddWithValue("name", category.name);
        category.id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>
    /// Deletes a single category by ID.
    /// </summary>
    public void DeleteCategory(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM categories WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes all categories from the database.
    /// </summary>
    public void DeleteAllCategories()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM categories", conn);
        cmd.ExecuteNonQuery();
    }

    /////////////////////////////////////////////////////////////////////////////////
    // PRODUCTS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Retrieves all products joined with their optional nutritional and storage metadata.
    /// </summary>
    public List<Product> GetAllProducts()
    {
        var list = new List<Product>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        const string sql = @"
            SELECT p.id, p.category_id, p.name, p.count, p.price,
                   pi.compositions, pi.calories, pi.storage_conditions
            FROM products p
            LEFT JOIN product_infos pi ON pi.product_id = p.id
            ORDER BY p.id";
        using var cmd = new NpgsqlCommand(sql, conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var p = new Product
            {
                id = r.GetInt32(0),
                category_id = r.GetInt32(1),
                name = r.GetString(2),
                count = r.GetInt32(3),
                price = r.GetDecimal(4)
            };
            if (!r.IsDBNull(5))
                p.SetInfo(r.GetString(5), r.GetInt32(6), r.GetString(7));
            list.Add(p);
        }
        return list;
    }

    /// <summary>
    /// Finds a product and its metadata by product ID.
    /// </summary>
    public Product? GetProductById(int id) => GetAllProducts().FirstOrDefault(p => p.id == id);

    /// <summary>
    /// Inserts a new product and its product_infos record within a single transaction.
    /// </summary>
    public void AddProduct(Product product)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        using var cmd = new NpgsqlCommand(
            "INSERT INTO products (category_id, name, count, price) VALUES (@cid, @name, @count, @price) RETURNING id",
            conn, tx);
        cmd.Parameters.AddWithValue("cid", product.category_id);
        cmd.Parameters.AddWithValue("name", product.name);
        cmd.Parameters.AddWithValue("count", product.count);
        cmd.Parameters.AddWithValue("price", product.price);
        product.id = Convert.ToInt32(cmd.ExecuteScalar());

        if (product.info != null)
        {
            using var infoCmd = new NpgsqlCommand(
                "INSERT INTO product_infos (product_id, compositions, calories, storage_conditions) VALUES (@pid, @comp, @cal, @stor)",
                conn, tx);
            infoCmd.Parameters.AddWithValue("pid", product.id);
            infoCmd.Parameters.AddWithValue("comp", product.info.compositions);
            infoCmd.Parameters.AddWithValue("cal", product.info.calories);
            infoCmd.Parameters.AddWithValue("stor", product.info.storage_conditions);
            infoCmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    /// <summary>
    /// Updates core product fields and upserts associated product_infos metadata within a transaction.
    /// </summary>
    public void UpdateProduct(Product product)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        using (var cmd = new NpgsqlCommand(
            "UPDATE products SET category_id = @cid, name = @name, count = @count, price = @price WHERE id = @id", conn, tx))
        {
            cmd.Parameters.AddWithValue("id", product.id);
            cmd.Parameters.AddWithValue("cid", product.category_id);
            cmd.Parameters.AddWithValue("name", product.name);
            cmd.Parameters.AddWithValue("count", product.count);
            cmd.Parameters.AddWithValue("price", product.price);
            cmd.ExecuteNonQuery();
        }

        if (product.info != null)
        {
            const string infoSql = @"
                INSERT INTO product_infos (product_id, compositions, calories, storage_conditions)
                VALUES (@pid, @comp, @cal, @stor)
                ON CONFLICT (product_id) DO UPDATE SET
                    compositions = EXCLUDED.compositions,
                    calories = EXCLUDED.calories,
                    storage_conditions = EXCLUDED.storage_conditions";

            using var infoCmd = new NpgsqlCommand(infoSql, conn, tx);
            infoCmd.Parameters.AddWithValue("pid", product.id);
            infoCmd.Parameters.AddWithValue("comp", product.info.compositions);
            infoCmd.Parameters.AddWithValue("cal", product.info.calories);
            infoCmd.Parameters.AddWithValue("stor", product.info.storage_conditions);
            infoCmd.ExecuteNonQuery();
        }

        tx.Commit();
    }

    /// <summary>
    /// Deletes a single product by ID (cascades to product_infos).
    /// </summary>
    public void DeleteProduct(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM products WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes all products from the database.
    /// </summary>
    public void DeleteAllProducts()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM products", conn);
        cmd.ExecuteNonQuery();
    }

    /////////////////////////////////////////////////////////////////////////////////
    // RECEIPTS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Retrieves all receipts with joined customer, shop, and line item collections ordered newest first.
    /// </summary>
    public List<Receipt> GetAllReceipts()
    {
        var receipts = new Dictionary<int, Receipt>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();

        const string sql = @"
            SELECT r.id, r.customer_id, r.shop_id, r.state, r.time,
                   c.name, c.phone, s.name, s.address
            FROM receipts r
            JOIN customers c ON c.id = r.customer_id
            JOIN shops s ON s.id = r.shop_id
            ORDER BY r.id DESC";
        using (var cmd = new NpgsqlCommand(sql, conn))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var rec = new Receipt
                {
                    id = r.GetInt32(0),
                    customer_id = r.GetInt32(1),
                    shop_id = r.GetInt32(2),
                    time = r.GetDateTime(4),
                    customer = new Customer { id = r.GetInt32(1), name = r.GetString(5), phone = r.GetString(6) },
                    shop = new Shop { id = r.GetInt32(2), name = r.GetString(7), address = r.GetString(8) }
                };
                rec.SetStateFromDb((ReceiptState)r.GetInt32(3));
                receipts[rec.id] = rec;
            }
        }

        using (var itemCmd = new NpgsqlCommand("SELECT id, receipt_id, product_id, count, price FROM receipt_items ORDER BY id", conn))
        using (var ir = itemCmd.ExecuteReader())
        {
            while (ir.Read())
            {
                int recId = ir.GetInt32(1);
                if (receipts.TryGetValue(recId, out var rec))
                {
                    rec.items.Add(new ReceiptItem
                    {
                        id = ir.GetInt32(0),
                        receipt_id = recId,
                        product_id = ir.GetInt32(2),
                        count = ir.GetInt32(3),
                        price = ir.GetDecimal(4)
                    });
                }
            }
        }

        return receipts.Values.ToList();
    }

    /// <summary>
    /// Finds a single receipt with its items by receipt ID.
    /// </summary>
    public Receipt? GetReceiptById(int id) => GetAllReceipts().FirstOrDefault(r => r.id == id);

    /// <summary>
    /// Inserts a new receipt header and populates its generated ID.
    /// </summary>
    public void AddReceipt(Receipt receipt)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "INSERT INTO receipts (customer_id, shop_id, state, time) VALUES (@cid, @sid, @state, @time) RETURNING id", conn);
        cmd.Parameters.AddWithValue("cid", receipt.customer_id);
        cmd.Parameters.AddWithValue("sid", receipt.shop_id);
        cmd.Parameters.AddWithValue("state", (int)receipt.state);
        cmd.Parameters.AddWithValue("time", receipt.time);
        receipt.id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>
    /// Updates receipt status and synchronizes its line items within a database transaction.
    /// </summary>
    public void UpdateReceipt(Receipt receipt)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        using (var cmd = new NpgsqlCommand("UPDATE receipts SET state = @state WHERE id = @id", conn, tx))
        {
            cmd.Parameters.AddWithValue("id", receipt.id);
            cmd.Parameters.AddWithValue("state", (int)receipt.state);
            cmd.ExecuteNonQuery();
        }

        using (var delCmd = new NpgsqlCommand("DELETE FROM receipt_items WHERE receipt_id = @rid", conn, tx))
        {
            delCmd.Parameters.AddWithValue("rid", receipt.id);
            delCmd.ExecuteNonQuery();
        }

        foreach (var item in receipt.items)
        {
            using var insCmd = new NpgsqlCommand(
                "INSERT INTO receipt_items (receipt_id, product_id, count, price) VALUES (@rid, @pid, @cnt, @price)",
                conn, tx);
            insCmd.Parameters.AddWithValue("rid", receipt.id);
            insCmd.Parameters.AddWithValue("pid", item.product_id);
            insCmd.Parameters.AddWithValue("cnt", item.count);
            insCmd.Parameters.AddWithValue("price", item.price);
            insCmd.ExecuteNonQuery();
        }

        tx.Commit();
    }

    /// <summary>
    /// Deletes a single receipt by ID (cascades to receipt_items).
    /// </summary>
    public void DeleteReceipt(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM receipts WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes all receipts from the database.
    /// </summary>
    public void DeleteAllReceipts()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM receipts", conn);
        cmd.ExecuteNonQuery();
    }

    /////////////////////////////////////////////////////////////////////////////////
    // CUSTOMERS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Retrieves all registered customers ordered by ID.
    /// </summary>
    public List<Customer> GetAllCustomers()
    {
        var list = new List<Customer>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT id, name, phone FROM customers ORDER BY id", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Customer { id = r.GetInt32(0), name = r.GetString(1), phone = r.GetString(2) });
        return list;
    }

    /// <summary>
    /// Finds a customer by ID.
    /// </summary>
    public Customer? GetCustomerById(int id) => GetAllCustomers().FirstOrDefault(c => c.id == id);

    /// <summary>
    /// Inserts a new customer and populates the generated ID.
    /// </summary>
    public void AddCustomer(Customer customer)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("INSERT INTO customers (name, phone) VALUES (@name, @phone) RETURNING id", conn);
        cmd.Parameters.AddWithValue("name", customer.name);
        cmd.Parameters.AddWithValue("phone", customer.phone);
        customer.id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>
    /// Updates an existing customer's name and phone number.
    /// </summary>
    public void UpdateCustomer(Customer customer)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("UPDATE customers SET name = @name, phone = @phone WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", customer.id);
        cmd.Parameters.AddWithValue("name", customer.name);
        cmd.Parameters.AddWithValue("phone", customer.phone);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes a single customer by ID.
    /// </summary>
    public void DeleteCustomer(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM customers WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes all customers from the database.
    /// </summary>
    public void DeleteAllCustomers()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM customers", conn);
        cmd.ExecuteNonQuery();
    }

    /////////////////////////////////////////////////////////////////////////////////
    // SHOPS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Retrieves all store branches ordered by ID.
    /// </summary>
    public List<Shop> GetAllShops()
    {
        var list = new List<Shop>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("SELECT id, name, address FROM shops ORDER BY id", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Shop { id = r.GetInt32(0), name = r.GetString(1), address = r.GetString(2) });
        return list;
    }

    /// <summary>
    /// Finds a store branch by ID.
    /// </summary>
    public Shop? GetShopById(int id) => GetAllShops().FirstOrDefault(s => s.id == id);

    /// <summary>
    /// Inserts a new store branch and populates its generated ID.
    /// </summary>
    public void AddShop(Shop shop)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("INSERT INTO shops (name, address) VALUES (@name, @address) RETURNING id", conn);
        cmd.Parameters.AddWithValue("name", shop.name);
        cmd.Parameters.AddWithValue("address", shop.address);
        shop.id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>
    /// Updates an existing store branch's name and address.
    /// </summary>
    public void UpdateShop(Shop shop)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("UPDATE shops SET name = @name, address = @address WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", shop.id);
        cmd.Parameters.AddWithValue("name", shop.name);
        cmd.Parameters.AddWithValue("address", shop.address);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes a single store branch by ID.
    /// </summary>
    public void DeleteShop(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM shops WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Deletes all store branches from the database.
    /// </summary>
    public void DeleteAllShops()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM shops", conn);
        cmd.ExecuteNonQuery();
    }
}
