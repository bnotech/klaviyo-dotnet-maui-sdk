using Android.App;
using Android.Runtime;

namespace Klaviyo.Maui.Sample;

[Application]
public sealed class MainApplication(nint handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

[Activity(MainLauncher = true, Exported = true, Theme = "@style/Maui.MainTheme")]
public sealed class MainActivity : MauiAppCompatActivity;
