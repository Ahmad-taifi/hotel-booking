namespace Hotel.Core.Entities;

public class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public double PricePerNight { get; set; }
    public int Capacity { get; set; }
    public string? ImagePath { get; set; }
    public List<Room> Rooms { get; set; } = new();
}
