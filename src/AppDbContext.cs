using Microsoft.EntityFrameworkCore;
using SchulIT.Mvp.Models;

namespace SchulIT.Mvp.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminUser>()
            .HasIndex(x => x.NormalizedUserName)
            .IsUnique();
        modelBuilder.Entity<Incident>()
            .HasIndex(x => x.CreatedAtUtc);
    }
}
