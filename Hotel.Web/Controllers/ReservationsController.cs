using Hotel.Core.Services;
using Hotel.Data;
using Hotel.Web.Helpers;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Web.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private const int PageSize = 5;

    [HttpGet]
    public IActionResult Index(int page = 1)
    {
        var clientId = User.GetClientId();
        if (!clientId.HasValue)
        {
            return Challenge();
        }

        using var db = new HotelDbContext();
        var query = db.Reservations
            .Include(r => r.Room)
                .ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.ClientId == clientId.Value)
            .OrderByDescending(r => r.Id);

        int totalCount = query.Count();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        int currentPage = Math.Clamp(page, 1, totalPages);

        var items = query
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return View(new MyReservationsViewModel
        {
            Reservations = items,
            CurrentPage = currentPage,
            TotalPages = totalPages
        });
    }

    [HttpGet]
    public IActionResult DownloadPdf(int id)
    {
        var clientId = User.GetClientId();
        if (!clientId.HasValue)
        {
            return Challenge();
        }

        var reservation = ReservationService.GetFull(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (reservation.ClientId != clientId.Value)
        {
            return Forbid();
        }

        var pdf = PdfService.GenerateReservationVoucher(reservation);
        return File(pdf, "application/pdf", $"voucher-{reservation.Id}.pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(int id, int page = 1)
    {
        var clientId = User.GetClientId();
        if (!clientId.HasValue)
        {
            return Challenge();
        }

        using var db = new HotelDbContext();
        var reservation = db.Reservations.Find(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (reservation.ClientId != clientId.Value)
        {
            return Forbid();
        }

        if (reservation.Status == "Confirmed" && reservation.CheckIn.Date >= DateTime.Today)
        {
            ReservationService.Cancel(id);
            Log.Information("Client {ClientId} cancelled reservation {ReservationId}", clientId.Value, id);
            TempData["Success"] = $"Reservation #RES-{id} has been cancelled.";
        }
        else
        {
            TempData["Error"] = "Only future confirmed reservations can be cancelled.";
        }

        return RedirectToAction(nameof(Index), new { page });
    }
}
