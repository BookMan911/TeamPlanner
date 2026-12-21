using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

namespace  TeamPlanner.Web.Pages;

public class UserDashboardModel : PageModel
{
    private readonly TeamPlannerService _planner;
    private readonly LanguageService _lang;

    public UserDashboardModel(TeamPlannerService planner, LanguageService lang)
    {
        _planner = planner;
        _lang = lang;
    }

    // ---- Current user (resolved from query/session; adapt to your auth) ----
    [BindProperty(SupportsGet = true)]
    public string UserGuid { get; set; } = string.Empty;

    public JUser? CurrentUser { get; private set; }

    // ---- Filter state ----
    [BindProperty(SupportsGet = true)] public string? StateFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? ModeratorFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int? DeadlineDaysMin { get; set; }
    [BindProperty(SupportsGet = true)] public int? DeadlineDaysMax { get; set; }
    [BindProperty(SupportsGet = true)] public string? SearchText { get; set; }

    // ---- Data for view ----
    public List<JTask> Tasks { get; private set; } = new();
    public Dictionary<string, string> ModeratorNames { get; private set; } = new();
    public List<JUser> Moderators { get; private set; } = new();

    // ---- Translated UI strings ----
    public Dictionary<string, string> T { get; private set; } = new();

    // ---- Feedback ----
    [TempData] public string? FlashMessage { get; set; }
    [TempData] public string? FlashError { get; set; }



    public IActionResult OnGet()
    {
        var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _planner);
        if (tokenErr != null)
        {
            return RedirectToPage("Login");
        }

        var (userErr, user) = LoginHelper.GetUserFromLoginToken(token, _planner);
        if (userErr != null)
        {
            return RedirectToPage("Login");
        }

        this.CurrentUser = user;

        // Build moderator lookup
        Moderators = _planner.GetAllUsersNotNull()
            .Where(u => u.UserType is UserType.MODERATOR or UserType.ADMIN)
            .ToList();

        foreach (var m in Moderators)
        {
            if (!string.IsNullOrWhiteSpace(m.Guid))
                ModeratorNames[m.Guid!] = m.Name ?? m.Guid!;
        }

        var all = _planner.GetAllTasksNotNull();

      //  Console.WriteLine("TASKS SIZE=" + all.Count);
        var query = all.Where(t => t.UserGuid == CurrentUser?.Guid);
      //  Console.WriteLine("CURRENT USER "+CurrentUser.Name+" "+CurrentUser.Name);

    if (!string.IsNullOrWhiteSpace(StateFilter) &&
            Enum.TryParse<TaskState>(StateFilter, true, out var st))
        {
            query = query.Where(t => t.TaskState == st);
        }
        
        if (!string.IsNullOrWhiteSpace(ModeratorFilter))
        {
            query = query.Where(t => t.ModeratorGuid == ModeratorFilter);
        }
        
        
        if (DeadlineDaysMin.HasValue)
        {
            var min = TimeSpan.FromDays(DeadlineDaysMin.Value);
            query = query.Where(t => t.DeadLine >= min);
        }

