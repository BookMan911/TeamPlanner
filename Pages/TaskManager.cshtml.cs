using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace TeamPlanner.UI.Pages;

public class TaskManagerModel : PageModel
{
    private readonly TeamPlannerService _plannerService;
    private readonly LanguageService _languageService;

    public List<JTask> Tasks { get; set; } = new();
    public List<JUser> Users { get; set; } = new();
    public List<JProject> Projects { get; set; } = new();
    public string ErrorMessage { get; set; } = "";

    public TaskManagerModel(TeamPlannerService plannerService, LanguageService languageService)
    {
        _plannerService = plannerService;
        _languageService = languageService;
    }

    public IActionResult  OnGet()
    {
        ReadLanguageFromCookie();


        var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _plannerService);
        if (tokenErr != null)
        {
            return  RedirectToPage("/Error", new
            {
                title = "Error Occurred",
                message =  tokenErr.Message
            });
        }

        var (userErr, user) = LoginHelper.GetUserFromLoginToken(token, _plannerService);
        if (userErr != null)
        {
            return  RedirectToPage("/Error", new
            {
                title = "Error Occurred",
                message =  userErr.Message
            });
        }

        if (user.UserType == UserType.USER)
        {
            return  RedirectToPage("/Error", new
            {
                title = "Error Occurred",
                message = "You Done Have Permission To Access This Page"
            });
        }
        /*var (err, user) = this.GetCurrentUser();
        if (err != null)
        {

            return  RedirectToPage("/Error", new
            {
                title = "Error Occurred",
                message =  err.Message
            });
        }*/

        LoadData();
        return Page();
    }

    public IActionResult OnPostSave(
        string? guid,
        string? content,
        PriorityLevel priorityLevel,
        TaskState taskState,
        string? userGuid,
        string? projectGuid,
        double deadlineHours,
        string? taskSortTag)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                ErrorMessage = _languageService.Translate("Task content is required");
                LoadData();
                return Page();
            }
            var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _plannerService);
            if (tokenErr != null)
            {
                return  RedirectToPage("/Error", new
                {
                    title = "Error Occurred",
                    message =  tokenErr.Message
                });
            }

            var (userErr, user) = LoginHelper.GetUserFromLoginToken(token, _plannerService);
            if (userErr != null)
            {
                return  RedirectToPage("/Error", new
                {
                    title = "Error Occurred",
                    message =  userErr.Message
                });
            }

            if (user.UserType == UserType.USER)
            {
                return  RedirectToPage("/Error", new
                {
                    title = "Error Occurred",
                    message = "You Done Have Permission To Access This Page"
                });
            }

            var res = _plannerService.GetUserByGuid(userGuid);
            if (res.Item1 != null)
            {
                return  RedirectToPage("/Error", new
                {
                    title = "Error Occurred",
                    message = res.Item1.Message
                });
            }





            var task = new JTask
            {
                Guid = string.IsNullOrWhiteSpace(guid) ? _plannerService.GetUniqeGuid() : guid,
                Content = content,
                PriorityLevel = priorityLevel,
                TaskState = taskState,
                UserGuid =  userGuid,
                ProjectGuid = string.IsNullOrWhiteSpace(projectGuid) ? null : projectGuid,
                ModeratorGuid = user.Guid,
                DeadLine = TimeSpan.FromHours(deadlineHours),
                TaskSortTag = string.IsNullOrWhiteSpace(taskSortTag) ? null : taskSortTag
            };

            Exception? result;
            var existing = _plannerService.GetTaskByGuid(task.Guid);
            if (existing.Item2 != null)
            {
                result = _plannerService.UpdateTask(user, res.Item2, task);
            }
            else
            {
                result = _plannerService.AddTask(user, res.Item2, task);
            }

            if (result != null)
            {
                ErrorMessage = $"Error saving task: {result.Message}";
                LoadData();
                return Page();
            }

            return RedirectToPage();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error saving task: {ex.Message}";
            LoadData();
            return Page();
        }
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
    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete(LoginHelper.LoginCookiesKey);
        return RedirectToPage("Login");
    }
    public IActionResult OnPostDelete(string guid)
    {
        try
        {
            // TeamPlannerService doesn't expose RemoveTask in the provided code.
            // Add a RemoveTask method to the service and call it here.
            ErrorMessage = _languageService.Translate("Task deletion is not yet implemented in the service");
            LoadData();
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error deleting task: {ex.Message}";
            LoadData();
            return Page();
        }
    }

   

    private void LoadData()
    {
        try
        {
            if (string.IsNullOrEmpty(ErrorMessage))
            {
                ErrorMessage = "";
            }

            var tasksResult = _plannerService.GetAllTasks();
            if (tasksResult.Item1 != null)
            {
                ErrorMessage = $"Error loading tasks: {tasksResult.Item1.Message}";
            }
            else
            {
                Tasks = tasksResult.Item2?.ToList() ?? new List<JTask>();
            }

            Users = _plannerService.GetAllUsersNotNull()?.ToList() ?? new List<JUser>();
            Projects = _plannerService.GetAllProjectNotNull()?.ToList() ?? new List<JProject>();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading data: {ex.Message}";
        }
    }

    public string GetUserName(string? userGuid)
    {
        if (string.IsNullOrEmpty(userGuid)) return "-";
        var user = Users.FirstOrDefault(u => u.Guid == userGuid);
        return user?.Name ?? "-";
    }

    public string GetProjectName(string? projectGuid)
    {
        if (string.IsNullOrEmpty(projectGuid)) return "-";
        var project = Projects.FirstOrDefault(p => p.Guid == projectGuid);
        return project?.Name ?? "-";
    }

    public string FormatDeadline(TimeSpan deadline)
    {
        if (deadline.TotalHours >= 24)
        {
            var days = (int)deadline.TotalDays;
            var hours = deadline.Hours;
            return $"{days}d {hours}h";
        }
        return $"{(int)deadline.TotalHours}h {deadline.Minutes}m";
    }

    public string GetPriorityClass(PriorityLevel priority)
    {
        return priority switch
        {
            PriorityLevel.LOW => "priority-low",
            PriorityLevel.NORMAL => "priority-normal",
            PriorityLevel.HIGH => "priority-high",
            PriorityLevel.URGENT => "priority-urgent",
            _ => ""
        };
    }

    public string GetStateClass(TaskState state)
    {
        return state switch
        {
            TaskState.UNDONE => "state-undone",
            TaskState.WORKING_IN => "state-working",
            TaskState.DONE => "state-done",
            TaskState.CANCELED => "state-canceled",
            _ => ""
        };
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