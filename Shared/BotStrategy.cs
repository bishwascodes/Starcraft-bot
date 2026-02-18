namespace Shared;

/// <summary>
/// Bot strategic mode that affects decision-making and unit composition
/// </summary>
public enum BotStrategy
{
    /// <summary>
    /// Balanced approach - default behavior
    /// </summary>
    Balanced,

    /// <summary>
    /// Aggressive: Rush with early military
    /// Target: 20 workers, 25 military units
    /// </summary>
    Aggressive,

    /// <summary>
    /// Economic: Focus on economy and expansion
    /// Target: 40 workers, 15 military units
    /// </summary>
    Economic,

    /// <summary>
    /// Defensive: Build defenses and tech up
    /// Target: 30 workers, 20 military units, 5+ defensive structures
    /// </summary>
    Defensive
}
