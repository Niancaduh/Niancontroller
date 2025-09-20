using Microsoft.Maui.Storage;

namespace GamepadMobile;

public partial class EditPage : ContentPage
{
    public EditPage()
    {
        InitializeComponent();

        // Asignamos drag a los Frames (no a los Buttons)
        AddDragGesture(LeftStickFrame, "LeftStick");
        AddDragGesture(RightStickFrame, "RightStick");
        AddDragGesture(ButtonAFrame, "ButtonA");
        AddDragGesture(ButtonBFrame, "ButtonB");
        AddDragGesture(ButtonXFrame, "ButtonX");
        AddDragGesture(ButtonYFrame, "ButtonY");
        AddDragGesture(ButtonUpFrame, "ButtonUp");
        AddDragGesture(ButtonDownFrame, "ButtonDown");
        AddDragGesture(ButtonLeftFrame, "ButtonLeft");
        AddDragGesture(ButtonRightFrame, "ButtonRight");

    }

    private void AddDragGesture(View view, string key)
    {
        var drag = new PanGestureRecognizer();
        double startX = 0, startY = 0;

        drag.PanUpdated += (s, e) =>
        {
            if (e.StatusType == GestureStatus.Started)
            {
                var bounds = AbsoluteLayout.GetLayoutBounds(view);
                startX = bounds.X;
                startY = bounds.Y;
            }
            else if (e.StatusType == GestureStatus.Running)
            {
                var bounds = AbsoluteLayout.GetLayoutBounds(view);
                bounds.X = startX + e.TotalX;
                bounds.Y = startY + e.TotalY;
                AbsoluteLayout.SetLayoutBounds(view, bounds);
            }
        };

        view.GestureRecognizers.Add(drag);

        // También permitir redimensionar con pinch
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += (s, e) =>
        {
            if (e.Status == GestureStatus.Running)
            {
                view.WidthRequest = Math.Max(40, view.WidthRequest * e.Scale);
                view.HeightRequest = Math.Max(40, view.HeightRequest * e.Scale);
            }
        };
        view.GestureRecognizers.Add(pinch);
    }

    private void OnSaveClicked(object sender, EventArgs e)
    {
        SaveBounds("LeftStickBounds", LeftStickFrame);
        SaveBounds("RightStickBounds", RightStickFrame);
        SaveBounds("ButtonABounds", ButtonAFrame);
        SaveBounds("ButtonBBounds", ButtonBFrame);
        SaveBounds("ButtonXBounds", ButtonXFrame);
        SaveBounds("ButtonYBounds", ButtonYFrame);
        SaveBounds("ButtonUpBounds", ButtonUpFrame);
        SaveBounds("ButtonDownBounds", ButtonDownFrame);
        SaveBounds("ButtonLeftBounds", ButtonLeftFrame);
        SaveBounds("ButtonRightBounds", ButtonRightFrame);


        DisplayAlert("Guardado", "Los cambios se aplicarán en la pantalla de control.", "OK");
    }

    private void SaveBounds(string key, View view)
    {
        var bounds = AbsoluteLayout.GetLayoutBounds(view);
        Preferences.Set(key, $"{bounds.X},{bounds.Y},{bounds.Width},{bounds.Height}");
    }
}
