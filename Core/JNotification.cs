namespace TeamPlanner.Core;

public class JNotification
{
    public string? Guid { get; set; }
    public string? UserTarget { get; set; }
    public string? Content { get; set; }
    public string? Type { get; set; }

    public string? Date { get; set; }
    public bool Seen { get; set; }
    public bool IsPublic { get; set; }
    public UserType TypeTarget { get; set; }
}