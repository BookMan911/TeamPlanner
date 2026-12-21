using Newtonsoft.Json;
using TeamPlanner.Core.Services;

namespace TeamPlanner.Core;

public class JUser
{
    
    public string? Guid { get; set; }
    public string? Name { get; set; }
    public string? Password { get; set; }
    public UserType UserType { get; set; }
    public string? CreationDate { get; set; }
    public UserState UserState { get; set; }

    public JUser()
    {
     
    }

    public override string ToString()
    {
        return JsonConvert.SerializeObject(this);
    }
}