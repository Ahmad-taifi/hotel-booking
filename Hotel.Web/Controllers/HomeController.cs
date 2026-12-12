using System.Diagnostics;
using Hotel.Data;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        using var db = new HotelDbContext();
        var roomTypes = db.RoomTypes
            .OrderBy(rt => rt.PricePerNight)
            .ToList();
        return View(roomTypes);
    }

    public IActionResult RoomImage(int id)
    {
        using var db = new HotelDbContext();
        var roomType = db.RoomTypes.Find(id);
        if (roomType == null || string.IsNullOrWhiteSpace(roomType.ImagePath))
        {
            return NotFound();
        }

        if (!System.IO.File.Exists(roomType.ImagePath))
        {
            return NotFound();
        }

        var ext = Path.GetExtension(roomType.ImagePath).ToLowerInvariant();
        var contentType = ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            _ => "application/octet-stream"
        };

        return PhysicalFile(roomType.ImagePath, contentType);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
