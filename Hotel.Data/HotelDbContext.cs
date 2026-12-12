using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data;

public class HotelDbContext : DbContext
{
    public HotelDbContext()
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HotelBooking");
            Directory.CreateDirectory(folder);
            var dbPath = Path.Combine(folder, "hotel.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }
}
