using System.Windows;
using System.Windows.Controls;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Desktop.Views;

public partial class DashboardView : UserControl
{
    private sealed class CheckInRow
    {
        public int Id { get; init; }
        public string ClientName { get; init; } = "";
        public string RoomNumber { get; init; } = "";
        public string RoomTypeName { get; init; } = "";
        public DateTime CheckOut { get; init; }
        public double TotalPrice { get; init; }
        public string PaymentLabel { get; init; } = "";
    }

    public DashboardView()
    {
        InitializeComponent();
        LoadDashboard();
    }

    private void DashboardView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            LoadDashboard();
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadDashboard();
    }

    private void LoadDashboard()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        using var db = new HotelDbContext();

        var checkInsToday = db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Room)
                .ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .Where(r => r.Status == "Confirmed" && r.CheckIn >= today && r.CheckIn < tomorrow)
            .OrderBy(r => r.Room!.Number)
            .ToList();

        CheckInsTodayText.Text = checkInsToday.Count.ToString();

        var activeRoomIds = db.Rooms
            .Where(r => r.IsActive)
            .Select(r => r.Id)
            .ToList();

        int occupiedToday = 0;
        if (activeRoomIds.Count > 0)
        {
            occupiedToday = db.Reservations
                .Where(r => r.Status == "Confirmed"
                    && activeRoomIds.Contains(r.RoomId)
                    && r.CheckIn <= today
                    && r.CheckOut > today)
                .Select(r => r.RoomId)
                .Distinct()
                .Count();
        }

        double occupancyPct = activeRoomIds.Count == 0
            ? 0
            : (occupiedToday * 100.0) / activeRoomIds.Count;
        OccupancyText.Text = $"{occupancyPct:F1}%";

        double totalRevenue = db.Payments.Sum(p => (double?)p.Amount) ?? 0;
        RevenueText.Text = totalRevenue.ToString("F2");

        var confirmed = db.Reservations
            .Include(r => r.Payments)
            .Where(r => r.Status == "Confirmed")
            .ToList();

        int unpaidCount = confirmed.Count(r => !ReservationService.IsPaid(r));
        UnpaidCountText.Text = unpaidCount.ToString();

        TodayCheckInsGrid.ItemsSource = checkInsToday.Select(r => new CheckInRow
        {
            Id = r.Id,
            ClientName = r.Client?.FullName ?? "",
            RoomNumber = r.Room?.Number ?? "",
            RoomTypeName = r.Room?.RoomType?.Name ?? "",
            CheckOut = r.CheckOut,
            TotalPrice = r.TotalPrice,
            PaymentLabel = ReservationService.IsPaid(r) ? "Paid" : "UNPAID"
        }).ToList();
    }
}
