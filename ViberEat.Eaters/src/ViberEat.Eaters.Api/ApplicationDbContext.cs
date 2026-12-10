using Microsoft.EntityFrameworkCore;

namespace ViberEat.Eaters.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
