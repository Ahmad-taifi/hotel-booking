using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Entities;
using Hotel.Data;
using Hotel.Desktop.Helpers;
using Serilog;

namespace Hotel.Desktop.Views;

public partial class UsersView : UserControl
{
    private int _currentPage = 1;
    private int? _selectedId;

    public UsersView()
    {
        InitializeComponent();
        LoadData();
    }

    private void LoadData()
    {
        var term = SearchBox.Text.Trim().ToLower();

        using var db = new HotelDbContext();
        var query = db.Users.AsQueryable();

        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(u =>
                u.Username.ToLower().Contains(term) ||
                u.FullName.ToLower().Contains(term));
        }

        query = query.OrderBy(u => u.Username);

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
        UsernameBox.Text = "";
        FullNameBox.Text = "";
        RoleCombo.SelectedIndex = 0;
        PasswordBox.Password = "";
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
        if (ItemsGrid.SelectedItem is not User user)
        {
            return;
        }

        _selectedId = user.Id;
        UsernameBox.Text = user.Username;
        FullNameBox.Text = user.FullName;
        RoleCombo.SelectedIndex = user.Role == "Receptionist" ? 1 : 0;
        PasswordBox.Password = "";
    }

    private void NewButton_Click(object sender, RoutedEventArgs e)
    {
        ClearForm();
        UsernameBox.Focus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameBox.Text.Trim();
        var fullName = FullNameBox.Text.Trim();
        var role = (RoleCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Admin";
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName))
        {
            MessageBox.Show("Username and full name are required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!_selectedId.HasValue && string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Password is required for a new user.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new HotelDbContext();
        bool duplicateUsername = db.Users.Any(u =>
            u.Username.ToLower() == username.ToLower() &&
            (!_selectedId.HasValue || u.Id != _selectedId.Value));

        if (duplicateUsername)
        {
            MessageBox.Show("A user with this username already exists.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        User? user;
        if (_selectedId.HasValue)
        {
            user = db.Users.Find(_selectedId.Value);
            if (user == null)
            {
                MessageBox.Show("User no longer exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ClearForm();
                LoadData();
                return;
            }
        }
        else
        {
            user = new User();
            db.Users.Add(user);
        }

        user.Username = username;
        user.FullName = fullName;
        user.Role = role;
        if (!string.IsNullOrWhiteSpace(password))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        }

        db.SaveChanges();
        Log.Information("Saved user {UserId} ({Username}, {Role})", user.Id, user.Username, user.Role);

        ClearForm();
        LoadData();
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_selectedId.HasValue)
        {
            return;
        }

        if (Session.CurrentUser?.Id == _selectedId.Value)
        {
            MessageBox.Show("You cannot delete the currently signed-in user.", "Delete blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new HotelDbContext();
        var user = db.Users.Find(_selectedId.Value);
        if (user != null)
        {
            if (user.Role == "Admin" && db.Users.Count(u => u.Role == "Admin") <= 1)
            {
                MessageBox.Show("Cannot delete the last Admin user.", "Delete blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var id = user.Id;
            var username = user.Username;
            db.Users.Remove(user);
            db.SaveChanges();
            Log.Information("Deleted user {UserId} ({Username})", id, username);
        }

        ClearForm();
        LoadData();
    }
}
