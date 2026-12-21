namespace TeamPlanner.Core;

public class JLoginToken
{
    public string ValidUntil { get; set; }
    
    public string UserGuid { get; set; }
    
    public string Guid { get; set; }
    
    public bool Canceled { get; set; }
    
    public string TokenText { get; set; }

    public string SessionID { get; set; }

    public string SessionCreationTime { get; set; }

} 