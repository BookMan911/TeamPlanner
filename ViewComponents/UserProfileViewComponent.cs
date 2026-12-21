using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace TeamPlanner.ViewComponents // <-- Change 'YourAppNamespace' to your actual project namespace
{
    // The class name must end with "ViewComponent"
    public class UserProfileViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            // In a real app, you would fetch this from UserManager or HttpContext.User
            var model = new UserProfileViewModel
            {
                Name = "John Doe",
                Email = "john.doe@example.com",
                // Using a placeholder avatar API for demonstration
                ImageUrl = "https://ui-avatars.com/api/?name=John+Doe&background=4285F4&color=fff&size=128" 
            };

            return View(model);
        }
    }

    // ViewModel to pass data to the view
    public class UserProfileViewModel
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public string ImageUrl { get; set; }
    }
}