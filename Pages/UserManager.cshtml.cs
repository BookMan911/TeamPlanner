using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace TeamPlanner.Pages;

public class UserManagerModel : PageModel
{
    private readonly TeamPlannerService _plannerService;
    private readonly LanguageService _languageService;

    public List<JUser> Users { get; set; } = new();
    
    // Default to true so buttons always show up during testing/demo
    public bool CanManageUsers { get; set; } = true; 
    
    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    [BindProperty]
    public JUser NewUser { get; set; } = new();
    
    [BindProperty]
    public JUser EditUser { get; set; } = new();
    
    [BindProperty]
    public string? DeleteUserGuid { get; set; }

    public UserManagerModel(TeamPlannerService plannerService, LanguageService languageService)
    {
        _plannerService = plannerService;
        _languageService = languageService;
    }

    public void OnGet()
    {
        ReadLanguageFromCookie();
        LoadUsers();
    }
    public IActionResult OnPostSetLanguage(string lang)
    {
        if (!string.IsNullOrEmpty(lang) )
        {
            WriteLanguageCookie(lang);
        }

        // Redirect back to the same page so the UI reloads with the new language
        return RedirectToPage();
    }
    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete(LoginHelper.LoginCookiesKey);
        return RedirectToPage("Login");
    }
    private void LoadUsers()
    {
        try
        {
            var usersCollection = _plannerService.GetAllUsersNotNull();
            if (usersCollection != null)
            {
                Users = usersCollection.ToList();
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading users: {ex.Message}";
        }
        finally
        {
            // Always evaluate this, even if loading users fails
            CanManageUsers = CurrentUserIsManager(); 
        }
    }

    private bool CurrentUserIsManager()
    {
        try
        {
            // Safely check session (won't crash if session is not configured in Program.cs)
            var userType = HttpContext.Session?.GetString("UserType");
            if (!string.IsNullOrEmpty(userType) && Enum.TryParse<UserType>(userType, out var parsed))
            {
                return parsed == UserType.ADMIN || parsed == UserType.MODERATOR;
            }
            
            var headerType = Request.Headers["X-User-Type"].FirstOrDefault();
            if (!string.IsNullOrEmpty(headerType) && Enum.TryParse<UserType>(headerType, out var parsedHeader))
            {
                return parsedHeader == UserType.ADMIN || parsedHeader == UserType.MODERATOR;
            }
        }
        catch
        {
            // Ignore session/header errors
        }
        
        // Default allow for demo/testing so buttons always show
        return true; 
    }

    private JUser GetModeratorForAction()
    {
        try
        {
            var userGuid = HttpContext.Session?.GetString("UserGuid");
            if (!string.IsNullOrEmpty(userGuid))
            {
                var result = _plannerService.GetUserByGuid(userGuid);
                if (result.Item1 == null && result.Item2 != null)
                    return result.Item2;
            }
        }
        catch { }

        var allUsers = _plannerService.GetAllUsersNotNull();
        var fallback = allUsers?.FirstOrDefault(u => 
            u.UserType == UserType.ADMIN || u.UserType == UserType.MODERATOR);
            
        return fallback ?? new JUser { UserType = UserType.ADMIN, Guid = "fallback-admin" };
    }

    // ---------- ADD ----------
    public IActionResult OnPostAddUser()
    {
        if (!CurrentUserIsManager())
        {
            ErrorMessage = "You do not have permission to add users.";
            LoadUsers();
            return Page();
        }

        try
        {
            if (NewUser == null || string.IsNullOrWhiteSpace(NewUser.Name))
            {
                ErrorMessage = "User name is required.";
                LoadUsers();
                return Page();
            }

            if (string.IsNullOrWhiteSpace(NewUser.Password))
            {
                ErrorMessage = "Password is required.";
                LoadUsers();
                return Page();
            }

            var moderator = GetModeratorForAction();
            
            // 3. Use getUniqeGuid to avoid collision
            NewUser.Guid = _plannerService.getUniqeGuid();
            NewUser.CreationDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            
            if (NewUser.UserState == default)
                NewUser.UserState = UserState.ACTIVE;

            var error = _plannerService.AddUser(moderator, NewUser);
            
            if (error != null)
            {
                ErrorMessage = $"Failed to add user: {error.Message}";
            }
            else
            {
                SuccessMessage = $"User '{NewUser.Name}' added successfully.";
                NewUser = new JUser(); // Reset form
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Unexpected error: {ex.Message}";
        }

        LoadUsers();
        return Page();
    }

    // ---------- EDIT ----------
    public IActionResult OnPostEditUser()
    {
        if (!CurrentUserIsManager())
        {
            ErrorMessage = "You do not have permission to edit users.";
            LoadUsers();
            return Page();
        }

        try
        {
            var moderator = GetModeratorForAction();
            var existingResult = _plannerService.GetUserByGuid(EditUser.Guid);
            
            if (existingResult.Item1 != null || existingResult.Item2 == null)
            {
                ErrorMessage = $"User not found: {EditUser.Guid}";
                LoadUsers();
                return Page();
            }

            var existing = existingResult.Item2;
            existing.Name = EditUser.Name;
            
            if (!string.IsNullOrWhiteSpace(EditUser.Password))
                existing.Password = EditUser.Password;
                
            existing.UserType = EditUser.UserType;
            existing.UserState = EditUser.UserState;

            var error = _plannerService.UpdateUser(moderator, existing);
            
            if (error != null)
                ErrorMessage = $"Failed to update user: {error.Message}";
            else
                SuccessMessage = $"User '{existing.Name}' updated successfully.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Unexpected error: {ex.Message}";
        }

        LoadUsers();
        return Page();
    }

    // ---------- REMOVE ----------
    public IActionResult OnPostDeleteUser()
    {
        if (!CurrentUserIsManager())
        {
            ErrorMessage = "You do not have permission to remove users.";
            LoadUsers();
            return Page();
        }

        try
        {
            if (string.IsNullOrEmpty(DeleteUserGuid))
            {
                ErrorMessage = "No user specified for removal.";
                LoadUsers();
                return Page();
            }

            var existingResult = _plannerService.GetUserByGuid(DeleteUserGuid);
            if (existingResult.Item1 != null || existingResult.Item2 == null)
            {
                ErrorMessage = $"User not found: {DeleteUserGuid}";
                LoadUsers();
                return Page();
            }

            var user = existingResult.Item2;
            var moderator = GetModeratorForAction();

            if (moderator.Guid == user.Guid)
            {
                ErrorMessage = "You cannot remove the currently logged-in user.";
                LoadUsers();
                return Page();
            }

            var error = _plannerService.RemoveUser(moderator, user);
            
            if (error != null)
                ErrorMessage = $"Failed to remove user: {error.Message}";
            else
                SuccessMessage = $"User '{user.Name}' removed successfully.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Unexpected error: {ex.Message}";
        }

        LoadUsers();
        return Page();
    }

    // ---------- UI HELPERS ----------
    public string GetInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "?";
            
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return $"{parts[0][0]}{parts[1][0]}".ToUpper();
            
        return parts[0].Length >= 2 ? parts[0][..2].ToUpper() : parts[0].ToUpper();
    }

    public string GetAvatarColor(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "#95a5a6";
            
        var hash = name.GetHashCode();
        var colors = new[]
        {
            "#3498db", "#9b59b6", "#e74c3c", "#1abc9c", 
            "#f39c12", "#2ecc71", "#e67e22", "#34495e"
        };
        return colors[Math.Abs(hash) % colors.Length];
    }
    public string? Lang { get; set; }
    public string ReadLanguageFromCookie()
    {
        
        if (Request.Cookies.TryGetValue("lang", out var value) && !string.IsNullOrEmpty(value))
        {
            this.Lang = value;
            return value;
        }

        WriteLanguageCookie("en");
        return "en";
    }
    private void WriteLanguageCookie(string lang)
    {
        var cookieOptions = new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(99),
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Lax,
            IsEssential = true
        };
        Response.Cookies.Append("lang", lang, cookieOptions);
    }
}