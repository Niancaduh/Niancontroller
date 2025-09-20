using Microsoft.Maui.Storage;
using System.Net.NetworkInformation;

namespace GamepadMobile;

public partial class DevicesPage : ContentPage
{
    public DevicesPage()
    {
        InitializeComponent();
    }

    // 🔹 Escaneo en la subred local
    private async void OnScanClicked(object sender, EventArgs e)
    {
        DevicesList.ItemsSource = null;
        var devices = new List<string>();

        string baseIp = "192.168.0."; // 👈 cámbialo según tu red (ej: 192.168.1.)
        for (int i = 1; i < 255; i++)
        {
            string ip = baseIp + i;
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ip, 200);
                if (reply.Status == IPStatus.Success)
                {
                    devices.Add(ip);
                }
            }
            catch { }
        }

        if (devices.Count == 0)
            await DisplayAlert("Aviso", "No se encontraron dispositivos en la red.", "OK");

        DevicesList.ItemsSource = devices;
    }

    // 🔹 Seleccionar desde lista
    private async void OnDeviceSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is string ip)
        {
            Preferences.Set("SelectedServer", ip);
            await DisplayAlert("Servidor seleccionado", $"Se usará {ip}", "OK");

            // Ir automáticamente a MainPage
            await Navigation.PushAsync(new MainPage());

        }
    }

    // 🔹 Introducir IP manualmente
    private async void OnManualConnectClicked(object sender, EventArgs e)
    {
        var ip = ManualIpEntry.Text?.Trim();
        if (string.IsNullOrEmpty(ip))
        {
            await DisplayAlert("Error", "Por favor introduce una IP válida", "OK");
            return;
        }

        Preferences.Set("SelectedServer", ip);
        await DisplayAlert("Servidor guardado", $"Se usará {ip}", "OK");

        // Ir automáticamente a MainPage
        await Navigation.PushAsync(new MainPage());

    }

    private async void OnOpenControlClicked(object sender, EventArgs e)
    {
        // Navegar a MainPage
        await Navigation.PushAsync(new MainPage());
    }

}