using Microsoft.EntityFrameworkCore;

namespace BarFood.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
