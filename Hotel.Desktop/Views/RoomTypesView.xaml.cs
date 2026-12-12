using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Entities;
using Hotel.Data;
using Hotel.Desktop.Helpers;
using Microsoft.Win32;
using Serilog;

namespace Hotel.Desktop.Views;

public partial class RoomTypesView : UserControl
{
    private int _currentPage = 1;
    private int? _selectedId;

    public RoomTypesView()
    {
        InitializeComponent();
        LoadData();
    }

    private void LoadData()
    {
        var term = SearchBox.Text.Trim().ToLower();

        using var db = new HotelDbContext();
        var query = db.RoomTypes.AsQueryable();

        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(rt => rt.Name.ToLower().Contains(term));
        }

        query = query.OrderBy(rt => rt.Name);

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
        NameBox.Text = "";
        PriceBox.Text = "";
        CapacityBox.Text = "";
        ImagePathBox.Text = "";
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
        if (ItemsGrid.SelectedItem is not RoomType roomType)
        {
            return;
        }

        _selectedId = roomType.Id;
        NameBox.Text = roomType.Name;
        PriceBox.Text = roomType.PricePerNight.ToString();
        CapacityBox.Text = roomType.Capacity.ToString();
        ImagePathBox.Text = roomType.ImagePath ?? "";
    }

    private void BrowseImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.webp)|*.png;*.jpg;*.jpeg;*.bmp;*.webp|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            ImagePathBox.Text = dialog.FileName;
        }
    }

    private void NewButton_Click(object sender, RoutedEventArgs e)
    {
        ClearForm();
        NameBox.Focus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Name is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!double.TryParse(PriceBox.Text.Trim(), out double price) || price < 0)
        {
            MessageBox.Show("Price per night must be a valid non-negative number.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(CapacityBox.Text.Trim(), out int capacity) || capacity <= 0)
        {
            MessageBox.Show("Capacity must be a valid positive whole number.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var imagePath = string.IsNullOrWhiteSpace(ImagePathBox.Text) ? null : ImagePathBox.Text.Trim();

        using var db = new HotelDbContext();
        RoomType? roomType;

        if (_selectedId.HasValue)
        {
            roomType = db.RoomTypes.Find(_selectedId.Value);
            if (roomType == null)
            {
                MessageBox.Show("Room type no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ClearForm();
                LoadData();
                return;
            }
        }
        else
        {
            roomType = new RoomType();
            db.RoomTypes.Add(roomType);
        }

        roomType.Name = name;
        roomType.PricePerNight = price;
        roomType.Capacity = capacity;
        roomType.ImagePath = imagePath;

        db.SaveChanges();
        Log.Information("Saved room type {RoomTypeId} ({Name})", roomType.Id, roomType.Name);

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

        if (db.Rooms.Any(r => r.RoomTypeId == _selectedId.Value))
        {
            MessageBox.Show("Cannot delete a room type that has rooms.", "Delete blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var roomType = db.RoomTypes.Find(_selectedId.Value);
        if (roomType != null)
        {
            var name = roomType.Name;
            var id = roomType.Id;
            db.RoomTypes.Remove(roomType);
            db.SaveChanges();
            Log.Information("Deleted room type {RoomTypeId} ({Name})", id, name);
        }

        ClearForm();
        LoadData();
    }
}
