using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MauiApp.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private int _count;
    private string _counterText = "Click me";

    public MainViewModel()
    {
        CounterCommand = new Command(OnCounterClicked);
    }

    public string CounterText
    {
        get => _counterText;
        set
        {
            if (_counterText != value)
            {
                _counterText = value;
                OnPropertyChanged();
            }
        }
    }

    public ICommand CounterCommand { get; }

    private void OnCounterClicked()
    {
        _count++;

        if (_count == 1)
            CounterText = $"Clicked {_count} time";
        else
            CounterText = $"Clicked {_count} times";

        SemanticScreenReader.Announce(CounterText);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
