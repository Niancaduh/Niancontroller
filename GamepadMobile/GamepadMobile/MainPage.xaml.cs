using System.Net.WebSockets;
using System.Text;
using System.Globalization;

namespace GamepadMobile;

public partial class MainPage : ContentPage
{
    private ClientWebSocket? _ws;
    private readonly JoystickDrawable _leftStickDrawable = new();
    private readonly JoystickDrawable _rightStickDrawable = new();

    public MainPage()
    {
        InitializeComponent();
        LeftStick.Drawable = _leftStickDrawable;
        RightStick.Drawable = _rightStickDrawable;

        // Habilitar eventos táctiles
        LeftStick.StartInteraction += (s, e) => OnLeftStickStart(s, e);
        LeftStick.DragInteraction += (s, e) => OnLeftStickDrag(s, e);
        LeftStick.EndInteraction += (s, e) => OnLeftStickEnd(s, e);

        RightStick.StartInteraction += (s, e) => OnRightStickStart(s, e);
        RightStick.DragInteraction += (s, e) => OnRightStickDrag(s, e);
        RightStick.EndInteraction += (s, e) => OnRightStickEnd(s, e);
    }

    private async void OnButtonPressed(object sender, EventArgs e)
    {
        if (sender is Button btn)
        {
            btn.BackgroundColor = Color.FromArgb("#b6caff");
            btn.TextColor = Color.FromArgb("#121318");

            string button = btn.Text.ToUpper();
            switch (button)
            {
                case "▲":
                    await SendAsync("{\"type\":\"dpad\",\"direction\":\"up\"}");
                    return;
                case "▼":
                    await SendAsync("{\"type\":\"dpad\",\"direction\":\"down\"}");
                    return;
                case "◀":
                    await SendAsync("{\"type\":\"dpad\",\"direction\":\"left\"}");
                    return;
                case "▶":
                    await SendAsync("{\"type\":\"dpad\",\"direction\":\"right\"}");
                    return;
            }

            await SendAsync($"{{\"type\":\"button\",\"button\":\"{button}\",\"state\":\"pressed\"}}");
        }
    }

    private async void OnButtonReleased(object sender, EventArgs e)
    {
        if (sender is Button btn)
        {
            btn.BackgroundColor = Color.FromArgb("#121318");
            btn.TextColor = Color.FromArgb("#b6caff");

            string button = btn.Text.ToUpper();
            switch (button)
            {
                case "▲":
                case "▼":
                case "◀":
                case "▶":
                    await SendAsync("{\"type\":\"dpad\",\"direction\":\"none\"}");
                    return;
            }
            await SendAsync($"{{\"type\":\"button\",\"button\":\"{button}\",\"state\":\"released\"}}");
        }
    }


    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Oculta la barra de navegación
        NavigationPage.SetHasNavigationBar(this, false);

        // Oculta el título (si usas Shell)
        Shell.SetNavBarIsVisible(this, false);

        // Oculta la pestaña inferior (tab bar) solo en esta página
        Shell.SetTabBarIsVisible(this, false);
        try
        {

            string ip = Preferences.Get("SelectedServer", "");
            if (string.IsNullOrEmpty(ip))
            {
                Console.WriteLine("[WS] No hay servidor guardado en Preferences.");
                return;
            }

            _ws = new ClientWebSocket();
            var guid = Preferences.Get("DeviceGuid", "");
            if (string.IsNullOrEmpty(guid))
            {
                guid = Guid.NewGuid().ToString();
                Preferences.Set("DeviceGuid", guid);
            }

            // Conectarse usando el GUID
            var uri = new Uri($"ws://{ip}:5005/ws?id={guid}");
            await _ws.ConnectAsync(uri, CancellationToken.None);


            if (_ws.State == WebSocketState.Open)
                Console.WriteLine($"[WS] Conectado automáticamente a {ip}");
        }
        catch (Exception ex)
        {
            Console.WriteLine("[WS] Error al conectar automáticamente: " + ex.Message);
        }
    }

    private async Task SendAsync(string json)
    {
        if (_ws == null)
        {
            Console.WriteLine("[WS] No inicializado");
            return;
        }
        if (_ws.State != WebSocketState.Open)
        {
            Console.WriteLine($"[WS] Estado no válido: {_ws.State}");
            return;
        }
        try
        {
            var buffer = Encoding.UTF8.GetBytes(json);
            await _ws.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, CancellationToken.None);
            Console.WriteLine(">> " + json);
        }
        catch (Exception ex)
        {
            Console.WriteLine("[WS] Error enviando: " + ex.Message);
        }
    }



    // ---------------- JOYSTICKS ----------------
    private void OnLeftStickStart(object sender, TouchEventArgs e)
        => UpdateJoystick(e.Touches.FirstOrDefault(), "left");

    private void OnLeftStickDrag(object sender, TouchEventArgs e)
        => UpdateJoystick(e.Touches.FirstOrDefault(), "left");

    private async void OnLeftStickEnd(object sender, TouchEventArgs e)
    {
        _leftStickDrawable.X = 0;
        _leftStickDrawable.Y = 0;
        LeftStick.Invalidate();
        await SendAsync("{\"type\":\"joystick\",\"stick\":\"left\",\"x\":0,\"y\":0}");
    }

    private void OnRightStickStart(object sender, TouchEventArgs e)
        => UpdateJoystick(e.Touches.FirstOrDefault(), "right");

    private void OnRightStickDrag(object sender, TouchEventArgs e)
        => UpdateJoystick(e.Touches.FirstOrDefault(), "right");

    private async void OnRightStickEnd(object sender, TouchEventArgs e)
    {
        _rightStickDrawable.X = 0;
        _rightStickDrawable.Y = 0;
        RightStick.Invalidate();
        await SendAsync("{\"type\":\"joystick\",\"stick\":\"right\",\"x\":0,\"y\":0}");
    }

    private async void UpdateJoystick(PointF touch, string stick)
    {
        GraphicsView view = stick == "left" ? LeftStick : RightStick;
        var drawable = stick == "left" ? _leftStickDrawable : _rightStickDrawable;

        var center = new PointF((float)view.Width / 2, (float)view.Height / 2);

        float dx = (float)((touch.X - center.X) / (view.Width / 2.0));
        float dy = (float)((touch.Y - center.Y) / (view.Height / 2.0));

        dx = Math.Clamp(dx, -1f, 1f);
        dy = Math.Clamp(dy, -1f, 1f);

        drawable.X = dx;
        drawable.Y = dy;
        view.Invalidate();

        string json = string.Format(
        CultureInfo.InvariantCulture,"{{\"type\":\"joystick\",\"stick\":\"{0}\",\"x\":{1:F2},\"y\":{2:F2}}}",stick, dx, dy);
        await SendAsync(json);
    }
}
