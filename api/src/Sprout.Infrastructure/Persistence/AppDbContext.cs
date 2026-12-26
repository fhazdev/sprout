using Microsoft.EntityFrameworkCore;

namespace Sprout.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
