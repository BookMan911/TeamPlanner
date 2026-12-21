namespace TeamPlanner.Core;

public class JReport
{
    public string? Guid { get; set; }
    public string? Date { get; set; }
    public string? UserGuid { get; set; }
    public string? TaskGuid { get; set; }
    public string? Content { get; set; }

    public List<string> Attachments = new();
}