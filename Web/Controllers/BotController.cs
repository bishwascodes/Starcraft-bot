using Microsoft.AspNetCore.Mvc;
using Shared;

namespace Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Bot Control")]
public class BotController : ControllerBase
{
    private static readonly string[] ValidCommands =
    [
        // Combat Commands
        "attack",
        "defend",
        "retreat",
        "emergency_defense",

        // Economy Commands
        "build_workers",
        "build_military",
        "build_supply",
        "build_production",
        "build_defense",
        "build_air",

        // Strategy Commands
        "expand",
        "all_in",
        "air_bomb",
        "scout",

        // Game Speed Commands
        "speed_fast",
        "speed_normal"
    ];

    private readonly MyStarcraftBot _bot;
    private readonly ILogger<BotController> _logger;

    public BotController(MyStarcraftBot bot, ILogger<BotController> logger)
    {
        _bot = bot;
        _logger = logger;
    }

    /// <summary>
    /// Get current bot state including unit counts, resources, and mode
    /// </summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(BotState), StatusCodes.Status200OK)]
    public ActionResult<BotState> GetStatus()
    {
        var state = new BotState
        {
            IsRunning = _bot.IsRunning,
            InGame = _bot.InGame,
            WorkerCount = _bot.WorkerCount,
            MilitaryCount = _bot.MilitaryCount,
            Minerals = _bot.Minerals,
            Gas = _bot.Gas,
            SupplyUsed = _bot.SupplyUsed,
            SupplyTotal = _bot.SupplyTotal,
            BotMode = _bot.BotMode,

            // Scouting System
            ScoutSent = _bot.ScoutSent,
            EnemyLocationDiscovered = _bot.EnemyLocationDiscovered,
            EnemyBaseLocation = _bot.EnemyLocationDiscovered && _bot.EnemyBaseLocation != null 
                ? $"({_bot.EnemyBaseLocation.Value.X}, {_bot.EnemyBaseLocation.Value.Y})" 
                : null,

            // Supply Management
            IsSupplyBlocked = _bot.SupplyUsed >= _bot.SupplyTotal && _bot.SupplyTotal < 200,
            SupplyBlockedFrames = _bot.SupplyBlockedFrames,
            SupplyBlockedSeconds = _bot.SupplyBlockedFrames / 24, // 24 frames per second

            // Strategic Mode
            CurrentStrategy = _bot.CurrentStrategy.ToString(),

            // Live Game Status
            CurrentFrame = _bot.CurrentFrame,
            GameTimeSeconds = _bot.CurrentFrame / 24,

            // Auto-play control
            AutoPlayEnabled = _bot.AutoPlayEnabled
        };

        return Ok(state);
    }

