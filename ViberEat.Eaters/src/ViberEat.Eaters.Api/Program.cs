using ViberEat.Eaters.Api;
using ViberEat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults<ApplicationDbContext>();

var app = builder.Build();
app.MapApiDefaults();
app.UseFileServer();
app.Run();

public partial class Program { }
