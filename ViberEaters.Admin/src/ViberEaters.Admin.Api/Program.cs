using ViberEaters.Admin.Api;
using ViberEat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults<ApplicationDbContext>();
builder.AddRealmAuthentication();

var app = builder.Build();
app.MapApiDefaults();
app.MapRealmSession();
app.Run();

public partial class Program { }