        if (DeadlineDaysMax.HasValue)
        {
            var max = TimeSpan.FromDays(DeadlineDaysMax.Value);
            query = query.Where(t => t.DeadLine <= max);
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var s = SearchText.Trim();
            query = query.Where(t =>
                (t.Content?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (t.TaskSortTag?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        Tasks = query
            .OrderBy(t => t.DeadLine)
            .ThenByDescending(t => t.PriorityLevel)
            .ToList();
       // Console.WriteLine("NOW TASKS SIZE="+query.Count());
        
        
        return Page();
    }

    /*public async Task OnGetAsync()
    {
        return;
     //   await LoadTranslationsAsync();

        /*var userLookup = _planner.GetUserByGuid(UserGuid);
        CurrentUser = userLookup.Item2;#1#

        var (tokenErr, token) = LoginHelper.GetLoginTokenSessionID(this, _planner);
        if (tokenErr != null)
        {
            RedirectToPage("Login");
        }
        /*if (CurrentUser is null)
        {
            // Fallback: if no guid supplied, show first user so page is usable in dev.
          //  var allUsers = _planner.GetAllUsersNotNull();
          //  CurrentUser = allUsers.FirstOrDefault();

        }#1#

        // Build moderator lookup
        Moderators = _planner.GetAllUsersNotNull()
            .Where(u => u.UserType is UserType.MODERATOR or UserType.ADMIN)
            .ToList();

        foreach (var m in Moderators)
        {
            if (!string.IsNullOrWhiteSpace(m.Guid))
                ModeratorNames[m.Guid!] = m.Name ?? m.Guid!;
        }

        // Load user's tasks
        var all = _planner.GetAllTasksNotNull();
        var query = all.Where(t => t.UserGuid == CurrentUser?.Guid);

        // ---- Apply filters ----
        if (!string.IsNullOrWhiteSpace(StateFilter) &&
            Enum.TryParse<TaskState>(StateFilter, true, out var st))
        {
            query = query.Where(t => t.TaskState == st);
        }

        if (!string.IsNullOrWhiteSpace(ModeratorFilter))
        {
            query = query.Where(t => t.ModeratorGuid == ModeratorFilter);
        }

        if (DeadlineDaysMin.HasValue)
        {
            var min = TimeSpan.FromDays(DeadlineDaysMin.Value);
            query = query.Where(t => t.DeadLine >= min);
        }

        if (DeadlineDaysMax.HasValue)
        {
            var max = TimeSpan.FromDays(DeadlineDaysMax.Value);
            query = query.Where(t => t.DeadLine <= max);
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var s = SearchText.Trim();
            query = query.Where(t =>
                (t.Content?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (t.TaskSortTag?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        Tasks = query
            .OrderBy(t => t.DeadLine)
            .ThenByDescending(t => t.PriorityLevel)
            .ToList();
    }*/

    // ---- Change task state ----
    public async Task<IActionResult> OnPostChangeStateAsync(
        string taskGuid, string newState, string userGuid)
    {
        await LoadTranslationsAsync();

        var userRes = _planner.GetUserByGuid(userGuid);
        var user = userRes.Item2;
        if (user is null)
        {
            
            return RedirectToPage("Login");
        }

        var taskRes = _planner.GetTaskByGuid(taskGuid);
        var task = taskRes.Item2;
        if (task is null)
        {
            FlashError = "Task not found.";
            return RedirectToPage(new { UserGuid = userGuid });
        }

        if (!Enum.TryParse<TaskState>(newState, true, out var parsed))
        {
            FlashError = "Invalid state.";
            return RedirectToPage(new { UserGuid = userGuid });
        }

        task.TaskState = parsed;

        // Moderator argument: keep existing moderator if present, else the user themselves
        JUser moderator = user;
        if (!string.IsNullOrWhiteSpace(task.ModeratorGuid))
        {
            var modRes = _planner.GetUserByGuid(task.ModeratorGuid!);
            if (modRes.Item2 is not null) moderator = modRes.Item2!;
        }

        var err = _planner.UpdateTask(moderator, user, task);
        if (err is not null)
        {
            FlashError = err.Message;
        }
        else
        {
            FlashMessage = $"{T.GetValueOrDefault("stateUpdated", "State updated")}: {parsed}";
        }

        return RedirectToPage(new
        {
            UserGuid = userGuid,
            StateFilter,
            ModeratorFilter,
            DeadlineDaysMin,
            DeadlineDaysMax,
            SearchText
        });
    }

    // ---- Add report tied to a task ----
    public async Task<IActionResult> OnPostAddReportAsync(
        string taskGuid, string userGuid, string content)
    {
        await LoadTranslationsAsync();

        var userRes = _planner.GetUserByGuid(userGuid);
        var user = userRes.Item2;
        var taskRes = _planner.GetTaskByGuid(taskGuid);
        var task = taskRes.Item2;

        if (user is null || task is null)
        {
            FlashError = "User or task not found.";
            return RedirectToPage(new { UserGuid = userGuid });
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            FlashError = "Report content cannot be empty.";
            return RedirectToPage(new { UserGuid = userGuid });
        }

        var report = new JReport
        {
            Content = content.Trim()
        };

        // AddReport sets Guid, UserGuid, TaskGuid, Date internally.
        var err = _planner.AddReport(user, task, report);
        if (err is not null)
            FlashError = err.Message;
        else
            FlashMessage = T.GetValueOrDefault("reportAdded", "Report added");

        return RedirectToPage(new
        {
            UserGuid = userGuid,
            StateFilter,
            ModeratorFilter,
            DeadlineDaysMin,
            DeadlineDaysMax,
            SearchText
        });
    }

    // ---- Translations (best-effort; falls back to English key) ----
    private async Task LoadTranslationsAsync()
    {
        var keys = new Dictionary<string, string>
        {
            ["title"] = "User Dashboard",
            ["myTasks"] = "My Tasks",
            ["filters"] = "Filters",
            ["state"] = "State",
            ["moderator"] = "Moderator",
            ["deadlineDaysMin"] = "Deadline (min days)",
            ["deadlineDaysMax"] = "Deadline (max days)",
            ["search"] = "Search",
            ["apply"] = "Apply",
            ["clear"] = "Clear",
            ["noTasks"] = "No tasks match the filters.",
            ["changeState"] = "Change State",
            ["addReport"] = "Add Report",
            ["reportContent"] = "Report content",
            ["submit"] = "Submit",
            ["cancel"] = "Cancel",
            ["priority"] = "Priority",
            ["deadline"] = "Deadline",
            ["sortTag"] = "Tag",
            ["content"] = "Content",
            ["stateUpdated"] = "State updated",
            ["reportAdded"] = "Report added",
            ["allStates"] = "All States",
            ["allModerators"] = "All Moderators",
            ["days"] = "days",
            ["unknownModerator"] = "Unknown Moderator",
            ["none"] = "None",
            ["undo"] = "UNDONE",
            ["working"] = "WORKING_IN",
            ["done"] = "DONE",
            ["canceled"] = "CANCELED",
            ["low"] = "LOW",
            ["normal"] = "NORMAL",
            ["high"] = "HIGH",
            ["urgent"] = "URGENT"
        };

        T = new Dictionary<string, string>();
        foreach (var kv in keys)
        {
            T[kv.Key] = await _lang.TranslateAsync(kv.Value);
        }
    }
}