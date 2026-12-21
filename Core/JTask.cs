using TeamPlanner.Core.Services;

namespace TeamPlanner.Core;

public class JTask
{
    public string? Guid { get; set; }
    public string? UserGuid { get; set; }
    
    public string? ProjectGuid { get; set; }
    public string? ModeratorGuid { get; set; }
    
    public PriorityLevel PriorityLevel { get; set; }
    
    public TaskState TaskState { get; set; }

    public string? Content { get; set; }

    public string? TaskSortTag { get; set; }
    
    
    public TimeSpan DeadLine { get; set; }
    
     

    public JTask()
    {
    }
}