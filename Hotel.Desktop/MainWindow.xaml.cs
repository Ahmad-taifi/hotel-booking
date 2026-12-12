using System.Windows;
using Serilog;

namespace Hotel.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        UserInfoText.Text = Session.CurrentUser != null
            ? $"Signed in as: {Session.CurrentUser.FullName} ({Session.CurrentUser.Role})"
            : "Hotel Booking Management";
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        Log.Information("User {Username} signed out", Session.CurrentUser?.Username ?? "");
        Session.CurrentUser = null;

        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}
