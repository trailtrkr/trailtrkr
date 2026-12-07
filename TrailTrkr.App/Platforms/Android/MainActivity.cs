using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace TrailTrkr.App
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            if (Window is { } window)
            {
                var controller = WindowCompat.GetInsetsController(window, window.DecorView);
                if (controller is not null)
                {
                    controller.AppearanceLightStatusBars = false;
                    controller.AppearanceLightNavigationBars = false;
                }

                // Pad the root content container for Android system bars (status bar + bottom nav buttons),
                // display cutouts, and soft keyboard so full-screen WebView controls are never covered.
                if (window.DecorView.FindViewById(Android.Resource.Id.Content) is { } content)
                {
                    content.SetBackgroundColor(Android.Graphics.Color.Rgb(0x1b, 0x43, 0x32));
                    ViewCompat.SetOnApplyWindowInsetsListener(content, new SystemBarsInsetsListener());
                    ViewCompat.RequestApplyInsets(content);
                }
            }
        }

        private sealed class SystemBarsInsetsListener : Java.Lang.Object, IOnApplyWindowInsetsListener
        {
            public WindowInsetsCompat? OnApplyWindowInsets(Android.Views.View? v, WindowInsetsCompat? insets)
            {
                if (v is not null && insets is not null)
                {
                    var bars = insets.GetInsets(
                        WindowInsetsCompat.Type.SystemBars()
                        | WindowInsetsCompat.Type.DisplayCutout()
                        | WindowInsetsCompat.Type.Ime());
                    if (bars is not null)
                    {
                        v.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
                    }
                }
                return WindowInsetsCompat.Consumed ?? insets;
            }
        }
    }
}
