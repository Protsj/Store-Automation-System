namespace StoreAutomatization.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreAutomatization.Infrastructure.Logging;
using StoreAutomatization.Services;

/////////////////////////////////////////////////////////////////////////////////
// REQUEST DTO RECORDS
/////////////////////////////////////////////////////////////////////////////////
public record LoginRequest(string Username, string Password);
public record OpenReceiptRequest(int CustomerId, int ShopId);
public record ScanRequest(int ProductId, int Count);
public record PayRequest(decimal CashTendered);
public record CreateCategoryRequest(string Name);
public record CreateProductRequest(string Name, int CategoryId, int Count, decimal Price, string Composition, int Calories, string StorageConditions);
public record EditProductRequest(string Name, int CategoryId, int AddedCount, decimal Price, string Composition, int Calories, string StorageConditions);
public record RestockRequest(int AddedCount, decimal? NewPrice);
public record CreateCustomerRequest(string Name, string Phone);
public record CreateShopRequest(string Name, string Address);

/////////////////////////////////////////////////////////////////////////////////
// AUTHENTICATION CONTROLLER
/////////////////////////////////////////////////////////////////////////////////

/// <summary>
/// Handles cookie-based user sign-in, sign-out, and current session inspection.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    /// <summary>
    /// Authenticates credentials and issues an encrypted role-based authentication cookie.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        string? role = (req.Username, req.Password) switch
        {
            ("admin", "admin123") => "Admin",
            ("cashier", "cashier123") => "Cashier",
            _ => null
        };

        if (role == null)
        {
            Logger.LogError("Невдала спроба входу для логіна '{Username}'.", req.Username);
            return Unauthorized(new { message = "Невірний логін або пароль" });
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, req.Username),
            new(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        Logger.LogInfo("Користувач '{Username}' увійшов у систему з роллю {Role}.", req.Username, role);
        return Ok(new { username = req.Username, role });
    }

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Signs out the active user and clears the session cookie.
    /// </summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var user = User.Identity?.Name ?? "Гість";
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Logger.LogInfo("Користувач '{Username}' вийшов із системи.", user);
        return Ok();
    }

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Returns the active build mode flag along with the authenticated user's username and role.
    /// </summary>
    [HttpGet("me")]
    public IActionResult Me([FromServices] IConfiguration config)
    {
        bool isMainline = string.Equals(config["BuildMode"], "Mainline", StringComparison.OrdinalIgnoreCase);

        if (User.Identity?.IsAuthenticated != true)
            return Ok(new { authenticated = false, isMainline });

        return Ok(new
        {
            authenticated = true,
            username = User.Identity.Name,
            role = User.FindFirstValue(ClaimTypes.Role),
            isMainline
        });
    }
}

/////////////////////////////////////////////////////////////////////////////////
// STORE & POS API CONTROLLER
/////////////////////////////////////////////////////////////////////////////////

/// <summary>
/// Exposes REST endpoints for POS operations, inventory management, entities, and system logs.
/// </summary>
[ApiController]
[Route("api")]
public class StoreController : ControllerBase
{
    private readonly IStoreService _service;

    public StoreController(IStoreService service) { _service = service; }

    /////////////////////////////////////////////////////////////////////////////////
    // BOOTSTRAP
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Loads initial application state (products, categories, shops, customers, receipts) in one request.
    /// </summary>
    [HttpGet("bootstrap")]
    public IActionResult GetBootstrapData()
    {
        return Ok(new
        {
            products = _service.GetAllProducts(),
            categories = _service.GetAllCategories(),
            shops = _service.GetAllShops(),
            customers = _service.GetAllCustomers(),
            receipts = _service.GetAllReceipts()
        });
    }

