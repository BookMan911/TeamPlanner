using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace TeamPlanner.Pages;

public class Dashboard : PageModel
{
    private TeamPlannerService _planner;
    public Dashboard(TeamPlannerService plannerService)
    {
        this._planner = plannerService;
    }

    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete(LoginHelper.LoginCookiesKey);
        return RedirectToPage("Login");
    }
    public IActionResult OnGet()
    {
        var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _planner);
        if (tokenErr != null)
        {
              return  RedirectToPage("login");
        }
        

        var (userErr, user) = LoginHelper.GetUserFromLoginToken(token,_planner);
        if (userErr != null)
        {
            return Page();
        }

        if (user.UserType == UserType.USER)
        {
            return RedirectToPage("UserDashboard");
        }
        else  
        {
            return RedirectToPage("AdminDashboard");
        }
    }
}