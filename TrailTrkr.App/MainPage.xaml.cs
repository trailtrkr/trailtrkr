namespace TrailTrkr.App
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
#if DEBUG
            blazorWebView.BlazorWebViewInitialized += (_, e) =>
            {
#if IOS || MACCATALYST
                if (OperatingSystem.IsIOSVersionAtLeast(16, 4) || OperatingSystem.IsMacCatalystVersionAtLeast(16, 4))
                {
                    e.WebView.Inspectable = true;
                }
#elif ANDROID
                Android.Webkit.WebView.SetWebContentsDebuggingEnabled(true);
#endif
            };
#endif
        }
    }
}
