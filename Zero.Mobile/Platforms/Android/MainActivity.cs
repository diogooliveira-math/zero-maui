using Android.App;
using Android.Content.PM;

namespace Zero.Mobile.Platforms.Android;

/// <summary>
/// The single Android Activity that hosts the MAUI application.
/// MAUI manages the Activity lifecycle internally — no override is needed here.
/// </summary>
[Activity(
    Theme              = "@style/Maui.SplashTheme",
    MainLauncher       = true,
    ConfigurationChanges =
        ConfigChanges.ScreenSize   |
        ConfigChanges.Orientation  |
        ConfigChanges.UiMode       |
        ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity { }
