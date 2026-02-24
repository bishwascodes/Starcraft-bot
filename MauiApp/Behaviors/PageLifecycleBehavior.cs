using System;

namespace MauiApp.Behaviors;

/// <summary>
/// Behavior that handles page lifecycle events and ensures proper cleanup
/// of disposable ViewModels when the page disappears.
/// Follows strict MVVM pattern by keeping logic out of code-behind.
/// </summary>
public class PageLifecycleBehavior : Behavior<Page>
{
    protected override void OnAttachedTo(Page bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.Disappearing += OnPageDisappearing;
    }

    protected override void OnDetachingFrom(Page bindable)
    {
        base.OnDetachingFrom(bindable);
        bindable.Disappearing -= OnPageDisappearing;
    }

    private void OnPageDisappearing(object? sender, EventArgs e)
    {
        if (sender is Page page && page.BindingContext is IDisposable disposable)
        {
            // Dispose the ViewModel to ensure proper cleanup of resources
            // (SignalR connections, timers, event subscriptions, etc.)
            disposable.Dispose();
        }
    }
}
