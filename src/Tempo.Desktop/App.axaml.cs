using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Serilog;
using Tempo.Desktop.ViewModels;
using Tempo.Desktop.Views;
using Tempo.Persistence.Sqlite;

namespace Tempo.Desktop;

public sealed class App : Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        InitialiseDatabase();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = new MainViewModel() };
        base.OnFrameworkInitializationCompleted();
    }

    private static void InitialiseDatabase()
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tempo");
            Directory.CreateDirectory(dir);
            var applied = new MigrationRunner(new SqliteConnectionFactory(Path.Combine(dir, "tempo.db")))
                .MigrateAsync().GetAwaiter().GetResult();
            Log.Information("Database ready; applied migrations: {Applied}", applied);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Database initialisation failed");
        }
    }
}
