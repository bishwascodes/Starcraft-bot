using CommunityToolkit.Mvvm.Messaging.Messages;

namespace MauiApp.Messages;

public class StrategyChangedMessage : ValueChangedMessage<string>
{
    public StrategyChangedMessage(string value) : base(value) { }
}
