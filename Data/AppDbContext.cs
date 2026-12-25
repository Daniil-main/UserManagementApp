using Microsoft.EntityFrameworkCore;
using UserManagementApp.Models;

namespace UserManagementApp.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.IsEmailConfirmed).HasDefaultValue(false);
            entity.Property(user => user.IsBlocked).HasDefaultValue(false);
            entity.Property(user => user.RegistrationTime).HasColumnType("timestamp with time zone");
            entity.Property(user => user.LastLoginTime).HasColumnType("timestamp with time zone");
        });
    }
}
