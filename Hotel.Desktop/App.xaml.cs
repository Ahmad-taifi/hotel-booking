using System.Windows;
using Hotel.Data;
using Serilog;

namespace Hotel.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File("logs/hotel-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        DbSeeder.Init();
        Log.Information("Application started");

        var login = new LoginWindow();
        login.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
