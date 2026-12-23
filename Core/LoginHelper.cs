using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core.Services;

namespace TeamPlanner.Core;

public class LoginHelper
{
    public const string LoginCookiesKey = "USER_LOGIN";
    public const string LoginSessionID = "SESSION_ID";

    public static Tuple<Exception?, JUser?> GetUserFromLoginToken(JLoginToken token,TeamPlannerService planner)
    {
        try
        {

           var res= planner.GetUserByGuid(token.UserGuid);
           if (res.Item1 != null)
           {
               throw res.Item1;
           }

           return new(null,res.Item2);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e,null);
        }
    }

    public  static Tuple<Exception?, bool?> IsValidLogin(JLoginToken token)
    {
        try
        {
            
            var timeNow = DateTime.Now;
            var validUntil = DateTime.Parse(token.ValidUntil);
            if (timeNow >= validUntil)
            {
                return new(null,false);
            }
            return new(null,true);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public static Tuple<Exception?, JLoginToken?> GetLoginTokenByCookies(PageModel page,TeamPlannerService planner)
    {
        try
        {

            if (page.Request.Cookies.TryGetValue(LoginHelper.LoginCookiesKey, out var value) && !string.IsNullOrEmpty(value))
            {

                     
                var token = planner.GetLoginTokenByTokenText(value);
                return token;
            }

            throw new Exception("No Saved Login Cookies Found");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e,null);

        }
    }
    
    public static Tuple<Exception?, JLoginToken?> GetLoginTokenByCookies(ViewComponent component,TeamPlannerService planner)
    {
        try
        {

            if (component.Request.Cookies.TryGetValue(LoginHelper.LoginCookiesKey, out var value) && !string.IsNullOrEmpty(value))
            {

                     
                var token = planner.GetLoginTokenByTokenText(value);
                return token;
            }

            throw new Exception("No Saved Login Cookies Found");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e,null);

        }
    }

    public static Tuple<Exception?, JLoginToken?> GetLoginTokenSessionID(PageModel page,TeamPlannerService planner)
    {
        try
        {

            if (page.Request.Cookies.TryGetValue(LoginHelper.LoginSessionID, out var value) && !string.IsNullOrEmpty(value))
            {

                     
                var token = planner.GetLoginTokenBySessionID(value);
                return token;
            }

            throw new Exception("No Saved Login Cookies Found");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e,null);

        }
    }
    public static Tuple<Exception?, JLoginToken?> GetLoginTokenSessionID(ViewComponent component,TeamPlannerService planner)
    {
        try
        {

            if (component.Request.Cookies.TryGetValue(LoginHelper.LoginSessionID, out var value) && !string.IsNullOrEmpty(value))
            {

                     
                var token = planner.GetLoginTokenBySessionID(value);
                return token;
            }

            throw new Exception("No Saved Login Cookies Found");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e,null);

        }
    }
}