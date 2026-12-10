using Microsoft.EntityFrameworkCore;

namespace VibeEat.Communications.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
