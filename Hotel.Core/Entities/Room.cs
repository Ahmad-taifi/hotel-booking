namespace Hotel.Core.Entities;

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int Floor { get; set; }
    public bool IsActive { get; set; } = true;
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
}
