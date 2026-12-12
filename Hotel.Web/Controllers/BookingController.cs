using Hotel.Core.Services;
using Hotel.Data;
using Hotel.Web.Helpers;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace Hotel.Web.Controllers;

[Authorize]
public class BookingController : Controller
{
    [HttpGet]
    public IActionResult Index(int? roomTypeId, DateTime? checkIn, DateTime? checkOut)
    {
        var start = (checkIn ?? DateTime.Today.AddDays(1)).Date;
        var end = (checkOut ?? DateTime.Today.AddDays(2)).Date;

        var model = BuildViewModel(roomTypeId, start, end);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Confirm(int roomId, DateTime checkIn, DateTime checkOut, int? roomTypeId)
    {
        var clientId = User.GetClientId();
        if (!clientId.HasValue)
        {
            return Challenge();
        }

        try
        {
            var reservation = ReservationService.Create(clientId.Value, roomId, checkIn, checkOut);
            var full = ReservationService.GetFull(reservation.Id);
            Log.Information("Web reservation {ReservationId} created by client {ClientId}", reservation.Id, clientId.Value);

            if (full?.Client != null && !string.IsNullOrWhiteSpace(full.Client.Email))
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var pdf = PdfService.GenerateReservationVoucher(full);
                        var body =
                            $"Dear {full.Client.FullName},\n\n" +
                            $"Your reservation #RES-{full.Id} at Atlas Hotel is confirmed.\n" +
                            $"Room: {full.Room?.Number} ({full.Room?.RoomType?.Name})\n" +
                            $"Check-in: {full.CheckIn:yyyy-MM-dd}\n" +
                            $"Check-out: {full.CheckOut:yyyy-MM-dd}\n" +
                            $"Total: {full.TotalPrice:F2}\n\n" +
                            "Please find your PDF voucher attached.\n\nAtlas Hotel";

                        await EmailService.SendAsync(
                            full.Client.Email,
                            $"Atlas Hotel - Reservation #RES-{full.Id} Confirmed",
                            body,
                            pdf,
                            $"voucher-{full.Id}.pdf");
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Background confirmation email failed for reservation {ReservationId}", full.Id);
                    }
                });
            }

            TempData["Success"] = $"Reservation #RES-{reservation.Id} confirmed! A confirmation email with your voucher is being sent.";
            return RedirectToAction("Index", "Reservations");
        }
        catch (InvalidOperationException ex)
        {
            var model = BuildViewModel(roomTypeId, checkIn.Date, checkOut.Date, ex.Message);
            return View("Index", model);
        }
    }

    private static BookingViewModel BuildViewModel(int? roomTypeId, DateTime start, DateTime end, string? error = null)
    {
        using var db = new HotelDbContext();
        var roomTypes = db.RoomTypes.OrderBy(rt => rt.PricePerNight).ToList();

        if (error == null)
        {
            if (start < DateTime.Today)
            {
                error = "Check-in date cannot be in the past.";
            }
            else if (end <= start)
            {
                error = "Check-out date must be after check-in date.";
            }
        }

        var available = error == null
            ? ReservationService.GetAvailableRooms(roomTypeId, start, end)
            : new();

        return new BookingViewModel
        {
            RoomTypeId = roomTypeId,
            CheckIn = start,
            CheckOut = end,
            RoomTypes = roomTypes,
            AvailableRooms = available,
            ErrorMessage = error
        };
    }
}
