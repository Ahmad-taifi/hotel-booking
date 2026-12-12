using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using CsvHelper;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Hotel.Data;
using Hotel.Desktop.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using Serilog;

namespace Hotel.Desktop.Views;

public partial class ReservationsView : UserControl
{
    private sealed class ComboOption
    {
        public int? Id { get; init; }
        public string Name { get; init; } = "";
    }

    [CsvRecord]
    internal sealed partial class ReservationRow
    {
        public int Id { get; set; }
        public string Client { get; set; } = "";
        public string RoomNumber { get; set; } = "";
        public string RoomType { get; set; } = "";
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public string Status { get; set; } = "";
        public double Total { get; set; }
        public double PaidAmount { get; set; }
        public string Payment { get; set; } = "";
    }

    private readonly bool _initialized;
    private int _currentPage = 1;
    private int? _selectedReservationId;
    private List<ReservationRow> _filteredRows = new();

    public ReservationsView()
    {
        InitializeComponent();
        CheckInPicker.SelectedDate = DateTime.Today.AddDays(1);
        CheckOutPicker.SelectedDate = DateTime.Today.AddDays(2);
        LoadLookups();
        _initialized = true;
        LoadData();
    }

    private void ReservationsView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible && _initialized)
        {
            LoadLookups();
            LoadData();
        }
    }

    private void LoadLookups()
    {
        var selectedClientId = ClientCombo.SelectedValue;
        var selectedRoomTypeId = (RoomTypeCombo.SelectedItem as ComboOption)?.Id;

        using var db = new HotelDbContext();
        ClientCombo.ItemsSource = db.Clients
            .OrderBy(c => c.FullName)
            .ToList();

        if (selectedClientId != null)
        {
            ClientCombo.SelectedValue = selectedClientId;
        }

        var roomTypes = new List<ComboOption> { new() { Id = null, Name = "Any" } };
        roomTypes.AddRange(db.RoomTypes
            .OrderBy(rt => rt.Name)
            .Select(rt => new ComboOption { Id = rt.Id, Name = rt.Name }));

        RoomTypeCombo.ItemsSource = roomTypes;
        RoomTypeCombo.SelectedItem = roomTypes.FirstOrDefault(rt => rt.Id == selectedRoomTypeId) ?? roomTypes[0];
    }

    private void LoadData()
    {
        var term = SearchBox.Text.Trim().ToLower();
        var statusFilter = (StatusFilterCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
        var sortOption = (SortCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Newest";

        using var db = new HotelDbContext();
        var query = db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Room)
                .ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Payments)
            .AsQueryable();

        if (statusFilter != "All")
        {
            query = query.Where(r => r.Status == statusFilter);
        }

        if (!string.IsNullOrEmpty(term))
        {
            bool isId = int.TryParse(term, out int searchId);
            query = query.Where(r =>
                (r.Client != null && r.Client.FullName.ToLower().Contains(term)) ||
                (isId && r.Id == searchId));
        }

        query = sortOption == "Check-in date"
            ? query.OrderBy(r => r.CheckIn).ThenByDescending(r => r.Id)
            : query.OrderByDescending(r => r.Id);

        _filteredRows = query.ToList()
            .Select(r => new ReservationRow
            {
                Id = r.Id,
                Client = r.Client?.FullName ?? "",
                RoomNumber = r.Room?.Number ?? "",
                RoomType = r.Room?.RoomType?.Name ?? "",
                CheckIn = r.CheckIn,
                CheckOut = r.CheckOut,
                Status = r.Status,
                Total = r.TotalPrice,
                PaidAmount = ReservationService.AmountPaid(r),
                Payment = ReservationService.IsPaid(r) ? "Paid" : "UNPAID"
            })
            .ToList();

        ItemsGrid.ItemsSource = PaginationHelper.ApplyPage(
            _filteredRows,
            ref _currentPage,
            PageText,
            PrevButton,
            NextButton);
    }

    private void ClearSelection()
    {
        _selectedReservationId = null;
        SelectedInfoText.Text = "Select a reservation from the table.";
        PaymentAmountBox.Text = "";
        ItemsGrid.SelectedItem = null;
    }

    private void FilterChanged(object sender, EventArgs e)
    {
        if (!_initialized)
        {
            return;
        }

        _currentPage = 1;
        LoadData();
    }

    private void PrevButton_Click(object sender, RoutedEventArgs e)
    {
        _currentPage--;
        LoadData();
    }

    private void NextButton_Click(object sender, RoutedEventArgs e)
    {
        _currentPage++;
        LoadData();
    }

    private void ItemsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ItemsGrid.SelectedItem is not ReservationRow row)
        {
            return;
        }

        _selectedReservationId = row.Id;
        double remaining = Math.Max(0, row.Total - row.PaidAmount);
        SelectedInfoText.Text = $"#RES-{row.Id} — {row.Client} (Room {row.RoomNumber}, {row.Status}, {row.Payment})";
        PaymentAmountBox.Text = remaining > 0 ? remaining.ToString("F2") : "";
    }

    private void FindRoomsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!CheckInPicker.SelectedDate.HasValue || !CheckOutPicker.SelectedDate.HasValue)
        {
            MessageBox.Show("Please choose both Check-in and Check-out dates.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var checkIn = CheckInPicker.SelectedDate.Value.Date;
        var checkOut = CheckOutPicker.SelectedDate.Value.Date;
        if (checkOut <= checkIn)
        {
            MessageBox.Show("Check-out date must be after Check-in date.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var roomTypeId = (RoomTypeCombo.SelectedItem as ComboOption)?.Id;
        var rooms = ReservationService.GetAvailableRooms(roomTypeId, checkIn, checkOut);

        var options = rooms.Select(r => new ComboOption
        {
            Id = r.Id,
            Name = $"{r.Number} - {r.RoomType?.Name} ({r.RoomType?.PricePerNight:F2}/night)"
        }).ToList();

        RoomCombo.ItemsSource = options;
        if (options.Count > 0)
        {
            RoomCombo.SelectedIndex = 0;
        }
        else
        {
            MessageBox.Show("No available rooms found for the selected dates.", "Availability", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void CreateReservationButton_Click(object sender, RoutedEventArgs e)
    {
        if (ClientCombo.SelectedValue is not int clientId)
        {
            MessageBox.Show("Please select a client.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if ((RoomCombo.SelectedItem as ComboOption)?.Id is not int roomId)
        {
            MessageBox.Show("Please find and select an available room.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!CheckInPicker.SelectedDate.HasValue || !CheckOutPicker.SelectedDate.HasValue)
        {
            MessageBox.Show("Please select Check-in and Check-out dates.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var reservation = ReservationService.Create(
                clientId,
                roomId,
                CheckInPicker.SelectedDate.Value,
                CheckOutPicker.SelectedDate.Value);

            Log.Information("Created reservation {ReservationId} for client {ClientId} in room {RoomId}",
                reservation.Id, clientId, roomId);

            RoomCombo.ItemsSource = null;
            ClearSelection();
            LoadData();
            MessageBox.Show($"Reservation #RES-{reservation.Id} created (Total: {reservation.TotalPrice:F2}).",
                "Reservation created", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Cannot create reservation", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error creating reservation");
            MessageBox.Show($"Failed to create reservation: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelReservationButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedReservationId.HasValue)
        {
            MessageBox.Show("Please select a reservation first.", "Selection required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            ReservationService.Cancel(_selectedReservationId.Value);
            Log.Information("Cancelled reservation {ReservationId}", _selectedReservationId.Value);
            ClearSelection();
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void AddPaymentButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedReservationId.HasValue)
        {
            MessageBox.Show("Please select a reservation first.", "Selection required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!double.TryParse(PaymentAmountBox.Text.Trim(), out double amount) || amount <= 0)
        {
            MessageBox.Show("Payment amount must be a positive number.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var method = (PaymentMethodCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Cash";

        using var db = new HotelDbContext();
        var reservation = db.Reservations.Find(_selectedReservationId.Value);
        if (reservation == null)
        {
            MessageBox.Show("Reservation no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            ClearSelection();
            LoadData();
            return;
        }

        var payment = new Payment
        {
            ReservationId = reservation.Id,
            Amount = amount,
            Method = method,
            PaidOn = DateTime.Now
        };

        db.Payments.Add(payment);
        db.SaveChanges();

        Log.Information("Added payment {PaymentId} of {Amount} ({Method}) for reservation {ReservationId}",
            payment.Id, payment.Amount, payment.Method, reservation.Id);

        ClearSelection();
        LoadData();
    }

    private void GeneratePdfButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedReservationId.HasValue)
        {
            MessageBox.Show("Please select a reservation first.", "Selection required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var full = ReservationService.GetFull(_selectedReservationId.Value);
        if (full == null)
        {
            MessageBox.Show("Reservation no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            FileName = $"voucher-{full.Id}.pdf"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var pdfBytes = PdfService.GenerateReservationVoucher(full);
            File.WriteAllBytes(dialog.FileName, pdfBytes);
            Log.Information("Generated PDF voucher for reservation {ReservationId} at {FilePath}", full.Id, dialog.FileName);

            Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to generate PDF for reservation {ReservationId}", full.Id);
            MessageBox.Show($"Failed to generate PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SendEmailButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedReservationId.HasValue)
        {
            MessageBox.Show("Please select a reservation first.", "Selection required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var full = ReservationService.GetFull(_selectedReservationId.Value);
        if (full == null)
        {
            MessageBox.Show("Reservation no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (string.IsNullOrWhiteSpace(full.Client?.Email))
        {
            MessageBox.Show("This client does not have an email address.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SendEmailButton.IsEnabled = false;
        try
        {
            var pdfBytes = await Task.Run(() => PdfService.GenerateReservationVoucher(full));
            var body =
                $"Dear {full.Client.FullName},\n\n" +
                $"Your reservation #RES-{full.Id} at Atlas Hotel is {full.Status}.\n" +
                $"Room: {full.Room?.Number} ({full.Room?.RoomType?.Name})\n" +
                $"Check-in: {full.CheckIn:yyyy-MM-dd}\n" +
                $"Check-out: {full.CheckOut:yyyy-MM-dd}\n" +
                $"Total: {full.TotalPrice:F2}\n\n" +
                "Please find your PDF voucher attached.\n\nAtlas Hotel";

            await EmailService.SendAsync(
                full.Client.Email,
                $"Atlas Hotel - Reservation #RES-{full.Id}",
                body,
                pdfBytes,
                $"voucher-{full.Id}.pdf");

            Log.Information("Triggered confirmation email for reservation {ReservationId} to {Email}", full.Id, full.Client.Email);
            MessageBox.Show($"Confirmation email processed for {full.Client.Email}.", "Email sent", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to send confirmation email for reservation {ReservationId}", full.Id);
            MessageBox.Show($"Failed to send email: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SendEmailButton.IsEnabled = true;
        }
    }

    private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"reservations-{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            using var csv = CsvWriter.ToFile(dialog.FileName, new CsvWriterOptions
            {
                FormatProvider = CultureInfo.InvariantCulture
            });
            csv.WriteRecords(_filteredRows);

            Log.Information("Exported {Count} reservations to CSV {FilePath}", _filteredRows.Count, dialog.FileName);
            MessageBox.Show($"Exported {_filteredRows.Count} reservation(s) to CSV.", "Export complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to export reservations CSV");
            MessageBox.Show($"Failed to export CSV: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
