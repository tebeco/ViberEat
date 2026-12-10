using Microsoft.EntityFrameworkCore;

namespace ViberEaters.Admin.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
