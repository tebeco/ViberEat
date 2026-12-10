using Microsoft.EntityFrameworkCore;

namespace ViberEat.Referential.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
