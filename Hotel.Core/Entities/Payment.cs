namespace Hotel.Core.Entities;

public class Payment
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public double Amount { get; set; }
    public DateTime PaidOn { get; set; } = DateTime.Now;
    public string Method { get; set; } = "Cash";
}
