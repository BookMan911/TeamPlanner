using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TeamPlanner.Web.Pages
{
    public class ProjectManagerModel : PageModel
    {
        private readonly LanguageService _ls;
        private readonly TeamPlannerService _plannerService;

        public List<JProject> Projects { get; set; } = new List<JProject>();
        
        // Bind properties for Add Modal
        [BindProperty]
        public JProject NewProject { get; set; } = new JProject();
        
        [BindProperty]
        public int NewProjectDeadlineDays { get; set; }

        // Bind properties for Edit Modal
        [BindProperty]
        public JProject EditProject { get; set; } = new JProject();
        
        [BindProperty]
        public int EditProjectDeadlineDays { get; set; }

        public string SuccessMessage { get; set; }
        public string ErrorMessage { get; set; }

        public ProjectManagerModel(LanguageService ls, TeamPlannerService plannerService)
        {
            _ls = ls;
            _plannerService = plannerService;
        }

        public void OnGet()
        {
            ReadLanguageFromCookie();
            LoadProjects();
        }

        public IActionResult OnPostAdd()
        {
            if (string.IsNullOrWhiteSpace(NewProject.Name))
            {
                ErrorMessage = _ls.Translate("Project name is required.");
                LoadProjects();
                return Page();
            }

            // 3. Use plannerservice getUniqeGuid to avoid collision
            NewProject.Guid = _plannerService.GetUniqeGuid();
            NewProject.CreationDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            NewProject.DeadLine = TimeSpan.FromDays(NewProjectDeadlineDays);
            
            // Mocking an Admin user for permission checks inside TeamPlannerService
            var dummyUser = new JUser { Guid = "system_admin", UserType = UserType.ADMIN }; 
            
            var ex = _plannerService.AddProject(dummyUser, NewProject);
            if (ex != null)
            {
                ErrorMessage = _ls.Translate(ex.Message);
            }
            else
            {
                SuccessMessage = _ls.Translate("Project added successfully.");
            }

            // Reset form
            NewProject = new JProject();
            NewProjectDeadlineDays = 0;
            LoadProjects();
            return Page();
        }

        public IActionResult OnPostEdit()
        {
            var dummyUser = new JUser { Guid = "system_admin", UserType = UserType.ADMIN };
            EditProject.DeadLine = TimeSpan.FromDays(EditProjectDeadlineDays);
            
            var ex = _plannerService.UpdateProject(dummyUser, EditProject);
            if (ex != null)
            {
                ErrorMessage = _ls.Translate(ex.Message);
            }
            else
            {
                SuccessMessage = _ls.Translate("Project updated successfully.");
            }
            LoadProjects();
            return Page();
        }

        public IActionResult OnPostRemove(string guid)
        {
            var dummyUser = new JUser { Guid = "system_admin", UserType = UserType.ADMIN };
            var projectResult = _plannerService.GetProjectByGuid(guid);
            
            if (projectResult.Item1 == null && projectResult.Item2 != null)
            {
                var ex = _plannerService.RemoveProject(dummyUser, projectResult.Item2);
                if (ex != null)
                {
                    ErrorMessage = _ls.Translate(ex.Message);
                }
                else
                {
                    SuccessMessage = _ls.Translate("Project removed successfully.");
                }
            }
            else
            {
                ErrorMessage = _ls.Translate("Project not found.");
            }
            LoadProjects();
            return Page();
        }

        private void LoadProjects()
        {
            var result = _plannerService.GetAllProjects();
            if (result.Item1 == null && result.Item2 != null)
            {
                Projects = result.Item2.ToList();
            }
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
        public IActionResult OnPostLogout()
        {
            Response.Cookies.Delete(LoginHelper.LoginCookiesKey);
            return RedirectToPage("Login");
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
    
    
}