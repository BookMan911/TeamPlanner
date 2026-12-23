using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace TeamPlanner.ViewComponents // <-- Change 'YourAppNamespace' to your actual project namespace
{
    // The class name must end with "ViewComponent"
    public class UserProfileViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            UserProfileViewModel model = null;
            var (tokenErr, token) = LoginHelper.GetLoginTokenByCookies(this, TeamPlannerService.Instance);
            
            if (tokenErr != null)
            {
                 model = new UserProfileViewModel
                {
                    Name = "NULL",
                    Type = "NULL",
                    // Using a placeholder avatar API for demonstration
                    ImageUrl = "https://ui-avatars.com/api/?name=NULL&background=4285F4&color=fff&size=128" 
                };

               
            }
            else
            {
                var (userErr, user) = LoginHelper.GetUserFromLoginToken(token, TeamPlannerService.Instance);
                if (userErr != null)
                {
                    model = new UserProfileViewModel
                    {
                        Name = "NULL",
                        Type = "NULL",
                        // Using a placeholder avatar API for demonstration
                        ImageUrl = "https://ui-avatars.com/api/?name=NULL&background=4285F4&color=fff&size=128" 
                    };
                }

                model = new UserProfileViewModel
                {
                    Name = user.Name,
                    Type =user.UserType.ToString(),
                    // Using a placeholder avatar API for demonstration
                    ImageUrl = $"https://ui-avatars.com/api/?name={user.Name}&background=4285F4&color=fff&size=128" 
                };


            }

            // In a real app, you would fetch this from UserManager or HttpContext.User
            return View(model);
        }
    }

    // ViewModel to pass data to the view
    public class UserProfileViewModel
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string ImageUrl { get; set; }
    }
}