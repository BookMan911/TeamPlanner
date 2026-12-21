using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class ErrorModel : PageModel
{
    // SupportsGet = true allows these to be populated from the URL query string
    [BindProperty(SupportsGet = true)]
    public string? Title { get; set; }

    public string? Lang { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Message { get; set; }

    public void OnGet()
    {
        // Data is automatically bound from the query string.
        // Fallback logic is handled in the .cshtml file.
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
}