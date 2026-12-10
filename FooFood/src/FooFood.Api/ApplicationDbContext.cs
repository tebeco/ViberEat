using Microsoft.EntityFrameworkCore;

namespace FooFood.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
