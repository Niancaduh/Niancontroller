using Microsoft.Maui.Graphics;

namespace GamepadMobile;

public class JoystickDrawable : IDrawable
{
    // Instancia única para reutilizar en XAML
    public static JoystickDrawable Instance { get; } = new JoystickDrawable();

    // Valores de desplazamiento del stick (-1 a 1)
    public float X { get; set; }
    public float Y { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float radius = (float)Math.Min(dirtyRect.Width, dirtyRect.Height) / 2;

        // Fondo circular
        canvas.FillColor = Color.FromArgb("#2a2b2f");
        canvas.FillCircle(dirtyRect.Center.X, dirtyRect.Center.Y, radius);

        // Stick interno
        float stickRadius = radius / 3;
        float stickX = dirtyRect.Center.X + X * (radius - stickRadius);
        float stickY = dirtyRect.Center.Y + Y * (radius - stickRadius);

        canvas.FillColor = Color.FromArgb("#b6caff");
        canvas.FillCircle(stickX, stickY, stickRadius);
    }
}
