using Microsoft.EntityFrameworkCore;

namespace ViberEat.Emails.Api;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options);
