using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Entities;
using Hotel.Data;
using Hotel.Desktop.Helpers;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Desktop.Views;

public partial class RoomsView : UserControl
{
    private int _currentPage = 1;
    private int? _selectedId;

    public RoomsView()
    {
        InitializeComponent();
        LoadRoomTypes();
        LoadData();
    }

    private void RoomsView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            var selectedTypeId = RoomTypeCombo.SelectedValue;
            LoadRoomTypes();
            RoomTypeCombo.SelectedValue = selectedTypeId;
            LoadData();
        }
    }

    private void LoadRoomTypes()
    {
        using var db = new HotelDbContext();
        RoomTypeCombo.ItemsSource = db.RoomTypes
            .OrderBy(rt => rt.Name)
            .ToList();
    }

    private void LoadData()
    {
        var term = SearchBox.Text.Trim().ToLower();

        using var db = new HotelDbContext();
        var query = db.Rooms
            .Include(r => r.RoomType)
            .AsQueryable();

        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(r => r.Number.ToLower().Contains(term));
        }

        query = query.OrderBy(r => r.Floor).ThenBy(r => r.Number);

        ItemsGrid.ItemsSource = PaginationHelper.ApplyPage(
            query,
            ref _currentPage,
            PageText,
            PrevButton,
            NextButton);
    }

    private void ClearForm()
    {
        _selectedId = null;
        NumberBox.Text = "";
        FloorBox.Text = "";
        RoomTypeCombo.SelectedIndex = -1;
        IsActiveCheck.IsChecked = true;
        ItemsGrid.SelectedItem = null;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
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
        if (ItemsGrid.SelectedItem is not Room room)
        {
            return;
        }

        _selectedId = room.Id;
        NumberBox.Text = room.Number;
        FloorBox.Text = room.Floor.ToString();
        RoomTypeCombo.SelectedValue = room.RoomTypeId;
        IsActiveCheck.IsChecked = room.IsActive;
    }

    private void NewButton_Click(object sender, RoutedEventArgs e)
    {
        ClearForm();
        NumberBox.Focus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var number = NumberBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(number))
        {
            MessageBox.Show("Room number is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(FloorBox.Text.Trim(), out int floor))
        {
            MessageBox.Show("Floor must be a valid whole number.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (RoomTypeCombo.SelectedValue is not int roomTypeId)
        {
            MessageBox.Show("Please select a room type.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new HotelDbContext();
        Room? room;

        if (_selectedId.HasValue)
        {
            room = db.Rooms.Find(_selectedId.Value);
            if (room == null)
            {
                MessageBox.Show("Room no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ClearForm();
                LoadData();
                return;
            }
        }
        else
        {
            room = new Room();
            db.Rooms.Add(room);
        }

        room.Number = number;
        room.Floor = floor;
        room.RoomTypeId = roomTypeId;
        room.IsActive = IsActiveCheck.IsChecked == true;

        db.SaveChanges();
        Log.Information("Saved room {RoomId} (Number {Number})", room.Id, room.Number);

        ClearForm();
        LoadData();
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedId.HasValue)
        {
            return;
        }

        using var db = new HotelDbContext();

        if (db.Reservations.Any(r => r.RoomId == _selectedId.Value))
        {
            MessageBox.Show("Cannot delete a room that has reservations.", "Delete blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var room = db.Rooms.Find(_selectedId.Value);
        if (room != null)
        {
            var number = room.Number;
            var id = room.Id;
            db.Rooms.Remove(room);
            db.SaveChanges();
            Log.Information("Deleted room {RoomId} (Number {Number})", id, number);
        }

        ClearForm();
        LoadData();
    }
}