    /////////////////////////////////////////////////////////////////////////////////
    // CATEGORIES
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Creates a new product category (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("categories")]
    public IActionResult AddCategory([FromBody] CreateCategoryRequest req)
    {
        try { return Ok(_service.AddNewCategory(req.Name)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes a single category by ID (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("categories/{id:int}")]
    public IActionResult DeleteCategory(int id)
    {
        try
        {
            _service.DeleteCategory(id);
            return Ok(new { message = "Категорію видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes all categories when no products exist (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("categories/all")]
    public IActionResult DeleteAllCategories()
    {
        try
        {
            _service.DeleteAllCategories();
            return Ok(new { message = "Усі категорії видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /////////////////////////////////////////////////////////////////////////////////
    // PRODUCTS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Adds a new product with metadata to the catalog (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("products")]
    public IActionResult AddProduct([FromBody] CreateProductRequest req)
    {
        try
        {
            var p = _service.AddNewProduct(req.Name, req.CategoryId, req.Count, req.Price, req.Composition, req.Calories, req.StorageConditions);
            return Ok(p);
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Increases stock quantity and optionally updates unit price for an existing product (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("products/{id:int}/restock")]
    public IActionResult RestockProduct(int id, [FromBody] RestockRequest req)
    {
        try { return Ok(_service.RestockProduct(id, req.AddedCount, req.NewPrice)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Updates all fields of an existing product including nutritional and storage metadata (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPut("products/{id:int}")]
    public IActionResult EditProduct(int id, [FromBody] EditProductRequest req)
    {
        try
        {
            var updated = _service.EditProduct(
                id, req.Name, req.CategoryId, req.AddedCount, req.Price,
                req.Composition, req.Calories, req.StorageConditions);
            return Ok(updated);
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes a single product by ID (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("products/{id:int}")]
    public IActionResult DeleteProduct(int id)
    {
        try
        {
            _service.DeleteProduct(id);
            return Ok(new { message = "Товар видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes all products from the catalog (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("products/all")]
    public IActionResult DeleteAllProducts()
    {
        try
        {
            _service.DeleteAllProducts();
            return Ok(new { message = "Усі товари видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /////////////////////////////////////////////////////////////////////////////////
    // RECEIPTS (POS & ADMINISTRATION)
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Opens a new receipt for a customer and shop branch (Cashier only).
    /// </summary>
    [Authorize(Roles = "Cashier")]
    [HttpPost("receipts")]
    public IActionResult OpenReceipt([FromBody] OpenReceiptRequest req)
    {
        try { return Ok(_service.OpenNewReceipt(req.CustomerId, req.ShopId)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Scans a product into an open receipt (Cashier only).
    /// </summary>
    [Authorize(Roles = "Cashier")]
    [HttpPost("receipts/{id:int}/scan")]
    public IActionResult ScanProduct(int id, [FromBody] ScanRequest req)
    {
        try { return Ok(_service.ScanProductToReceipt(id, req.ProductId, req.Count)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Removes or decrements a product item from an open receipt (Cashier only).
    /// </summary>
    [Authorize(Roles = "Cashier")]
    [HttpPost("receipts/{id:int}/remove-item")]
    public IActionResult RemoveItem(int id, [FromBody] ScanRequest req)
    {
        try { return Ok(_service.RemoveItemFromReceipt(id, req.ProductId, req.Count)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Processes cash payment and closes an open receipt (Cashier only).
    /// </summary>
    [Authorize(Roles = "Cashier")]
    [HttpPost("receipts/{id:int}/pay")]
    public IActionResult PayReceipt(int id, [FromBody] PayRequest req)
    {
        try
        {
            var (receipt, change) = _service.CloseReceipt(id, req.CashTendered);
            return Ok(new { receipt, cashTendered = req.CashTendered, change });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Cancels an open receipt and returns items to stock (Cashier only).
    /// </summary>
    [Authorize(Roles = "Cashier")]
    [HttpPost("receipts/{id:int}/cancel")]
    public IActionResult CancelReceipt(int id)
    {
        try { return Ok(_service.CancelReceipt(id)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Permanently deletes a single receipt by ID (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("receipts/{id:int}")]
    public IActionResult DeleteReceipt(int id)
    {
        try
        {
            _service.DeleteReceipt(id);
            return Ok(new { message = $"Чек #{id} видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Permanently deletes all receipts from history (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("receipts/all")]
    public IActionResult DeleteAllReceipts()
    {
        try
        {
            _service.DeleteAllReceipts();
            return Ok(new { message = "Усі чеки видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /////////////////////////////////////////////////////////////////////////////////
    // CUSTOMERS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Registers a new customer (accessible by both Cashier and Admin).
    /// </summary>
    [Authorize(Roles = "Cashier,Admin")]
    [HttpPost("customers")]
    public IActionResult AddCustomer([FromBody] CreateCustomerRequest req)
    {
        try { return Ok(_service.AddNewCustomer(req.Name, req.Phone)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes a single customer by ID (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("customers/{id:int}")]
    public IActionResult DeleteCustomer(int id)
    {
        try
        {
            _service.DeleteCustomer(id);
            return Ok(new { message = "Покупця видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes all customers when no receipts exist (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("customers/all")]
    public IActionResult DeleteAllCustomers()
    {
        try
        {
            _service.DeleteAllCustomers();
            return Ok(new { message = "Усіх покупців видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /////////////////////////////////////////////////////////////////////////////////
    // SHOPS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Adds a new store branch (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("shops")]
    public IActionResult AddShop([FromBody] CreateShopRequest req)
    {
        try { return Ok(_service.AddNewShop(req.Name, req.Address)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes a single store branch by ID (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("shops/{id:int}")]
    public IActionResult DeleteShop(int id)
    {
        try
        {
            _service.DeleteShop(id);
            return Ok(new { message = "Магазин видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>
    /// Deletes all store branches when no receipts exist (Admin only).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("shops/all")]
    public IActionResult DeleteAllShops()
    {
        try
        {
            _service.DeleteAllShops();
            return Ok(new { message = "Усі магазини видалено." });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /////////////////////////////////////////////////////////////////////////////////
    // SYSTEM, SEEDING & LOGS
    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Seeds sample catalog and receipt data into an empty database (Admin only, Mainline build mode).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("seed")]
    public IActionResult SeedTestData([FromServices] IConfiguration config)
    {
        bool isMainline = string.Equals(config["BuildMode"], "Mainline", StringComparison.OrdinalIgnoreCase);
        if (!isMainline)
            return StatusCode(403, new { message = "Завантаження тестових даних вимкнено в RC-збірці." });

        try
        {
            _service.SeedTestData();
            return Ok(new { message = "Тестові дані успішно завантажено!" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Returns recent in-memory Serilog entries for the UI log console and .txt export.
    /// </summary>
    [HttpGet("logs")]
    public IActionResult GetLogs() => Ok(InMemoryLogSink.Logs.ToArray());

    /// <summary>
    /// Clears the in-memory log buffer and records a reset audit entry.
    /// </summary>
    [HttpPost("logs/clear")]
    public IActionResult ClearLogs()
    {
        while (InMemoryLogSink.Logs.TryDequeue(out _)) { }
        Logger.LogInfo("Консоль логів очищено.");
        return Ok();
    }
}