    /// <summary>
    /// Send a command to the bot
    /// </summary>
    [HttpPost("command")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult SendCommand([FromBody] BotCommand command)
    {
        _logger.LogInformation("API: Received command: '{Command}'", command.Command);

        if (string.IsNullOrWhiteSpace(command.Command))
        {
            _logger.LogWarning("API: Command validation failed - Command is empty");
            return BadRequest(new { error = "Command is required" });
        }

        if (!ValidCommands.Contains(command.Command.ToLower()))
        {
            _logger.LogWarning("API: Invalid command: '{Command}'", command.Command);
            return BadRequest(new 
            { 
                error = "Invalid command", 
                validCommands = ValidCommands,
                message = $"Valid commands are: {string.Join(", ", ValidCommands)}"
            });
        }

        if (!_bot.InGame)
        {
            _logger.LogWarning("API: Command rejected - Bot is not in game");
            return BadRequest(new { error = "Bot is not in game. Start a game first." });
        }

        _bot.CommandReceived = command.Command;
        _logger.LogInformation("API: Command '{Command}' sent to bot successfully", command.Command);

        return Ok(new 
        { 
            message = $"Command '{command.Command}' sent to bot", 
            status = "success",
            botMode = _bot.BotMode
        });
    }

    /// <summary>
    /// Get list of all available bot commands
    /// </summary>
    [HttpGet("commands")]
    [ProducesResponseType(typeof(CommandsResponse), StatusCodes.Status200OK)]
    public ActionResult<CommandsResponse> GetAvailableCommands()
    {
        var response = new CommandsResponse
        {
            Commands = new CommandCategory[]
            {
                new()
                {
                    Category = "Combat",
                    Description = "Commands for controlling military units",
                    Commands = new CommandInfo[]
                    {
                        new() { Name = "attack", Description = "Order all military units to attack the enemy" },
                        new() { Name = "defend", Description = "Pull all military units back to base to defend" },
                        new() { Name = "emergency_defense", Description = "Intelligent defense: defend + build military if minerals available" }
                    }
                },
                new()
                {
                    Category = "Economy",
                    Description = "Commands for managing economy and production",
                    Commands = new CommandInfo[]
                    {
                        new() { Name = "build_workers", Description = "Force train workers immediately" },
                        new() { Name = "build_military", Description = "Force train military units immediately" },
                        new() { Name = "build_supply", Description = "Build supply depots/pylons/overlords" },
                        new() { Name = "build_production", Description = "Build additional production buildings" }
                    }
                },
                new()
                {
                    Category = "Strategy",
                    Description = "Strategic commands and special actions",
                    Commands = new CommandInfo[]
                    {
                        new() { Name = "expand", Description = "Prepare to expand to a new base (sets mode)" },
                        new() { Name = "all_in", Description = "Send ALL units (workers + military) to attack" },
                        new() { Name = "scout", Description = "Send a worker to scout enemy base" }
                    }
                },
                new()
                {
                    Category = "Game Control",
                    Description = "Control game speed",
                    Commands = new CommandInfo[]
                    {
                        new() { Name = "speed_fast", Description = "Set game speed to fastest (0)" },
                        new() { Name = "speed_normal", Description = "Set game speed to normal (24)" }
                    }
                }
            }
        };

        return Ok(response);
    }

    /// <summary>
    /// Set game speed to fastest (0)
    /// </summary>
    [HttpPost("speed/fastest")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult SetSpeedFastest()
    {
        if (!_bot.InGame)
        {
            return BadRequest(new { error = "Bot is not in game" });
        }

        _bot.GameSpeedToSet = 0;
        _logger.LogInformation("API: Game speed set to FASTEST (0)");
        return Ok(new { message = "Game speed set to fastest", speed = 0 });
    }

    /// <summary>
    /// Set game speed to fast (12)
    /// </summary>
    [HttpPost("speed/fast")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult SetSpeedFast()
    {
        if (!_bot.InGame)
        {
            return BadRequest(new { error = "Bot is not in game" });
        }

        _bot.GameSpeedToSet = 12;
        _logger.LogInformation("API: Game speed set to FAST (12)");
        return Ok(new { message = "Game speed set to fast", speed = 12 });
    }

    /// <summary>
    /// Set game speed to normal (24)
    /// </summary>
    [HttpPost("speed/normal")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult SetSpeedNormal()
    {
        if (!_bot.InGame)
        {
            return BadRequest(new { error = "Bot is not in game" });
        }

        _bot.GameSpeedToSet = 24;
        _logger.LogInformation("API: Game speed set to NORMAL (24)");
        return Ok(new { message = "Game speed set to normal", speed = 24 });
    }

    /// <summary>
    /// Set bot strategic mode (Aggressive, Economic, Defensive, Balanced)
    /// </summary>
    [HttpPost("strategy")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult SetStrategy([FromBody] StrategyRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Strategy))
        {
            return BadRequest(new { error = "Strategy is required" });
        }

        if (!Enum.TryParse<BotStrategy>(request.Strategy, true, out var strategy))
        {
            return BadRequest(new 
            { 
                error = "Invalid strategy", 
                validStrategies = new[] { "Aggressive", "Economic", "Defensive", "Balanced" },
                message = "Valid strategies are: Aggressive, Economic, Defensive, Balanced"
            });
        }

        var oldStrategy = _bot.CurrentStrategy;
        _bot.CurrentStrategy = strategy;

        _logger.LogInformation("API: Strategy changed from {OldStrategy} to {NewStrategy}", oldStrategy, strategy);

        return Ok(new 
        { 
            message = $"Strategy changed to {strategy}",
            previousStrategy = oldStrategy.ToString(),
            newStrategy = strategy.ToString(),
            targets = GetStrategyTargets(strategy)
        });
    }

    /// <summary>
    /// Get current bot strategy
    /// </summary>
    [HttpGet("strategy")]
    [ProducesResponseType(typeof(StrategyResponse), StatusCodes.Status200OK)]
    public ActionResult<StrategyResponse> GetStrategy()
    {
        var response = new StrategyResponse
        {
            CurrentStrategy = _bot.CurrentStrategy.ToString(),
            Targets = GetStrategyTargets(_bot.CurrentStrategy),
            Description = GetStrategyDescription(_bot.CurrentStrategy)
        };

        return Ok(response);
    }

    /// <summary>
    /// Get detailed scouting information
    /// </summary>
    [HttpGet("scouting")]
    [ProducesResponseType(typeof(ScoutingStatus), StatusCodes.Status200OK)]
    public ActionResult<ScoutingStatus> GetScoutingStatus()
    {
        var status = new ScoutingStatus
        {
            ScoutSent = _bot.ScoutSent,
            EnemyLocationDiscovered = _bot.EnemyLocationDiscovered,
            EnemyBaseLocation = _bot.EnemyLocationDiscovered && _bot.EnemyBaseLocation != null
                ? $"({_bot.EnemyBaseLocation.Value.X}, {_bot.EnemyBaseLocation.Value.Y})"
                : null
        };

        return Ok(status);
    }

    /// <summary>
    /// Enable or disable auto-play. When disabled, the bot stops all AI and only
    /// executes manual commands sent via the /command endpoint.
    /// </summary>
    [HttpPost("autoplay")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult SetAutoPlay([FromBody] AutoPlayRequest request)
    {
        _bot.AutoPlayEnabled = request.Enabled;
        _logger.LogInformation("API: Auto-play set to {Enabled}", request.Enabled);
        return Ok(new
        {
            message = request.Enabled ? "Auto-play enabled — bot AI resumed" : "Auto-play disabled — manual control active",
            autoPlayEnabled = request.Enabled
        });
    }

    private object GetStrategyTargets(BotStrategy strategy)
    {
        return strategy switch
        {
            BotStrategy.Aggressive => new { workers = 20, military = 25, defenses = 1 },
            BotStrategy.Economic => new { workers = 40, military = 15, defenses = 2 },
            BotStrategy.Defensive => new { workers = 30, military = 20, defenses = 5 },
            _ => new { workers = 24, military = 30, defenses = 3 }
        };
    }

    private string GetStrategyDescription(BotStrategy strategy)
    {
        return strategy switch
        {
            BotStrategy.Aggressive => "Rush with early military - prioritizes combat units and early attacks",
            BotStrategy.Economic => "Focus on economy and expansion - maximizes worker count and expansions",
            BotStrategy.Defensive => "Build defenses and tech up - emphasizes defensive structures and upgrades",
            _ => "Balanced approach - standard gameplay with mixed priorities"
        };
    }
}

public record StrategyRequest
{
    public string Strategy { get; init; } = string.Empty;
}

public record AutoPlayRequest
{
    public bool Enabled { get; init; }
}

public record StrategyResponse
{
    public string CurrentStrategy { get; init; } = string.Empty;
    public object Targets { get; init; } = new { };
    public string Description { get; init; } = string.Empty;
}

public record ScoutingStatus
{
    public bool ScoutSent { get; init; }
    public bool EnemyLocationDiscovered { get; init; }
    public string? EnemyBaseLocation { get; init; }
}

public record CommandsResponse
{
    public CommandCategory[] Commands { get; init; } = [];
}

public record CommandCategory
{
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public CommandInfo[] Commands { get; init; } = [];
}

public record CommandInfo
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
