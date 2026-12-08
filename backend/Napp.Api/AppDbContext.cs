using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Profile> Profiles => Set<Profile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Job>().HasIndex(job => job.ExternalId).IsUnique();
        modelBuilder.Entity<Job>().OwnsMany(job => job.Requirements, requirements => requirements.ToJson());
        modelBuilder.Entity<Profile>().HasData(new Profile { Id = 1, Content = "" });
    }
}
