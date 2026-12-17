using Microsoft.EntityFrameworkCore;
using SportBook.Api.Models;

namespace SportBook.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Field> Fields => Set<Field>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>().Property(u => u.OwnerRequest).IsConcurrencyToken();
        modelBuilder.Entity<User>().Property(u => u.Role).IsConcurrencyToken();
        modelBuilder.Entity<Booking>().HasIndex(b => b.CheckoutId).IsUnique();
        modelBuilder.Entity<Booking>().Property(b => b.Status).IsConcurrencyToken();
        modelBuilder.Entity<Booking>().Property(b => b.CheckoutId).IsConcurrencyToken();


        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();
            
        modelBuilder.Entity<Field>()
            .Property(f => f.PricePerHour)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Field>()
            .HasOne(f => f.Owner)
            .WithMany(u => u.OwnedFields)
            .HasForeignKey(f => f.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Customer)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Field)
            .WithMany(f => f.Bookings)
            .HasForeignKey(b => b.FieldId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
