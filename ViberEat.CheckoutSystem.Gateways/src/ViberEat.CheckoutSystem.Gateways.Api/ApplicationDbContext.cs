using Microsoft.EntityFrameworkCore;

namespace ViberEat.CheckoutSystem.Gateways.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
