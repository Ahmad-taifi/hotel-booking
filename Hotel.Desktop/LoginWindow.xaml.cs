using System.Windows;
using Hotel.Data;
using Serilog;

namespace Hotel.Desktop;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        UsernameBox.Focus();
    }

    private void SignIn_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameBox.Text.Trim();
        var password = PasswordBox.Password;

        using var db = new HotelDbContext();
        var user = db.Users.FirstOrDefault(u => u.Username == username);

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            Log.Warning("Failed sign-in attempt for username {Username}", username);
            ErrorText.Text = "Invalid username or password";
            return;
        }

        Session.CurrentUser = user;
        Log.Information("User {Username} signed in", user.Username);

        var main = new MainWindow();
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }
}
