using System.Diagnostics;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace TeamPlanner.Core.Services;

public class TeamPlannerService
{
    private Dictionary<string, JUser> _users_by_guid = new Dictionary<string, JUser>();
    private Dictionary<string, JUser> _users_by_name = new Dictionary<string, JUser>();
    private Dictionary<string, JLoginToken> _login_token_by_guid = new();
    private Dictionary<string, JLoginToken> _login_token_by_token_text = new();
    private Dictionary<string, JLoginToken> _login_token_by_seesion_id = new();
    private Dictionary<string, JProject> _projects_by_guid = new();
    private Dictionary<string, JNotification> _notification_by_guid = new();


    private Dictionary<string, JReport> _reports_by_guid = new();

    private Dictionary<string, JTask> _tasks = new Dictionary<string, JTask>();
    public event Action<JUser> NEW_USER_ADDED;
    public event Action<JTask> NEW_TASK_ADDED;

    public static TeamPlannerService Instance = null;

    private readonly IConnectionMultiplexer _connectionMultiplexer;

    public TeamPlannerService(IConnectionMultiplexer connectionMultiplexer)
    {
        Instance = this;
        this._connectionMultiplexer = connectionMultiplexer;
    }

    public Exception? LoadFirstRunData()
    {
        try
        {
            var db = _connectionMultiplexer.GetDatabase();

            HashEntry[] usersHashEntries = db.HashGetAll(RedisHelper.UsersHashKey);

            foreach (HashEntry entry in usersHashEntries)
            {
                var parsed = JsonConvert.DeserializeObject<JUser>(entry.Value);
                this._users_by_guid[parsed.Guid] = parsed;
                this._users_by_name[parsed.Name] = parsed;
            }

            HashEntry[] tasksHashentries = db.HashGetAll(RedisHelper.TasksHashKey);

            foreach (HashEntry entry in tasksHashentries)
            {
                var parsed = JsonConvert.DeserializeObject<JTask>(entry.Value);
                this._tasks[parsed.Guid] = parsed;
            }

            HashEntry[] login_tokens = db.HashGetAll(RedisHelper.LoginTokensHashKey);
            foreach (HashEntry entry in login_tokens)
            {
                var parsed = JsonConvert.DeserializeObject<JLoginToken>(entry.Value);
                this._login_token_by_guid[parsed.Guid] = parsed;
                this._login_token_by_token_text[parsed.TokenText] = parsed;
                this._login_token_by_seesion_id[parsed.SessionID] = parsed;
            }

            HashEntry[] projects_entries = db.HashGetAll(RedisHelper.ProjectHashKey);
            foreach (HashEntry entry in projects_entries)
            {
                var parsed = JsonConvert.DeserializeObject<JProject>(entry.Value);
                this._projects_by_guid[parsed.Guid] = parsed;
            }
            HashEntry[] notifications_entries = db.HashGetAll(RedisHelper.NotificationHashKey);
            foreach (HashEntry entry in notifications_entries)
            {
                var parsed = JsonConvert.DeserializeObject<JNotification>(entry.Value);
                this._notification_by_guid[parsed.Guid] = parsed;
            }

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public string GetUniqeGuid()
    {
        string guid = Guid.NewGuid().ToString();
        while (true)
        {
            if (this._tasks.ContainsKey(guid) || this._users_by_guid.ContainsKey(guid) ||
                this._projects_by_guid.ContainsKey(guid) || this._reports_by_guid.ContainsKey(guid) ||
                this._login_token_by_guid.ContainsKey(guid) || this._notification_by_guid.ContainsKey(guid))
            {
                guid = Guid.NewGuid().ToString();
                continue;
            }

            break;
        }

        return guid;
    }
    // ... existing user methods ...


    public Tuple<Exception?, Type?> GetGuidObjectType(string guid)
    {
        try
        {
            if (this._tasks.ContainsKey(guid))
            {
                return new(null, typeof(JTask));
            }
            if (this._users_by_guid.ContainsKey(guid))
            {
                return new(null, typeof(JUser));
            }
            if (this._login_token_by_guid.ContainsKey(guid))
            {
                return new(null, typeof(JLoginToken));
            }
            if (this._projects_by_guid.ContainsKey(guid))
            {
                return new(null, typeof(JProject));
            }
            if (this._notification_by_guid.ContainsKey(guid))
            {
                return new(null, typeof(JNotification));
            }

            throw new Exception("Couldnt Find This Guid In All Dictionaries");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Tuple<Exception?, Dictionary<string, JTask>.KeyCollection?> GetTasksGuids()
    {
        try
        {
            return new Tuple<Exception?, Dictionary<string, JTask>.KeyCollection?>(null, this._tasks.Keys);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new Tuple<Exception?, Dictionary<string, JTask>.KeyCollection?>(e, null);
        }
    }

    public Tuple<Exception?, Dictionary<string, JTask>.ValueCollection?> GetAllTasks()
    {
        try
        {
            return new Tuple<Exception?, Dictionary<string, JTask>.ValueCollection?>(null, this._tasks.Values);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new Tuple<Exception?, Dictionary<string, JTask>.ValueCollection?>(e, null);
        }
    }

    public Dictionary<string, JTask>.ValueCollection GetAllTasksNotNull()
    {
        return this._tasks.Values;
    }

    public Tuple<Exception?, JTask?> GetTaskByGuid(string guid)
    {
        try
        {
            return new Tuple<Exception?, JTask?>(null, this._tasks[guid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new Tuple<Exception?, JTask?>(e, null);
        }
    }

    public Exception? AddTask(JUser moderator, JUser user, JTask task)
    {
        try
        {
            task.UserGuid = user.Guid;
            this._tasks[task.Guid] = task;


            this.NEW_TASK_ADDED?.Invoke(task);

            JNotification notification = new JNotification();
            notification.Guid = this.GetUniqeGuid();
            notification.IsPublic = false;
            notification.Date = DateTime.UtcNow.ToString("G");
            notification.Seen = false;
            notification.Type = "Task Add";
            notification.TypeTarget = UserType.USER;
            notification.UserTarget = user.Guid;
            notification.Content = $"{moderator.Name} Added Assigned New Task For You ";


            Exception ex = this.AddNotification(notification);
            if (ex != null)
            {
                throw ex;
            }


            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.TasksHashKey, task.Guid, JsonConvert.SerializeObject(task));

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? RemoveTask(string guid)
    {
        try
        {
            this._tasks.Remove(guid);

            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.TasksHashKey, guid);

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? UpdateTask(JUser moderator, JUser user, JTask task)
    {
        try
        {
            task.UserGuid = user.Guid;
            task.ModeratorGuid = moderator.Guid;
            this._tasks[task.Guid] = task;

            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.TasksHashKey, task.Guid, JsonConvert.SerializeObject(task));


            JNotification notification = new JNotification();
            notification.Guid = this.GetUniqeGuid();
            notification.IsPublic = false;
            notification.Date = DateTime.UtcNow.ToString("G");
            notification.Seen = false;
            notification.Type = "Task State Update";
            notification.TypeTarget = UserType.MODERATOR;
            notification.UserTarget = moderator.Guid;
            notification.Content = $"{user.Name} Updated Task State , Click To View";
            Exception ex = this.AddNotification(notification);
            if (ex != null)
            {
                throw ex;
            }

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }
    
    public Exception? EditTask(JUser moderator, JUser user, JTask task)
    {
        try
        {
            task.UserGuid = user.Guid;
            task.ModeratorGuid = moderator.Guid;
            this._tasks[task.Guid] = task;

            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.TasksHashKey, task.Guid, JsonConvert.SerializeObject(task));


            JNotification notification = new JNotification();
            notification.Guid = this.GetUniqeGuid();
            notification.IsPublic = false;
            notification.Date = DateTime.UtcNow.ToString("G");
            notification.Seen = false;
            notification.TypeTarget = UserType.USER;
            notification.UserTarget = user.Guid;
            notification.Type = "Task Edit";
            notification.Content = $"{moderator.Name} Edited Your Task , Click To View";
            Exception ex = this.AddNotification(notification);
            if (ex != null)
            {
                throw ex;
            }

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Tuple<Exception?, JUser?> GetUserByGuid(string guid)
    {
        try
        {
            return new Tuple<Exception?, JUser?>(null, this._users_by_guid[guid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new Tuple<Exception?, JUser?>(e, null);
        }
    }

    public Tuple<Exception?, JUser?> GetUserByName(string name)
    {
        try
        {
            return new Tuple<Exception?, JUser?>(null, this._users_by_name[name]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new Tuple<Exception?, JUser?>(e, null);
        }
    }

    public Tuple<Exception?, Dictionary<string, JUser>.ValueCollection?> GetAllUsers()
    {
        try
        {
            return new Tuple<Exception?, Dictionary<string, JUser>.ValueCollection?>(null, this._users_by_guid.Values);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new Tuple<Exception?, Dictionary<string, JUser>.ValueCollection?>(e, null);
        }
    }

    public Dictionary<string, JUser>.ValueCollection GetAllUsersNotNull()
    {
        return this._users_by_guid.Values;
    }

    public Exception? RemoveUser(JUser moderator, JUser user)
    {
        try
        {
            if (moderator == null)
                return new ArgumentNullException(nameof(moderator));

            if (moderator.UserType != UserType.MODERATOR && moderator.UserType != UserType.ADMIN)
                return new UnauthorizedAccessException("User level doesn't have permission to remove user.");

            if (user == null)
                return new ArgumentNullException(nameof(user));

            if (string.IsNullOrWhiteSpace(user.Guid))
                return new ArgumentException("User guid is required for removal.", nameof(user));

            if (!this._users_by_guid.TryGetValue(user.Guid, out var existing))
                return new KeyNotFoundException($"User with guid '{user.Guid}' was not found.");

            // Remove from guid index
            this._users_by_guid.Remove(user.Guid);

            // Remove from name index only if it still points at this instance
            if (!string.IsNullOrWhiteSpace(existing.Name) &&
                this._users_by_name.TryGetValue(existing.Name, out var byName) &&
                ReferenceEquals(byName, existing))
            {
                this._users_by_name.Remove(existing.Name);
            }

            // Also drop any login tokens belonging to this user
            var tokensToRemove = this._login_token_by_guid.Values
                .Where(t => t.UserGuid == existing.Guid)
                .ToList();

            foreach (var token in tokensToRemove)
            {
                this.RemoveLoginToken(token);
            }

            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.UsersHashKey, user.Guid);


            // If there is a removal event, invoke it (optional — add one if you want)
            // this.USER_REMOVED?.Invoke(existing);

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? AddUser(JUser moderator, JUser user)
    {
        try
        {
            Console.WriteLine("New User Added " + user);
            if (moderator.UserType != UserType.MODERATOR && moderator.UserType != UserType.ADMIN)
            {
                throw new Exception("user level doesnt have the permission to add user");
            }

            if (user == null)
                return new ArgumentNullException(nameof(user));

            if (string.IsNullOrWhiteSpace(user.Guid))
                user.Guid = this.GetUniqeGuid();

            if (this._users_by_guid.ContainsKey(user.Guid))
                return new InvalidOperationException($"User with guid '{user.Guid}' already exists.");

            if (!string.IsNullOrWhiteSpace(user.Name) && this._users_by_name.ContainsKey(user.Name))
                return new InvalidOperationException($"User with name '{user.Name}' already exists.");

            this._users_by_guid[user.Guid] = user;

            if (!string.IsNullOrWhiteSpace(user.Name))
                this._users_by_name[user.Name] = user;
            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.UsersHashKey, user.Guid, JsonConvert.SerializeObject(user));

            this.NEW_USER_ADDED?.Invoke(user);

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? RemoveUser(string guid)
    {
        try
        {
            var user = this.GetUserByGuid(guid);
            this._users_by_guid.Remove(guid);
            this._users_by_name.Remove(user.Item2.Name);
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? UpdateUser(JUser moderator, JUser user)
    {
        try
        {
            if (user == null)
                return new ArgumentNullException(nameof(user));

            if (string.IsNullOrWhiteSpace(user.Guid))
                return new ArgumentException("User guid is required for update.", nameof(user));

            if (!this._users_by_guid.TryGetValue(user.Guid, out var existing))
                return new KeyNotFoundException($"User with guid '{user.Guid}' was not found.");

            // If the name changed, keep the name index in sync.
            if (!string.Equals(existing.Name, user.Name, StringComparison.Ordinal))
            {
                if (!string.IsNullOrWhiteSpace(existing.Name) &&
                    this._users_by_name.TryGetValue(existing.Name, out var byOldName) &&
                    ReferenceEquals(byOldName, existing))
                {
                    this._users_by_name.Remove(existing.Name);
                }

                if (!string.IsNullOrWhiteSpace(user.Name))
                {
                    if (this._users_by_name.TryGetValue(user.Name, out var byNewName) &&
                        !ReferenceEquals(byNewName, existing))
                    {
                        return new InvalidOperationException($"User with name '{user.Name}' already exists.");
                    }

                    this._users_by_name[user.Name] = user;
                }
            }

            this._users_by_guid[user.Guid] = user;
            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.UsersHashKey, user.Guid, JsonConvert.SerializeObject(user));
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? AddLoginToken(JLoginToken token)
    {
        try
        {
            this._login_token_by_guid[token.Guid] = token;
            this._login_token_by_token_text[token.TokenText] = token;
            this._login_token_by_seesion_id[token.SessionID] = token;
            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.LoginTokensHashKey, token.Guid, JsonConvert.SerializeObject(token));
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);

            return e;
        }
    }


    public Exception? UpdateLoginToken(JLoginToken token)
    {
        try
        {
            var old_token = this._login_token_by_guid[token.Guid];
            var ex1 = this.RemoveLoginToken(old_token);
            if (ex1 != null)
            {
                throw ex1;
            }

            var ex2 = this.AddLoginToken(token);
            if (ex2 != null)
            {
                throw ex2;
            }

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);

            return e;
        }
    }

    public Exception? RemoveLoginToken(JLoginToken token)
    {
        try
        {
            if (_login_token_by_guid.ContainsKey(token.Guid))
            {
                _login_token_by_guid.Remove(token.Guid);
            }

            if (_login_token_by_token_text.ContainsKey(token.TokenText))
            {
                _login_token_by_token_text.Remove(token.TokenText);
            }

            if (_login_token_by_seesion_id.ContainsKey(token.SessionID))
            {
                _login_token_by_seesion_id.Remove(token.Guid);
            }

            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.LoginTokensHashKey, token.Guid);
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Tuple<Exception?, JLoginToken> GetLoginTokenByGuid(string guid)
    {
        try
        {
            return new(null, this._login_token_by_guid[guid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Tuple<Exception?, JLoginToken> GetLoginTokenByTokenText(string tokenText)
    {
        try
        {
            return new(null, this._login_token_by_token_text[tokenText]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Tuple<Exception?, JLoginToken> GetLoginTokenBySessionID(string sessionid)
    {
        try
        {
            return new(null, this._login_token_by_seesion_id[sessionid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Exception? RemoveProject(JUser user, JProject project)
    {
        try
        {
            if (user.UserType == UserType.USER)
            {
                throw new Exception("You Dont Have Pemission To Do This Operation");
            }

            if (this._projects_by_guid.ContainsKey(project.Guid))
            {
                this._projects_by_guid.Remove(project.Guid);
            }

            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.ProjectHashKey, project.Guid);

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? UpdateProject(JUser user, JProject project)
    {
        try
        {
            if (user.UserType == UserType.USER)
            {
                throw new Exception("You Dont Have Pemission To Do This Operation");
            }


            this._projects_by_guid[project.Guid] = project;
            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.ProjectHashKey, project.Guid, JsonConvert.SerializeObject(project));

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Tuple<Exception?, JProject?> GetProjectByGuid(string guid)
    {
        try
        {
            return new(null, this._projects_by_guid[guid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }


    public Tuple<Exception?, Dictionary<string, JProject>.ValueCollection?> GetAllProjects()
    {
        try
        {
            return new(null, this._projects_by_guid.Values);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Dictionary<string, JProject>.ValueCollection? GetAllProjectNotNull()
    {
        return this._projects_by_guid.Values;
    }

    public Exception? AddProject(JUser user, JProject project)
    {
        try
        {
            if (user.UserType == UserType.USER)
            {
                throw new Exception("You Dont Have Pemission To Do This Operation");
            }


            this._projects_by_guid[project.Guid] = project;
            _connectionMultiplexer.GetDatabase()
                .HashSet(RedisHelper.ProjectHashKey, project.Guid, JsonConvert.SerializeObject(project));
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? RemoveProject(string guid)
    {
        try
        {
            this._projects_by_guid.Remove(guid);
            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.ProjectHashKey, guid);
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? AddReport(JUser user, JTask task, JReport report)
    {
        try
        {
            report.Guid = this.GetUniqeGuid();
            report.UserGuid = user.Guid;
            report.TaskGuid = task.Guid;
            report.Date = DateTime.UtcNow.ToString("G");
            this._reports_by_guid[report.Guid] = report;
            this._connectionMultiplexer.GetDatabase().HashSet(RedisHelper.ReportHashKey, report.Guid,
                JsonConvert.SerializeObject(report));

            var (modErr,mod) = this.GetUserByGuid(task.ModeratorGuid);
            if (modErr != null)
            {
                throw modErr;
            }

            JNotification notification = new JNotification();
            notification.Guid = this.GetUniqeGuid();
            notification.IsPublic = false;
            notification.Date = DateTime.UtcNow.ToString("G");
            notification.Seen = false;
            notification.Type = "Report Add";
            notification.TypeTarget = UserType.MODERATOR;
            notification.UserTarget = mod.Guid;
            notification.Content = $"{user.Name} Posted New Report On His Task";


            Exception ex = this.AddNotification(notification);
            if (ex != null)
            {
                throw ex;
            }
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? UpdateReport(JUser user, JTask task, JReport report)
    {
        try
        {
            report.Guid = this.GetUniqeGuid();
            report.UserGuid = user.Guid;
            report.TaskGuid = task.Guid;
            //   report.Date = DateTime.UtcNow.ToString("G");
            this._reports_by_guid[report.Guid] = report;
            this._connectionMultiplexer.GetDatabase().HashSet(RedisHelper.ReportHashKey, report.Guid,
                JsonConvert.SerializeObject(report));
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? RemoveReport(string guid)
    {
        try
        {
            this._reports_by_guid.Remove(guid);
            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.ReportHashKey, guid);
            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Tuple<Exception?, JReport> GetReportByGuid(string guid)
    {
        try
        {
            return new(null, this._reports_by_guid[guid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Tuple<Exception?, Dictionary<string, JNotification>.ValueCollection> GetAllNotifications()
    {
        try
        {
            return new(null, this._notification_by_guid.Values);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }

    public Exception? AddNotification(JNotification notification)
    {
        try
        {
            this._notification_by_guid[notification.Guid] = notification;
            this._connectionMultiplexer.GetDatabase().HashSet(RedisHelper.NotificationHashKey, notification.Guid,
                JsonConvert.SerializeObject(notification));

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? MarkNotificationAsSeen(string guid)
    {
        try
        {
            if (!this._notification_by_guid.TryGetValue(guid, out var notification))
            {
                return new KeyNotFoundException($"Notification '{guid}' was not found.");
            }

            notification.Seen = true;
            this._notification_by_guid[guid] = notification;
            this._connectionMultiplexer.GetDatabase().HashSet(
                RedisHelper.NotificationHashKey,
                guid,
                JsonConvert.SerializeObject(notification));

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Exception? RemoveNotification(string guid)
    {
        try
        {
            this._notification_by_guid.Remove(guid);
            this._connectionMultiplexer.GetDatabase().HashDelete(RedisHelper.NotificationHashKey, guid);

            return null;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return e;
        }
    }

    public Tuple<Exception?, JNotification?> GetNotificationByGuid(string guid)
    {
        try
        {
            return new(null, this._notification_by_guid[guid]);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return new(e, null);
        }
    }
}
