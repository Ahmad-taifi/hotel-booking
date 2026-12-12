using Hotel.Core.Entities;

namespace Hotel.Data;

public static class DbSeeder
{
    public static void Init()
    {
        using var db = new HotelDbContext();
        db.Database.EnsureCreated();

        if (!db.Users.Any())
        {
            db.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                FullName = "Administrator",
                Role = "Admin"
            });
            db.SaveChanges();
        }

        if (!db.RoomTypes.Any())
        {
            var types = new List<RoomType>
            {
                new() { Name = "Single", PricePerNight = 300, Capacity = 1 },
                new() { Name = "Double", PricePerNight = 500, Capacity = 2 },
                new() { Name = "Suite", PricePerNight = 900, Capacity = 3 },
                new() { Name = "Family", PricePerNight = 700, Capacity = 4 }
            };

            db.RoomTypes.AddRange(types);
            db.SaveChanges();

            if (!db.Rooms.Any())
            {
                for (int i = 0; i < types.Count; i++)
                {
                    int floor = i + 1;
                    for (int n = 1; n <= 3; n++)
                    {
                        db.Rooms.Add(new Room
                        {
                            Number = $"{floor}0{n}",
                            Floor = floor,
                            IsActive = true,
                            RoomTypeId = types[i].Id
                        });
                    }
                }
                db.SaveChanges();
            }
        }
    }
}
