using Microsoft.EntityFrameworkCore;
using StudentWalletAPI.Models;

namespace StudentWalletAPI.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Student> Students { get; set; }
    public DbSet<Wallet> Wallets { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Service> Services { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Student>()
            .HasIndex(s => s.StudentNumber)
            .IsUnique();

        modelBuilder.Entity<Wallet>()
            .HasIndex(w => w.WalletNumber)
            .IsUnique();

        modelBuilder.Entity<Wallet>()
            .HasOne(w => w.Student)
            .WithOne(s => s.Wallet)
            .HasForeignKey<Wallet>(w => w.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.SenderWallet)
            .WithMany(w => w.SentTransactions)
            .HasForeignKey(t => t.SenderWalletId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.ReceiverWallet)
            .WithMany(w => w.ReceivedTransactions)
            .HasForeignKey(t => t.ReceiverWalletId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => t.ReferenceNumber)
            .IsUnique();

        // Seed services
        modelBuilder.Entity<Service>().HasData(
            new Service { ServiceId = 1, ServiceName = "Cafeteria", Description = "Campus cafeteria meals", DefaultAmount = 2000m, IsActive = true },
            new Service { ServiceId = 2, ServiceName = "Printing", Description = "Document printing services", DefaultAmount = 500m, IsActive = true },
            new Service { ServiceId = 3, ServiceName = "Transport", Description = "Campus shuttle transport", DefaultAmount = 1000m, IsActive = true },
            new Service { ServiceId = 4, ServiceName = "Library", Description = "Library fine payments", DefaultAmount = 300m, IsActive = true },
            new Service { ServiceId = 5, ServiceName = "Gym", Description = "Campus gym access", DefaultAmount = 3000m, IsActive = true }
        );
    }
}
