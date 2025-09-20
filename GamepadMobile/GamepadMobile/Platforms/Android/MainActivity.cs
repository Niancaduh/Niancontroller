using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace GamepadMobile
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
              LaunchMode = LaunchMode.SingleTop,
              ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
                                     ConfigChanges.UiMode | ConfigChanges.ScreenLayout |
                                     ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            Platform.Init(this, savedInstanceState);

            // Pantalla completa
            Window.SetFlags(WindowManagerFlags.Fullscreen,
                            WindowManagerFlags.Fullscreen);

            // Forzar horizontal
            RequestedOrientation = ScreenOrientation.Landscape;

            // Ocultar barra de navegación inferior (modo inmersivo)
            HideSystemUI();
        }

        private void HideSystemUI()
        {
            var uiOptions = (int)Window.DecorView.SystemUiVisibility;

            uiOptions |= (int)SystemUiFlags.HideNavigation;   // Oculta barra inferior
            uiOptions |= (int)SystemUiFlags.ImmersiveSticky; // Mantiene oculto aunque el usuario toque la pantalla
            uiOptions |= (int)SystemUiFlags.Fullscreen;      // Oculta status bar

            Window.DecorView.SystemUiVisibility = (StatusBarVisibility)uiOptions;
        }

        public override void OnWindowFocusChanged(bool hasFocus)
        {
            base.OnWindowFocusChanged(hasFocus);
            if (hasFocus)
                HideSystemUI();
        }

    }
}
