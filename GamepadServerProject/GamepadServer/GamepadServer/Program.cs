using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;


var builder = WebApplication.CreateBuilder(args);

// Escucha en todas las interfaces (LAN)
builder.WebHost.UseUrls("http://0.0.0.0:5005");

var app = builder.Build();
app.UseWebSockets();

ViGEmClient? vigemClient = null;
try
{
    vigemClient = new ViGEmClient();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("[ViGEm] No se pudo inicializar. ¿Instalaste el driver ViGEmBus?\n" + ex);
    Console.ResetColor();
}

var controllers = new ConcurrentDictionary<string, IXbox360Controller>();

app.Map("/ws", async ctx =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
    {
        ctx.Response.StatusCode = 400;
        return;
    }

    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();

    var clientId = ctx.Request.Query["id"].ToString();
    if (string.IsNullOrWhiteSpace(clientId)) clientId = Guid.NewGuid().ToString();

    Console.WriteLine($"[WS] Conectado: {clientId}");

    IXbox360Controller? pad = null;
    if (vigemClient != null)
    {
        pad = controllers.GetOrAdd(clientId, id =>
        {
            var c = vigemClient.CreateXbox360Controller();
            c.Connect();
            Console.WriteLine($"[ViGEm] Mando virtual asignado a {id}");
            return c;
        });
    }


    var buffer = new byte[4096];
    var ct = CancellationToken.None;

    while (ws.State == WebSocketState.Open)
    {
        var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
        if (result.MessageType == WebSocketMessageType.Close)
            break;

        var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var type = root.GetProperty("type").GetString();

            if (pad == null)
            {
                Console.WriteLine($"[IN] {clientId}: {json}");
                continue;
            }

            switch (type)
            {
                case "button":
                    var button = root.GetProperty("button").GetString() ?? "";
                    var stateStr = root.GetProperty("state").GetString() ?? "";
                    var pressed = stateStr.Equals("pressed", StringComparison.OrdinalIgnoreCase)
                                  || stateStr.Equals("down", StringComparison.OrdinalIgnoreCase)
                                  || stateStr.Equals("1") || stateStr.Equals("true", StringComparison.OrdinalIgnoreCase);
                    SetButton(pad, button, pressed);
                    break;

                case "joystick":
                    var stick = root.GetProperty("stick").GetString() ?? "left";
                    var x = (float)root.GetProperty("x").GetDouble();
                    var y = (float)root.GetProperty("y").GetDouble();
                    SetStick(pad, stick, x, y);
                    break;

                case "trigger":
                    if (root.TryGetProperty("which", out var whichProp))
                    {
                        var which = whichProp.GetString() ?? "left";
                        var val = (float)root.GetProperty("value").GetDouble();
                        SetTrigger(pad, which, val);
                    }
                    else
                    {
                        if (root.TryGetProperty("left", out var lp)) SetTrigger(pad, "left", (float)lp.GetDouble());
                        if (root.TryGetProperty("right", out var rp)) SetTrigger(pad, "right", (float)rp.GetDouble());
                    }
                    break;

                case "dpad":
                    var direction = root.GetProperty("direction").GetString() ?? "none";
                    SetDpad(pad, direction);
                    break;

                default:
                    Console.WriteLine($"[WS] Tipo desconocido: {type}");
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[ERR] " + ex.Message + " | Payload: " + json);
        }
    }

    Console.WriteLine($"[WS] Desconectado: {clientId}");
    // Si quieres liberar el mando al desconectar:
    // if (controllers.TryRemove(clientId, out var toRemove)) toRemove.Disconnect();
});

app.Run();

static short ToShort(float v) => (short)Math.Clamp(v * 32767f, -32768, 32767);
static byte ToByte(float v) => (byte)Math.Clamp((int)(v * 255f), 0, 255);

