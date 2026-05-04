using Microsoft.Extensions.Logging;
using Zero.Application.Interfaces;
using Zero.Infrastructure.Persistence;
using Zero.Mobile.Dispatching;
using Zero.Mobile.Views;
using Zero.Presentation.ViewModels;

namespace Zero.Mobile;

/// <summary>
/// Composition root for the Zero application.
/// All dependency injection wiring lives here — nowhere else.
/// </summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                // No custom fonts — system defaults are used.
                // To add a font: drop the file in Resources/Fonts/,
                // add <MauiFont Include="..."/> to the .csproj, then:
                // fonts.AddFont("MyFont-Regular.ttf", "MyFont");
            });

        // ── Persistence ─────────────────────────────────────────────────────
        // On Android, LocalApplicationData maps to:
        //   /data/data/com.zero.app/files/
        // This directory is private to the app, writable without permissions,
        // and survives app updates (but NOT uninstalls).
        string dataFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "zero_list.json");

        // ── Services ────────────────────────────────────────────────────────
        // Singleton: one repository and one dispatcher for the app's lifetime.
        builder.Services.AddSingleton<IShoppingRepository>(_ => new JsonShoppingRepository(dataFile));
        builder.Services.AddSingleton<IUiDispatcher, MauiUiDispatcher>();

        // ── Presentation ────────────────────────────────────────────────────
        // Transient: a fresh ViewModel and Page are created on each navigation.
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();

        return builder.Build();
    }
}
