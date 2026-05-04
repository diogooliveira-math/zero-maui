using Microsoft.Maui.Controls;
using Zero.Mobile.Views;

namespace Zero.Mobile;

/// <summary>
/// Application entry point. Sets <see cref="Application.MainPage"/> to the
/// DI-resolved <see cref="MainPage"/>.
/// </summary>
public partial class App : Microsoft.Maui.Controls.Application
{
    public App(MainPage mainPage)
    {
        InitializeComponent();
        MainPage = mainPage;
    }
}