static void SetStick(IXbox360Controller pad, string stick, float x, float y)
{
    if (stick.Equals("left", StringComparison.OrdinalIgnoreCase))
    {
        pad.SetAxisValue(Xbox360Axis.LeftThumbX, ToShort(x));
        pad.SetAxisValue(Xbox360Axis.LeftThumbY, ToShort(-y));
    }
    else
    {
        pad.SetAxisValue(Xbox360Axis.RightThumbX, ToShort(x));
        pad.SetAxisValue(Xbox360Axis.RightThumbY, ToShort(-y));
    }
}

static void SetTrigger(IXbox360Controller pad, string which, float value)
{
    var v = ToByte(value);
    if (which.Equals("left", StringComparison.OrdinalIgnoreCase)) pad.SetSliderValue(Xbox360Slider.LeftTrigger, v);
    else pad.SetSliderValue(Xbox360Slider.RightTrigger, v);
}

static void SetButton(IXbox360Controller pad, string button, bool pressed)
{
    var b = button.ToUpperInvariant();
    var state = pressed;
    switch (b)
    {
        case "A": pad.SetButtonState(Xbox360Button.A, state); break;
        case "B": pad.SetButtonState(Xbox360Button.B, state); break;
        case "X": pad.SetButtonState(Xbox360Button.X, state); break;
        case "Y": pad.SetButtonState(Xbox360Button.Y, state); break;
        case "LB": case "L1": pad.SetButtonState(Xbox360Button.LeftShoulder, state); break;
        case "RB": case "R1": pad.SetButtonState(Xbox360Button.RightShoulder, state); break;
        case "BACK": case "SELECT": pad.SetButtonState(Xbox360Button.Back, state); break;
        case "START": pad.SetButtonState(Xbox360Button.Start, state); break;
        case "LS": case "L3": pad.SetButtonState(Xbox360Button.LeftThumb, state); break;
        case "RS": case "R3": pad.SetButtonState(Xbox360Button.RightThumb, state); break;
        case "LT":
            pad.SetSliderValue(Xbox360Slider.LeftTrigger, state ? (byte)255 : (byte)0);
            break;
        case "RT":
            pad.SetSliderValue(Xbox360Slider.RightTrigger, state ? (byte)255 : (byte)0);
            break;
        default:
            Console.WriteLine($"[BTN] Sin mapeo: {button}");
            break;
    }
}

static void SetDpad(IXbox360Controller pad, string dir)
{
    // Primero "limpiamos" el DPad (soltamos las direcciones)
    pad.SetButtonState(Xbox360Button.Up, false);
    pad.SetButtonState(Xbox360Button.Down, false);
    pad.SetButtonState(Xbox360Button.Left, false);
    pad.SetButtonState(Xbox360Button.Right, false);

    // Activamos según lo que llegue
    dir = dir.ToLowerInvariant();
    switch (dir)
    {
        case "up":
            pad.SetButtonState(Xbox360Button.Up, true);
            break;
        case "down":
            pad.SetButtonState(Xbox360Button.Down, true);
            break;
        case "left":
            pad.SetButtonState(Xbox360Button.Left, true);
            break;
        case "right":
            pad.SetButtonState(Xbox360Button.Right, true);
            break;
        case "up-left":
        case "upleft":
            pad.SetButtonState(Xbox360Button.Up, true);
            pad.SetButtonState(Xbox360Button.Left, true);
            break;
        case "up-right":
        case "upright":
            pad.SetButtonState(Xbox360Button.Up, true);
            pad.SetButtonState(Xbox360Button.Right, true);
            break;
        case "down-left":
        case "downleft":
            pad.SetButtonState(Xbox360Button.Down, true);
            pad.SetButtonState(Xbox360Button.Left, true);
            break;
        case "down-right":
        case "downright":
            pad.SetButtonState(Xbox360Button.Down, true);
            pad.SetButtonState(Xbox360Button.Right, true);
            break;
        default:
            break;
    }
}



