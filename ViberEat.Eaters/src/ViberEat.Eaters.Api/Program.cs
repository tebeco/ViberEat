using ViberEat.Eaters.Api;
using ViberEat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults<ApplicationDbContext>();
builder.AddRealmAuthentication();

var app = builder.Build();
app.MapApiDefaults();
app.MapRealmSession();
app.UseFileServer();
app.Run();

public partial class Program { }
