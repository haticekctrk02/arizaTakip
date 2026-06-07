using System.Configuration;
using System.Data;
using System.Windows;

namespace TeknikPanel;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        
        // Login ekranını başlat
        var loginWindow = new LoginWindow();
        loginWindow.Show();
    }
}

