using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<CvDocument> Cvs => Set<CvDocument>();
    public DbSet<SearchFilter> SearchFilters => Set<SearchFilter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Job>().HasIndex(job => job.ExternalId).IsUnique();
        modelBuilder.Entity<Job>().OwnsMany(job => job.Requirements, requirements => requirements.ToJson());
        modelBuilder.Entity<Job>().OwnsMany(job => job.StatusHistory, history => history.ToJson());
        modelBuilder.Entity<SearchFilter>().HasData(new SearchFilter { Id = 1, Regions = ["zdoY_6u5_Krt"], IncludeRemote = true });
        modelBuilder.Entity<Profile>().HasData(new Profile { Id = 1, Content = "" });
    }
}
