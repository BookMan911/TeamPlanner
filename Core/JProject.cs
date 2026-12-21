namespace TeamPlanner.Core;

public class JProject
{
    public string? Name { get; set; }
    public string? Guid { get; set; }
    public string? Description { get; set; }
    public string? CreationDate { get; set; }
    public TimeSpan DeadLine { get; set; }
}