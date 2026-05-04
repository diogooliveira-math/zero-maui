using Android.App;
using Android.Runtime;

namespace Zero.Mobile.Platforms.Android;

/// <summary>
/// Android Application subclass required by MAUI.
/// Calls <see cref="MauiProgram.CreateMauiApp"/> to build the DI container.
/// </summary>
[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership) { }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
