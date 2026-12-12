using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data;

public static class ReservationService
{
    public static List<Room> GetAvailableRooms(int? roomTypeId, DateTime checkIn, DateTime checkOut)
    {
        var start = checkIn.Date;
        var end = checkOut.Date;

        if (end <= start)
        {
            return new List<Room>();
        }

        using var db = new HotelDbContext();
        var query = db.Rooms
            .Include(r => r.RoomType)
            .Where(r => r.IsActive);

        if (roomTypeId.HasValue)
        {
            query = query.Where(r => r.RoomTypeId == roomTypeId.Value);
        }

        query = query.Where(r => !db.Reservations.Any(res =>
            res.RoomId == r.Id &&
            res.Status == "Confirmed" &&
            res.CheckIn < end &&
            res.CheckOut > start));

        return query
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.Number)
            .ToList();
    }

    public static Reservation Create(int clientId, int roomId, DateTime checkIn, DateTime checkOut)
    {
        var start = checkIn.Date;
        var end = checkOut.Date;

        if (start < DateTime.Today)
        {
            throw new InvalidOperationException("Check-in date cannot be in the past.");
        }

        if (end <= start)
        {
            throw new InvalidOperationException("Check-out date must be after check-in date.");
        }

        using var db = new HotelDbContext();

        var room = db.Rooms
            .Include(r => r.RoomType)
            .FirstOrDefault(r => r.Id == roomId);

        if (room == null || !room.IsActive || room.RoomType == null)
        {
            throw new InvalidOperationException("The selected room is not available.");
        }

        if (!db.Clients.Any(c => c.Id == clientId))
        {
            throw new InvalidOperationException("Client account was not found.");
        }

        bool hasOverlap = db.Reservations.Any(res =>
            res.RoomId == roomId &&
            res.Status == "Confirmed" &&
            res.CheckIn < end &&
            res.CheckOut > start);

        if (hasOverlap)
        {
            throw new InvalidOperationException("This room is already booked for the selected dates.");
        }

        int nights = (end - start).Days;
        double totalPrice = nights * room.RoomType.PricePerNight;

        var reservation = new Reservation
        {
            ClientId = clientId,
            RoomId = roomId,
            CheckIn = start,
            CheckOut = end,
            Status = "Confirmed",
            TotalPrice = totalPrice,
            CreatedAt = DateTime.Now
        };

        db.Reservations.Add(reservation);
        db.SaveChanges();
        return reservation;
    }

    public static void Cancel(int reservationId)
    {
        using var db = new HotelDbContext();
        var reservation = db.Reservations.Find(reservationId);
        if (reservation == null)
        {
            throw new InvalidOperationException("Reservation was not found.");
        }

        reservation.Status = "Cancelled";
        db.SaveChanges();
    }

    public static double AmountPaid(Reservation r)
    {
        return r.Payments?.Sum(p => p.Amount) ?? 0;
    }

    public static bool IsPaid(Reservation r)
    {
        return AmountPaid(r) >= r.TotalPrice;
    }

    public static Reservation? GetFull(int id)
    {
        using var db = new HotelDbContext();
        return db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Room)
                .ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .FirstOrDefault(r => r.Id == id);
    }
}
