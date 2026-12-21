using Newtonsoft.Json;
using StackExchange.Redis;
using TeamPlanner.Core;
using TeamPlanner.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Logging.AddConsole();

builder.Services.AddTransient<LanguageService>();

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect("localhost:6379")
);
builder.Services.AddSingleton<TeamPlannerService>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var lang_service=scope.ServiceProvider.GetRequiredService<LanguageService>();
    var planner = scope.ServiceProvider.GetRequiredService<TeamPlannerService>();
    var admin = new JUser();
    admin.Guid = "BAB85A42-0162-4847-9B5D-96E34AB64ADD";
    admin.Name="Admin";
    admin.Password = "supersuper";
    admin.UserType = UserType.ADMIN;
    admin.CreationDate = DateTime.Now.ToString("G");
    planner.AddUser(admin, admin);
    var user_to_store = new HashEntry[]
    {
        
        
        new(admin.Guid,JsonConvert.SerializeObject(admin))
    };
    


    var redis = scope.ServiceProvider.GetRequiredService<IConnectionMultiplexer>();
    
    var db = redis.GetDatabase();
    TimeSpan ts=db.Ping();
    db.HashSet(RedisHelper.UsersHashKey,user_to_store);
     
  
    planner.LoadFirstRunData();


}
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

 
app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();