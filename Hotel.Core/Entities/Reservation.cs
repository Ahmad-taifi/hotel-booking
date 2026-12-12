namespace Hotel.Core.Entities;

public class Reservation
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public string Status { get; set; } = "Confirmed";
    public double TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<Payment> Payments { get; set; } = new();
}
