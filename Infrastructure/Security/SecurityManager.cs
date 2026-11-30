namespace StoreAutomatization.Infrastructure.Security;

using StoreAutomatization.Infrastructure.Logging;

/// <summary>
/// Manages local role state and credential verification helper methods.
/// </summary>
public static class SecurityManager
{
    public static UserRole CurrentRole { get; private set; } = UserRole.None;

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Validates username/password credentials and assigns the matching UserRole.
    /// </summary>
    public static bool Authenticate(string username, string password)
    {
        if (username == "admin" && password == "admin123")
        {
            CurrentRole = UserRole.Admin;
            Logger.LogInfo("Аутентифікація успішна. Роль: {Role}", "Адміністратор");
            return true;
        }
        if (username == "cashier" && password == "cashier123")
        {
            CurrentRole = UserRole.Cashier;
            Logger.LogInfo("Аутентифікація успішна. Роль: {Role}", "Касир");
            return true;
        }
        
        Logger.LogError("Помилка безпеки: Невірний логін або пароль для користувача '{Username}'.", username);

        CurrentRole = UserRole.None;
        return false;
    }

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Resets the current security context role to None.
    /// </summary>
    public static void Logout()
    {
        CurrentRole = UserRole.None;
        Logger.LogInfo("Користувач вийшов із системи.");
    }
}
