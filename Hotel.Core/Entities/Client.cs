namespace Hotel.Core.Entities;

public class Client
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? PasswordHash { get; set; }
    public List<Reservation> Reservations { get; set; } = new();
}
