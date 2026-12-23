 
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;

namespace TeamPlanner.Pages;

public class AdminDashboard : PageModel
{
    
    public IActionResult OnGet()
    {
        Console.WriteLine("ON GET CALLED ");
        ReadLanguageFromCookie();
        return Page();
    }
    public string? Lang { get; set; }
    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete(LoginHelper.LoginCookiesKey);
        return RedirectToPage("Login");
    }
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
    public IActionResult OnPostSetLanguage(string lang)
    {
        if (!string.IsNullOrEmpty(lang)  )
        {
            WriteLanguageCookie(lang);
        }

        // Redirect back to the same page so the UI reloads with the new language
        return RedirectToPage();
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