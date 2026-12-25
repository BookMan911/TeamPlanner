using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace TeamPlanner.Pages;

public class AdminUpdates : PageModel
{
    private readonly TeamPlannerService _planner;
    private readonly LanguageService _languageService;

    public List<JNotification> Notifications { get; set; } = new();
    public List<JUser> Users { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? TypeFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? UserFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SeenFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Lang { get; set; } = "en";

    public AdminUpdates(TeamPlannerService planner, LanguageService languageService)
    {
        _planner = planner;
        _languageService = languageService;
    }

    public IActionResult OnGet()
    {
        ReadLanguageFromCookie();


        var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _planner);
        if (tokenErr != null)
        {
            return RedirectToPage("Login");
        }

        var (userErr, currentUser) = LoginHelper.GetUserFromLoginToken(token, _planner);
        if (userErr != null)
        {
            return RedirectToPage("Login");
        }

        if (currentUser.UserType == UserType.USER)
        {
            return RedirectToPage("Dashboard");
        }

        _languageService.Select(Lang ==null ? "en" :Lang);

        // Load users for the filter dropdown
        var (usersErr, users) = _planner.GetAllUsers();
        if (usersErr == null && users != null)
        {
            Users = users.ToList();
        }

        Users = users.Where(u => u.Guid != currentUser.Guid).ToList();
        // Load notifications
        var (notifErr, notifications) = _planner.GetAllNotifications();
        if (notifErr == null && notifications != null)
        {
            IEnumerable<JNotification> query = notifications;
            Console.WriteLine("Notifications Q size="+query.Count());
            

            if (!string.IsNullOrWhiteSpace(TypeFilter))
            {
                query = query.Where(n => string.Equals(n.Type, TypeFilter, StringComparison.OrdinalIgnoreCase));
            }

            query = query.Where(n => n.UserTarget == currentUser.Guid);

            if (!string.IsNullOrWhiteSpace(UserFilter))
            {
                query = query.Where(n => string.Equals(n.UserTarget, UserFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(SeenFilter) && bool.TryParse(SeenFilter, out var seen))
            {
                query = query.Where(n => n.Seen == seen);
            }

            Notifications = query.ToList();
            Console.WriteLine("Notifications L size="+Notifications.Count());
        }

        return Page();
    }

    public IActionResult OnPostSetLanguage(string lang)
    {
        if (!string.IsNullOrEmpty(lang))
        {
            WriteLanguageCookie(lang);
        }
        return RedirectToPage();
    }

    public IActionResult OnPostMarkAsSeen(string notificationGuid)
    {
        var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _planner);
        if (tokenErr != null)
        {
            return RedirectToPage("Login");
        }

        var (userErr, currentUser) = LoginHelper.GetUserFromLoginToken(token, _planner);
        if (userErr != null)
        {
            return RedirectToPage("Login");
        }

        if (currentUser.UserType == UserType.USER)
        {
            return RedirectToPage("Dashboard");
        }

        var (notificationErr, notification) = _planner.GetNotificationByGuid(notificationGuid);
        if (notificationErr == null && notification?.UserTarget == currentUser.Guid)
        {
            _planner.MarkNotificationAsSeen(notificationGuid);
        }

        return RedirectToPage(new
        {
            TypeFilter,
            UserFilter,
            SeenFilter
        });
    }

    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete(LoginHelper.LoginCookiesKey);
        return RedirectToPage("Login");
    }

    public string ReadLanguageFromCookie()
    {
        if (Request.Cookies.TryGetValue("lang", out var value) && !string.IsNullOrEmpty(value))
        {
            Lang = value;
            return value;
        }

        WriteLanguageCookie("en");
        Lang = "en";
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

    // Helper for the view
    public string Translate(string word) => _languageService.Translate(word);
}
