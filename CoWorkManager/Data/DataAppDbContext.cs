using Microsoft.EntityFrameworkCore;
using CoWorkManager.Models;

namespace CoWorkManager.Data;

public class AppDbContext : DbContext
{
    public DbSet<ModelsPlaceType> PlaceTypes => Set<ModelsPlaceType>();
    public DbSet<ModelsPlace> Places => Set<ModelsPlace>();
    public DbSet<ModelsUser> Users => Set<ModelsUser>();
    public DbSet<ModelsBooking> Bookings => Set<ModelsBooking>();

    public AppDbContext() { }
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=app.db");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // --- PlaceType ---
        modelBuilder.Entity<ModelsPlaceType>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
        });

        // --- Place ---
        modelBuilder.Entity<ModelsPlace>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            
            // Связь Place -> PlaceType
            e.HasOne(x => x.Type)
             .WithMany(t => t.Places)
             .HasForeignKey(x => x.TypeId)
             .OnDelete(DeleteBehavior.Restrict); // Запрещаем удалять тип, если есть места
        });

        // --- User ---
        modelBuilder.Entity<ModelsUser>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.FullName).IsRequired().HasMaxLength(150);
            e.Property(x => x.Email).IsRequired().HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(20);

            // Email должен быть уникальным
            e.HasIndex(x => x.Email).IsUnique();
        });

        // --- Booking ---
        modelBuilder.Entity<ModelsBooking>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).IsRequired().HasMaxLength(50);

            // Связь Booking -> User
            e.HasOne(x => x.User)
             .WithMany(u => u.Bookings)
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Restrict); // Нельзя удалить юзера с активными бронями

            // Связь Booking -> Place
            e.HasOne(x => x.Place)
             .WithMany(p => p.Bookings)
             .HasForeignKey(x => x.PlaceId)
             .OnDelete(DeleteBehavior.Restrict); // Нельзя удалить место с бронями
        });
    }
}