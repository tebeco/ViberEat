using Microsoft.EntityFrameworkCore;

namespace KixFood.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
