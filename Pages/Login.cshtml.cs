using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Org.BouncyCastle.Security;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace YourApp.Pages
{
    public class LoginModel : PageModel
    {
        private readonly ILogger<LoginModel> _logger;
        private readonly TeamPlannerService _planner;
        private readonly LanguageService _ls;

        private static readonly string[] SupportedLanguages = { "ar", "en", "tr", "af" };

        public string? Lang { get; set; }

        public LoginModel(ILogger<LoginModel> logger, TeamPlannerService planner, LanguageService languageService)
        {
            this._logger = logger;
            this._planner = planner;
            this._ls = languageService;
        }

        [BindProperty]
        public LoginInput Login { get; set; } = new();

        public IActionResult OnGet()
        {
            this.Lang = ReadLanguageFromCookie();
            this._ls.Select(this.Lang);

            var (tokenErr, token) = LoginHelper.GetLoginTokenByCookies(this, _planner);
            if (tokenErr != null)
            {
                return Page();
            }

            var (validErr, valid) = LoginHelper.IsValidLogin(token);
            if (validErr != null || !valid.GetValueOrDefault())
            {
                return Page();
            }
            return RedirectToPage("dashboard");
 
            
        }

        // Handler for the language buttons
        public IActionResult OnPostSetLanguage(string lang)
        {
            if (!string.IsNullOrEmpty(lang) && SupportedLanguages.Contains(lang))
            {
                WriteLanguageCookie(lang);
            }

            // Redirect back to the same page so the UI reloads with the new language
            return RedirectToPage();
        }

        public IActionResult OnPost()
        {
            this.Lang = ReadLanguageFromCookie();
            this._ls.Select(this.Lang);

            var (error, user) = _planner.GetUserByName(Login.UserName);
            if (error == null)
            {
                JLoginToken loginToken = new();
                loginToken.Guid = _planner.getUniqeGuid();
                loginToken.UserGuid = user.Guid;
                loginToken.ValidUntil = DateTime.Now.AddDays(30).ToString("G");
                byte[] bytes = new byte[128];
                new SecureRandom().NextBytes(bytes);

                loginToken.TokenText = Convert.ToHexString(bytes);
                new SecureRandom().NextBytes(bytes);
                loginToken.SessionID = Convert.ToHexString(bytes);
                loginToken.SessionCreationTime = DateTime.Now.ToString("G");

                var cookieOptions = new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(99),
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    IsEssential = true
                };

                Response.Cookies.Append(LoginHelper.LoginCookiesKey, loginToken.TokenText, cookieOptions);
                Response.Cookies.Append(LoginHelper.LoginSessionID, loginToken.SessionID, cookieOptions);
                _planner.AddLoginToken(loginToken);
                return RedirectToPage("dashboard");
                
            }
            else
            {
                _ls.Select(Lang);
                ModelState.AddModelError("Login.Password", _ls.Translate("Invalid email or password."));
            }

            return Page();
        }

        // ---------- helpers ----------

        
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

        public class LoginInput
        {
            [Required(ErrorMessage = "Email is required")]
            [EmailAddress]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Username is required")]
            public string UserName { get; set; } = "";

            [Required(ErrorMessage = "Password is required")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = "";
        }
    }
}