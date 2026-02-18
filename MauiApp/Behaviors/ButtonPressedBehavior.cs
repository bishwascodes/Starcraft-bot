namespace MauiApp.Behaviors;

public class ButtonPressedBehavior : Behavior<Button>
{
    private Button? _button;

    protected override void OnAttachedTo(Button button)
    {
        base.OnAttachedTo(button);
        _button = button;
        button.Pressed += OnButtonPressed;
        button.Released += OnButtonReleased;
    }

    protected override void OnDetachingFrom(Button button)
    {
        base.OnDetachingFrom(button);
        button.Pressed -= OnButtonPressed;
        button.Released -= OnButtonReleased;
        _button = null;
    }

    private async void OnButtonPressed(object? sender, EventArgs e)
    {
        if (_button == null) return;

        // Scale down and reduce opacity for pressed effect
        await Task.WhenAll(
            _button.ScaleTo(0.92, 100, Easing.CubicOut),
            _button.FadeTo(0.7, 100, Easing.CubicOut)
        );
    }

    private async void OnButtonReleased(object? sender, EventArgs e)
    {
        if (_button == null) return;

        // Scale back up and restore opacity with a slight bounce
        await Task.WhenAll(
            _button.ScaleTo(1.05, 100, Easing.CubicOut),
            _button.FadeTo(1.0, 100, Easing.CubicOut)
        );

        // Settle back to normal
        await _button.ScaleTo(1.0, 100, Easing.CubicIn);
    }
}
