using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Entities;
using Hotel.Data;
using Hotel.Desktop.Helpers;
using Serilog;

namespace Hotel.Desktop.Views;

public partial class ClientsView : UserControl
{
    private int _currentPage = 1;
    private int? _selectedId;

    public ClientsView()
    {
        InitializeComponent();
        LoadData();
    }

    private void LoadData()
    {
        var term = SearchBox.Text.Trim().ToLower();

        using var db = new HotelDbContext();
        var query = db.Clients.AsQueryable();

        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(c =>
                c.FullName.ToLower().Contains(term) ||
                c.Email.ToLower().Contains(term));
        }

        query = query.OrderBy(c => c.FullName);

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
        FullNameBox.Text = "";
        EmailBox.Text = "";
        PhoneBox.Text = "";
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
        if (ItemsGrid.SelectedItem is not Client client)
        {
            return;
        }

        _selectedId = client.Id;
        FullNameBox.Text = client.FullName;
        EmailBox.Text = client.Email;
        PhoneBox.Text = client.Phone;
    }

    private void NewButton_Click(object sender, RoutedEventArgs e)
    {
        ClearForm();
        FullNameBox.Focus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var fullName = FullNameBox.Text.Trim();
        var email = EmailBox.Text.Trim();
        var phone = PhoneBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            MessageBox.Show("Full name and email are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new HotelDbContext();
        Client? client;

        if (_selectedId.HasValue)
        {
            client = db.Clients.Find(_selectedId.Value);
            if (client == null)
            {
                MessageBox.Show("Client no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ClearForm();
                LoadData();
                return;
            }
        }
        else
        {
            client = new Client();
            db.Clients.Add(client);
        }

        client.FullName = fullName;
        client.Email = email;
        client.Phone = phone;

        db.SaveChanges();
        Log.Information("Saved client {ClientId} ({FullName})", client.Id, client.FullName);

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

        if (db.Reservations.Any(r => r.ClientId == _selectedId.Value))
        {
            MessageBox.Show("Cannot delete a client who has reservations.", "Delete blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var client = db.Clients.Find(_selectedId.Value);
        if (client != null)
        {
            var name = client.FullName;
            var id = client.Id;
            db.Clients.Remove(client);
            db.SaveChanges();
            Log.Information("Deleted client {ClientId} ({FullName})", id, name);
        }

        ClearForm();
        LoadData();
    }
}
