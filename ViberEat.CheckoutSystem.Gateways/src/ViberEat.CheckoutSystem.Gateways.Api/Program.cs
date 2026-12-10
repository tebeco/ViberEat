using ViberEat.CheckoutSystem.Gateways.Api;
using ViberEat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddApiDefaults<ApplicationDbContext>();

var app = builder.Build();
app.MapApiDefaults();
app.Run();

public partial class Program { }
