using BWAPI.NET;

namespace Shared;

// library from https://www.nuget.org/packages/BWAPI.NET

public class MyStarcraftBot : DefaultBWListener
{
    private BWClient? _bwClient = null;
    public Game? Game => _bwClient?.Game;

    private readonly HttpClient _httpClient;
    private readonly string _apiBaseUrl;

    public bool IsRunning { get; private set; } = false;
    public bool InGame { get; private set; } = false;
    public int? GameSpeedToSet { get; set; } = null;

    public event Action? StatusChanged;
    public event Action<string>? LogMessage;

    // Bot State Tracking
    public int WorkerCount { get; private set; } = 0;
    public int MilitaryCount { get; private set; } = 0;
    public int Minerals { get; private set; } = 0;
    public int Gas { get; private set; } = 0;
    public int SupplyUsed { get; private set; } = 0;
    public int SupplyTotal { get; private set; } = 0;
    public string BotMode { get; private set; } = "Idle";
    public string? CommandReceived { get; set; } = null;

    // Scouting System (Feature 1)
    public bool ScoutSent { get; private set; } = false;
    public bool EnemyLocationDiscovered { get; private set; } = false;
    public TilePosition? EnemyBaseLocation { get; private set; } = null;
    private Unit? _scoutUnit = null;

    // Supply Management (Feature 3)
    public int SupplyBlockedFrames { get; private set; } = 0;
    private bool _wasSupplyBlocked = false;

    // Strategic Modes (Feature 2)
    public BotStrategy CurrentStrategy { get; set; } = BotStrategy.Balanced;

    // Track strategy usage during match
    private readonly Dictionary<BotStrategy, int> _strategyUsage = new();
    private BotStrategy _lastStrategy = BotStrategy.Balanced;

    private Player? _self;
    private Race _race = Race.Unknown;
    private int _frameCount = 0;
    private int _militaryUnitsCreated = 0;
    private bool _isUnderAttack = false;
    private int _productionBuildingsBuilt = 0;

    // Cumulative match totals (totals built/gathered, not end-of-game snapshot)
    private int _totalWorkersBuilt = 0;
    private int _totalMineralsGathered = 0;
    private int _totalGasGathered = 0;
    private int _prevMinerals = 0;
    private int _prevGas = 0;

    // Enhancement tracking
    private bool _hasExpanded = false;
    private int _upgradesResearched = 0;
    private int _defensiveBuildingsBuilt = 0;
    private bool _advancedProductionBuilt = false;
    private TilePosition? _expansionLocation = null;

    // Match tracking
    private int? _currentMatchId = null;

    // Event tracking for logging
    private DateTime _lastSupplyBlockedEvent = DateTime.MinValue;
    private bool _attackEventLogged = false;

    // Attack Wave System (Feature: Attack Wave System)
    private int _attackWaveNumber = 0;
    private int _currentWaveUnits = 0;
    private bool _waveInProgress = false;
    private DateTime _lastWaveTime = DateTime.MinValue;
    private bool _retreating = false;
    private DateTime _lastRetreatTime = DateTime.MinValue;

    // Tech Progression Tracking (Feature: Tech Progression)
    private readonly List<string> _completedUpgrades = new();

    // Escalating attack system
    private int _wavesFailed = 0;
    private int _nextWaveMinimum = 0;  // 1.5x of last defeated wave — next wave can never be smaller
    private bool _rallyingForSwarm = false;
    private DateTime _rallyStartTime = DateTime.MinValue;

    // Tech infrastructure
    private bool _gasRefineryBuilt = false;
    private bool _academyBuilt = false;

    // Auto-play control
    public bool AutoPlayEnabled { get; set; } = true;

    // Air force tracking
    private bool _airProductionBuilt = false;
    private int _airUnitsCreated = 0;
    private bool _airBombingActive = false;

    // Proximity threat (enemy approaching but not yet at base)
    private bool _proximityAlertActive = false;

    // Under-attack retreat phase (retreat first, then counter-attack all-in)
    private bool _underAttackRetreating = false;
    private DateTime _underAttackRetreatStart = DateTime.MinValue;

    // Elite tech buildings / abilities (pro strategy tier)
    private bool _templarArchivesBuilt = false;
    private bool _machineShopBuilt = false;
    private bool _lurkerAspectResearched = false;
    private bool _psiStormResearched = false;
    private bool _siegeModeResearched = false;

    // Public properties for real-time state
    public int CurrentFrame => _frameCount;
    public bool HasExpanded => _hasExpanded;
    public bool HasSentAttack { get; private set; } = false;

    public MyStarcraftBot(string apiBaseUrl = "http://localhost:5000")
    {
        _apiBaseUrl = apiBaseUrl;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_apiBaseUrl)
        };
        _httpClient.DefaultRequestHeaders.Accept.Clear();
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
    }

    private void Log(string message)
    {
        var timestamp = $"[Frame {_frameCount}]";
        var fullMessage = $"{timestamp} {message}";
        Console.WriteLine(fullMessage);
        LogMessage?.Invoke(fullMessage);
    }

    public void Connect()
    {
        _bwClient = new BWClient(this);
        var _ = Task.Run(() => _bwClient.StartGame());
        IsRunning = true;
        Log("Bot connecting to game...");
        StatusChanged?.Invoke();
    }

    public void Disconnect()
    {
        if (_bwClient != null)
        {
            (_bwClient as IDisposable)?.Dispose();
        }
        _bwClient = null;
        IsRunning = false;
        InGame = false;
        Log("Bot disconnected from game.");
        StatusChanged?.Invoke();
    }

    public override void OnStart()
    {
        InGame = true;
        StatusChanged?.Invoke();
        Game?.EnableFlag(Flag.UserInput);

        _self = Game?.Self();
        _race = _self?.GetRace() ?? Race.Unknown;
        BotMode = "Starting";
        _frameCount = 0;
        _militaryUnitsCreated = 0;
        _isUnderAttack = false;
        _productionBuildingsBuilt = 0;

        // Reset cumulative totals
        _totalWorkersBuilt = 0;
        _totalMineralsGathered = 0;
        _totalGasGathered = 0;
        _prevMinerals = 0;
        _prevGas = 0;

        // Reset enhancement tracking
        _hasExpanded = false;
        _upgradesResearched = 0;
        _defensiveBuildingsBuilt = 0;
        _advancedProductionBuilt = false;
        _expansionLocation = null;

        // Reset scouting tracking (Feature 1)
        ScoutSent = false;
        EnemyLocationDiscovered = false;
        EnemyBaseLocation = null;
        _scoutUnit = null;

        // Reset supply tracking (Feature 3)
        SupplyBlockedFrames = 0;
        _wasSupplyBlocked = false;

        // Reset event tracking
        _lastSupplyBlockedEvent = DateTime.MinValue;
        _attackEventLogged = false;
        HasSentAttack = false;

        // Reset attack wave tracking
        _attackWaveNumber = 0;
        _currentWaveUnits = 0;
        _waveInProgress = false;
        _lastWaveTime = DateTime.MinValue;

        // Reset tech tracking
        _completedUpgrades.Clear();
        _wavesFailed = 0;
        _nextWaveMinimum = 0;
        _rallyingForSwarm = false;
        _gasRefineryBuilt = false;
        _academyBuilt = false;

        // Reset air force tracking
        _airProductionBuilt = false;
        _airUnitsCreated = 0;
        _airBombingActive = false;
        _proximityAlertActive = false;
        _underAttackRetreating = false;
        _underAttackRetreatStart = DateTime.MinValue;

        // Reset elite tech tracking
        _templarArchivesBuilt = false;
        _machineShopBuilt = false;
        _lurkerAspectResearched = false;
        _psiStormResearched = false;
        _siegeModeResearched = false;

        // Preserve the strategy set via API
        _strategyUsage.Clear();
        _strategyUsage[CurrentStrategy] = 1;
        _lastStrategy = CurrentStrategy;

        Log($"Game started! Playing as {_race}");
        Log($"Starting location: {_self?.GetStartLocation()}");
        Log($"Strategy: {CurrentStrategy}");

        // Create match record via HTTP API
        _ = Task.Run(async () =>
        {
            try
            {
                _currentMatchId = await CreateMatchRecordAsync(_race.ToString());
                if (_currentMatchId.HasValue)
                {
                    Log($"Match record created via API (ID: {_currentMatchId})");
                }
            }
            catch (Exception ex)
            {
                Log($"Failed to create match record: {ex.Message}");
            }
        });
    }

    public override void OnEnd(bool isWinner)
    {
        InGame = false;
        BotMode = "Idle";

        var result = isWinner ? "Win" : "Loss";
        Log($"Game ended! Result: {(isWinner ? "VICTORY!" : "Defeat")}");
        Log($"Total Stats - Workers Built: {_totalWorkersBuilt}, Military Created: {_militaryUnitsCreated}, Minerals: {_totalMineralsGathered}, Gas: {_totalGasGathered}");
        Log($"Enhancements - Expanded: {_hasExpanded}, Upgrades: {_upgradesResearched}, Defenses: {_defensiveBuildingsBuilt}");

        // Capture cumulative totals BEFORE resetting (totals built/gathered, not snapshot)
        var finalWorkerCount = _totalWorkersBuilt;
        var finalMilitaryCount = _militaryUnitsCreated;
        var finalMinerals = _totalMineralsGathered;
        var finalGas = _totalGasGathered;
        var finalExpanded = _hasExpanded;
        var finalUpgrades = _upgradesResearched;
        var finalMilitaryCreated = _militaryUnitsCreated;
        var matchId = _currentMatchId;

        // Determine most used strategy
        BotStrategy mostUsedStrategy = BotStrategy.Balanced;
        if (_strategyUsage.Count > 0)
        {
            mostUsedStrategy = _strategyUsage.OrderByDescending(kv => kv.Value).First().Key;
        }

        // Update match record with final statistics via HTTP API
        _ = Task.Run(async () =>
        {
            try
            {
                if (matchId.HasValue)
                {
                    var matchEndData = new MatchEndData
                    {
                        FinalWorkerCount = finalWorkerCount,
                        FinalMilitaryCount = finalMilitaryCount,
                        FinalMinerals = finalMinerals,
                        FinalGas = finalGas,
                        DidExpand = finalExpanded,
                        UpgradesCompleted = finalUpgrades,
                        Result = result,
                        TotalMilitaryCreated = finalMilitaryCreated,
                        Strategy = mostUsedStrategy.ToString()
                    };

                    await UpdateMatchRecordAsync(matchId.Value, matchEndData);
                    Log($"Match record updated via API (ID: {matchId}) - Result: {result}");
                }
                else
                {
                    Log($"No match ID found - match was not recorded");
                }
            }
            catch (Exception ex)
            {
                Log($"Failed to update match record: {ex.Message}");
            }
        });

        // Log strategy usage
        foreach (var strategy in _strategyUsage)
        {
            Log($"Strategy {strategy.Key} used: {strategy.Value} times");
        }

        // Reset counters AFTER capturing values
        WorkerCount = 0;
        MilitaryCount = 0;
        Minerals = 0;
        Gas = 0;
        SupplyUsed = 0;
        SupplyTotal = 0;
        _currentMatchId = null;
        StatusChanged?.Invoke();
    }

    public override void OnFrame()
    {
        if (Game == null || _self == null)
            return;

        _frameCount++;

        if (GameSpeedToSet != null)
        {
            Game.SetLocalSpeed(GameSpeedToSet.Value);
            GameSpeedToSet = null;
        }

        // Update state
        UpdateBotState();

        // Check supply blocking (Feature 3)
        CheckSupplyBlocking();

        // Check scouting progress (Feature 1)
        CheckScoutingProgress();

        // Check for threats
        CheckForThreats();

        // Check for completed tech upgrades (Feature: Tech Progression)
        CheckTechUpgrades();

        // Execute AI logic with priority — only when auto-play is enabled
        if (AutoPlayEnabled)
        {
            ManageEconomy();
            ManageExpansion();
            ManageUpgrades();
            ManageDefensiveStructures();
            ManageArmy();
            ManageStrategicBuildings();
            ManageMilitary();
            ManageAirForce();
            ManageGasSpending(); // Spend accumulated gas on tech, upgrades, and cloaking
            ManageCombatMicro(); // Pro-level unit ability micro
        }

        // Manual commands always execute regardless of auto-play mode
        ExecuteCommand();

        // Display info on screen
        Game.DrawTextScreen(100, 100, $"Mode: {BotMode}");
        Game.DrawTextScreen(100, 120, $"Workers: {WorkerCount} | Military: {MilitaryCount}");
        Game.DrawTextScreen(100, 140, $"Minerals: {Minerals} | Supply: {SupplyUsed}/{SupplyTotal}");
        Game.DrawTextScreen(100, 160, $"Under Attack: {(_isUnderAttack ? "YES!" : "No")}");
        Game.DrawTextScreen(100, 180, $"Expansions: {(_hasExpanded ? "1" : "0")} | Upgrades: {_upgradesResearched} | Defense: {_defensiveBuildingsBuilt}");
        Game.DrawTextScreen(100, 200, $"Strategy: {CurrentStrategy} | Scout: {(ScoutSent ? "Sent" : "No")} | Enemy Found: {(EnemyLocationDiscovered ? "YES" : "No")}");
        Game.DrawTextScreen(100, 220, $"AutoPlay: {(AutoPlayEnabled ? "ON" : "OFF (Manual)")} | AttackAt: {GetAttackThreshold()} units | Waves: {_attackWaveNumber}");

        // Track strategy usage
        TrackStrategyChange(CurrentStrategy);

        if (_frameCount % 120 == 0)
        {
            Log($"Status - Mode: {BotMode}, Workers: {WorkerCount}, Military: {MilitaryCount}/{_militaryUnitsCreated}, Minerals: {Minerals}, Supply: {SupplyUsed}/{SupplyTotal}");
        }
    }

    private void UpdateBotState()
    {
        if (Game == null || _self == null) return;

        var myUnits = _self.GetUnits();
        var oldWorkerCount = WorkerCount;
        var oldMilitaryCount = MilitaryCount;
        
        WorkerCount = myUnits.Count(u => u.GetUnitType().IsWorker());
        MilitaryCount = myUnits.Count(u => 
            u.GetUnitType().CanAttack() && 
            !u.GetUnitType().IsWorker() && 
            !u.GetUnitType().IsBuilding());

        var newMinerals = _self.Minerals();
        var newGas = _self.Gas();

        // Accumulate gathered resources (positive delta = resources were gathered)
        if (newMinerals > _prevMinerals)
            _totalMineralsGathered += newMinerals - _prevMinerals;
        if (newGas > _prevGas)
            _totalGasGathered += newGas - _prevGas;

        Minerals = newMinerals;
        Gas = newGas;
        _prevMinerals = newMinerals;
        _prevGas = newGas;
        SupplyUsed = _self.SupplyUsed();
        SupplyTotal = _self.SupplyTotal();

        if (WorkerCount > oldWorkerCount)
        {
            Log($"Worker count increased: {oldWorkerCount} -> {WorkerCount}");
        }

        if (MilitaryCount > oldMilitaryCount)
        {
            Log($"Military count increased: {oldMilitaryCount} -> {MilitaryCount}");
        }
    }

    private void CheckForThreats()
    {
        if (Game == null || _self == null) return;

        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        // Check for enemy units at base (within 20 tiles)
        var nearbyEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       u.GetPosition().GetDistance(basePosition) < 20 * 32)
            .ToList();

        var wasUnderAttack = _isUnderAttack;
        _isUnderAttack = nearbyEnemies.Count > 0;

        if (_isUnderAttack && !wasUnderAttack)
        {
            Log($"UNDER ATTACK! {nearbyEnemies.Count} enemy units detected near base!");
            Log($"Phase 1: Retreating all forces to base before counter-attack...");
            _underAttackRetreating = true;
            _underAttackRetreatStart = DateTime.UtcNow;
            RetreatToBase();
        }
        else if (_isUnderAttack)
        {
            if (_underAttackRetreating && (DateTime.UtcNow - _underAttackRetreatStart).TotalSeconds >= 2)
            {
                _underAttackRetreating = false;
                Log($"Phase 2: Forces regrouped! Going ALL-IN counter-attack!");
                AggressiveDefense();
            }
            else if (!_underAttackRetreating)
            {
                AggressiveDefense();
            }
        }
        else if (!_isUnderAttack && wasUnderAttack)
        {
            _underAttackRetreating = false;
            Log($"Threat eliminated! Base secured. Resuming normal operations.");
        }

        // Check for proximity alert — enemy approaching (20-35 tiles away), not yet at base
        var proximityEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       !u.GetUnitType().IsBuilding() &&
                       u.GetPosition().GetDistance(basePosition) >= 20 * 32 &&
                       u.GetPosition().GetDistance(basePosition) < 35 * 32)
            .ToList();

        var wasProximityAlert = _proximityAlertActive;
        _proximityAlertActive = proximityEnemies.Count > 0 && !_isUnderAttack;

        if (_proximityAlertActive && !wasProximityAlert)
        {
            int tilesAway = (int)(proximityEnemies[0].GetPosition().GetDistance(basePosition) / 32);
            Log($"PROXIMITY ALERT! {proximityEnemies.Count} enemies {tilesAway} tiles away and approaching!");
            Log($"Counter-attacking with advanced weapons before they reach base!");
            ProximityCounterAttack();
        }
        else if (_proximityAlertActive)
        {
            ProximityCounterAttack();
        }
    }

    /// <summary>
    /// Counter-attack enemy units approaching the base using all available forces including air units
    /// </summary>
    private void ProximityCounterAttack()
    {
        if (Game == null || _self == null) return;

        BotMode = "Proximity Counter-Attack";

        var basePosition = new Position(_self.GetStartLocation().X * 32, _self.GetStartLocation().Y * 32);
        var approachingEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       !u.GetUnitType().IsBuilding() &&
                       u.GetPosition().GetDistance(basePosition) < 35 * 32)
            .OrderBy(e => e.GetPosition().GetDistance(basePosition))
            .ToList();

        if (approachingEnemies.Count == 0) return;

        var primaryTarget = approachingEnemies.First();

        var allMilitary = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        if (allMilitary.Count == 0) return;

        Log($"Proximity counter-attack: {allMilitary.Count} units engaging {approachingEnemies.Count} enemies (distributed)!");
        foreach (var unit in allMilitary)
        {
            var closest = approachingEnemies
                .OrderBy(e => unit.GetPosition().GetDistance(e.GetPosition()))
                .First();
            unit.Attack(closest);
        }

        // Activate Stim Packs for Terran marines during proximity defense
        if (_race == Race.Terran)
            ActivateStimPacks(allMilitary);
    }

    /// <summary>
    /// Activate Stim Packs on Terran Marines and Firebats when in combat
    /// </summary>
    private void ActivateStimPacks(List<Unit> units)
    {
        if (Game == null || _self == null) return;
        if (!_self.HasResearched(TechType.Stim_Packs)) return;

        foreach (var unit in units)
        {
            if ((unit.GetUnitType() == UnitType.Terran_Marine ||
                 unit.GetUnitType() == UnitType.Terran_Firebat) &&
                unit.GetHitPoints() > 30)
            {
                unit.UseTech(TechType.Stim_Packs);
            }
        }
    }

    private void ManageEconomy()
    {
        if (Game == null || _self == null) return;

        var workers = _self.GetUnits().Where(u => u.GetUnitType().IsWorker()).ToList();
        var bases = _self.GetUnits().Where(u => u.GetUnitType().IsResourceDepot()).ToList();

        // Assign idle workers to gather
        foreach (var worker in workers)
        {
            if (worker.IsIdle())
            {
                var minerals = Game.GetMinerals()
                    .Where(m => m.GetResources() > 0)
                    .OrderBy(m => worker.GetDistance(m))
                    .FirstOrDefault();

                if (minerals != null)
                {
                    worker.Gather(minerals);
                    if (_frameCount % 240 == 0) // Log less frequently
                    {
                        Log($"Worker #{worker.GetID()} assigned to mine");
                    }
                }
            }
        }

        // Strategy-based worker targets
        int workerTarget = CurrentStrategy switch
        {
            BotStrategy.Aggressive => 14, // Hard cap — troops matter more than miners
            BotStrategy.Economic => 45,   // Max out the economy
            BotStrategy.Defensive => 28,  // Enough to sustain tech and defenses
            _ => MilitaryCount >= 5 ? 24 : 16 // Balanced
        };

        if (WorkerCount < workerTarget)
        {
            foreach (var baseUnit in bases)
            {
                if (baseUnit.IsIdle() && !baseUnit.IsTraining())
                {
                    var workerType = GetWorkerType();
                    if (workerType != null && CanAfford(workerType.Value))
                    {
                        baseUnit.Train(workerType.Value);
                        BotMode = "Building Workers";
                        Log($"Training worker #{WorkerCount + 1} (Target: {workerTarget}, Strategy: {CurrentStrategy})");
                        break;
                    }
                }
            }
        }

        // Strategy-specific production timing:
        // Aggressive rushes a barracks after just 6 workers; everyone else waits for 8.
        int productionWorkerTrigger = CurrentStrategy == BotStrategy.Aggressive ? 6 : 8;
        if (_productionBuildingsBuilt == 0 && WorkerCount >= productionWorkerTrigger)
        {
            BuildProductionBuilding();
        }

        // Aggressive never wastes minerals on early defenses — pure rush.
        if (CurrentStrategy != BotStrategy.Aggressive)
        {
            if (_defensiveBuildingsBuilt == 0 && WorkerCount >= 12 && Minerals >= 150)
            {
                BuildDefensiveStructure();
            }
        }

        // Spend excess minerals/gas on production and expansion (mid/late game)
        if (Minerals > 400 && Gas > 100 && _productionBuildingsBuilt > 0)
        {
            BuildProductionBuilding();
        }
        // Delay expansion until at least 15 military units
        if (Minerals > 800 && WorkerCount >= 16 && !_hasExpanded && MilitaryCount >= 15)
        {
            BuildExpansion();
        }

        // Proactive supply management - build ahead to prevent blocks
        if (SupplyTotal < 200)
        {
            int supplyRemaining = SupplyTotal - SupplyUsed;
            bool needsSupply = supplyRemaining <= 8 || (SupplyUsed >= SupplyTotal * 0.70);
            bool urgentSupply = supplyRemaining <= 3;
            if (needsSupply)
            {
                BuildSupply();
                // Build a second supply depot simultaneously when urgent or rich
                if (urgentSupply || Minerals > 300)
                    BuildSupply(allowDuplicate: true);
            }
        }

        // Auto-scout when reaching 8-10 workers (Feature 1)
        if (!ScoutSent && WorkerCount >= 8 && WorkerCount <= 10)
        {
            SendScout();
        }
    }

    private void ManageArmy()
    {
        if (Game == null || _self == null) return;

        var productionBuildings = _self.GetUnits()
            .Where(u => u.GetUnitType().CanProduce() && 
                       !u.GetUnitType().IsResourceDepot() &&
                       u.IsCompleted())
            .ToList();

        // Build first production building after 8 workers (handled in ManageEconomy)
        // Aggressive builds its second barracks after just 4 military for constant wave pressure.
        // Everyone else waits until 12 military.
        int secondBuildingTrigger = CurrentStrategy == BotStrategy.Aggressive ? 4 : 12;
        if (productionBuildings.Count == 1 && MilitaryCount >= secondBuildingTrigger && Minerals >= 200)
        {
            Log($"Building second production building for faster army production!");
            BuildProductionBuilding();
        }

        // Defensive builds at most one extra production building — it relies on static defenses.
        bool canBuildMoreProduction = CurrentStrategy != BotStrategy.Defensive || productionBuildings.Count < 2;

        // Build advanced production building for diverse army composition
        if (!_advancedProductionBuilt && MilitaryCount >= 8 && Minerals >= 150 && canBuildMoreProduction)
        {
            BuildAdvancedProductionBuilding();
        }

        // Build additional production buildings aggressively to pump out army faster
        if (canBuildMoreProduction)
        {
            if (Minerals > 400 && _productionBuildingsBuilt < 4)
                BuildProductionBuilding();
            if (Minerals > 800 && _productionBuildingsBuilt < 6)
                BuildProductionBuilding();
        }

        // Elite tech: Templar Archives / Machine Shop / Lurker Aspect — unlocks game-changing abilities
        if (MilitaryCount >= 10)
            BuildEliteTechBuildings();

        // Strategy-based military targets (Feature 2)
        int militaryTarget = CurrentStrategy switch
        {
            BotStrategy.Aggressive => 25,
            BotStrategy.Economic => 15,
            BotStrategy.Defensive => 20,
            _ => 30 // Balanced
        };

        // Train military units continuously based on strategy
        foreach (var building in productionBuildings)
        {
            if (!building.IsTraining())
            {
                var militaryType = GetMilitaryUnitToBuild(building);
                if (militaryType != null && CanAfford(militaryType.Value))
                {
                    building.Train(militaryType.Value);
                    BotMode = "Building Army";
                    Log($"Training {militaryType.Value} - Military will be {MilitaryCount + 1} (Target: {militaryTarget}, Strategy: {CurrentStrategy})");
                }
            }
        }

        // Update bot mode based on military strength
        if (MilitaryCount >= 15)
        {
            BotMode = "Ready to Attack";
            if (MilitaryCount == 15)
            {
                Log($"MILESTONE: 15 military units! Total created: {_militaryUnitsCreated}");
            }
        }
    }

    private void ManageMilitary()
    {
        if (Game == null || _self == null) return;

        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        if (military.Count == 0) return;

        // Priority 1: Defense overrides everything
        if (_isUnderAttack)
            return; // AggressiveDefense / retreat logic handles everything

        // Priority 2: Proximity swarm — if ANY enemy is near ANY of our units, ALL units swarm together
        var allEnemyUnits = Game.GetAllUnits()
            .Where(e => e.GetPlayer().IsEnemy(_self) && !e.GetUnitType().IsBuilding())
            .ToList();

        var nearbyEnemies = allEnemyUnits
            .Where(e => military.Any(u => u.GetPosition().GetDistance(e.GetPosition()) < 20 * 32))
            .ToList();

        if (nearbyEnemies.Count > 0)
        {
            // True swarm: each unit attacks its own closest enemy
            foreach (var unit in military)
            {
                var closestEnemy = nearbyEnemies
                    .OrderBy(e => unit.GetPosition().GetDistance(e.GetPosition()))
                    .First();
                if (unit.IsIdle() || unit.GetPosition().GetDistance(closestEnemy.GetPosition()) > 10 * 32)
                    unit.Attack(closestEnemy);
            }
            BotMode = $"Swarming {nearbyEnemies.Count} Enemies";
            return;
        }

        // ── Strategy-specific posture overrides ───────────────────────────────
        // Defensive: military ALWAYS holds at base — never proactive waves.
        // The only way Defensive units fight is counter-attack from CheckForThreats / Priority 1.
        if (CurrentStrategy == BotStrategy.Defensive)
        {
            HoldDefensivePosition(military);
            BotMode = $"Fortress Mode ({military.Count} units on guard)";
            return;
        }

        // Economic: hold at base until army is large enough to overwhelm; don't trickle.
        if (CurrentStrategy == BotStrategy.Economic && MilitaryCount < GetAttackThreshold())
        {
            HoldDefensivePosition(military);
            BotMode = $"Eco Guard ({military.Count}/{GetAttackThreshold()} needed to attack)";
            return;
        }

        // Aggressive: skip the slow rally/wave system — attack the instant threshold is reached.
        if (CurrentStrategy == BotStrategy.Aggressive && !_retreating &&
            !_waveInProgress && MilitaryCount >= GetAttackThreshold())
        {
            _attackWaveNumber++;
            _currentWaveUnits = military.Count;
            _waveInProgress = true;
            _lastWaveTime = DateTime.UtcNow;
            _attackEventLogged = false;
            BotMode = $"AGGRESSIVE RUSH! Wave #{_attackWaveNumber}";
            Log($"🔥 AGGRESSIVE RUSH #{_attackWaveNumber}! Sending {military.Count} units with no rally delay!");
            LogAttackWaveEvent(_attackWaveNumber, military.Count);
            AttackEnemy();
            return;
        }
        // ─────────────────────────────────────────────────────────────────────

        // Priority 3: Check wave completion
        CheckWaveCompletion();

        // Priority 3.5: Hide when army is critically low — wait until capacity is sufficient
        int hideThreshold = Math.Max(3, GetAttackThreshold() / 5);

        // Priority 4: Handle retreating — hold as defenders until threshold is rebuilt
        if (_retreating)
        {
            if (MilitaryCount >= GetAttackThreshold())
            {
                Log($"Army rebuilt to {MilitaryCount} units (threshold: {GetAttackThreshold()}). Initiating new swarm!");
                _retreating = false;
                _rallyingForSwarm = false;
            }
            else
            {
                HoldDefensivePosition(military);
                return;
            }
        }

        // Priority 5: Rally phase — group all forces before unleashing the swarm
        if (_rallyingForSwarm)
        {
            ExecuteRallyPhase(military);
            return;
        }

        // Priority 6: Launch attack wave when threshold is met
        if (!_waveInProgress && MilitaryCount >= GetAttackThreshold())
        {
            Log($"Attack threshold reached ({MilitaryCount}/{GetAttackThreshold()})! Rallying for swarm...");
            _rallyingForSwarm = true;
            _rallyStartTime = DateTime.UtcNow;
            ExecuteRallyPhase(military);
            return;
        }

        // Priority 7: During active wave — keep units that are already fighting in battle;
        //             newly-trained idle units hold at base so they don't trickle in as small doomed groups
        if (_waveInProgress)
        {
            var idleUnits = military.Where(u => u.IsIdle()).ToList();
            if (idleUnits.Any())
                HoldDefensivePosition(idleUnits);
            return;
        }

        // Priority 8: Defender stance — hold near base, auto-attack anything that approaches
        HoldDefensivePosition(military);
    }

    /// <summary>
    /// Get attack threshold — never smaller than 1.5× the last wave that was defeated
    /// </summary>
    private int GetAttackThreshold()
    {
        int baseThreshold = CurrentStrategy switch
        {
            BotStrategy.Aggressive => 6,    // Rush with just 6 units — constant pressure
            BotStrategy.Economic => 35,     // Only attack when army is overwhelming
            BotStrategy.Defensive => 50,    // Never attack proactively (posture override above handles this)
            _ => 15                         // Balanced
        };

        // Always require at least 1.5× the size of the last wave that suffered heavy losses
        return Math.Max(baseThreshold, _nextWaveMinimum);
    }

    /// <summary>
    /// Check if we should launch an attack wave
    /// </summary>
    private bool ShouldLaunchAttackWave()
    {
        if (_waveInProgress || _retreating) return false;

        int threshold = GetAttackThreshold();
        return MilitaryCount >= threshold;
    }

    /// <summary>
    /// Launch a coordinated attack wave — initiates rally phase to group forces before swarming
    /// </summary>
    private void LaunchAttackWave()
    {
        if (Game == null || _self == null) return;
        _rallyingForSwarm = true;
        _rallyStartTime = DateTime.UtcNow;
        Log($"Attack wave commanded — rallying {MilitaryCount} units before swarm...");
    }

    /// <summary>
    /// Check if current attack wave has completed
    /// </summary>
    private void CheckWaveCompletion()
    {
        if (!_waveInProgress) return;

        // Aggressive accepts heavier losses before retreating — it fights until 90% of the wave is gone.
        // Other strategies retreat at 70% losses (0.3 survivors).
        double retreatSurvivorFraction = CurrentStrategy == BotStrategy.Aggressive ? 0.1 : 0.3;

        // If more than 70% of army is lost, retreat and escalate the next wave threshold
        if (!_retreating && _currentWaveUnits > 0 && MilitaryCount < (_currentWaveUnits * retreatSurvivorFraction))
        {
            _wavesFailed++;
            _nextWaveMinimum = Math.Min(40, (int)Math.Ceiling(_currentWaveUnits * 1.5));
            Log($"⚠️ Retreating! Lost more than 70% of army in wave #{_attackWaveNumber}. ({MilitaryCount}/{_currentWaveUnits} left) — Next swarm requires at least {GetAttackThreshold()} units.");
            RetreatToBase();
            _retreating = true;
            _lastRetreatTime = DateTime.UtcNow;
            _waveInProgress = false;
            _currentWaveUnits = 0;
            _attackEventLogged = false;
            _rallyingForSwarm = false;
            BotMode = "Retreating to Base";

            // While ground forces retreat, send air units to bomb and harass the enemy
            var airUnits = GetAirMilitaryUnits();
            if (airUnits.Count >= 2)
            {
                Log($"Ground forces retreating — launching air bombing run with {airUnits.Count} air units!");
                LaunchAirBombing(airUnits);
            }
            return;
        }

        // Wave completes when military drops below half the wave size or 30 seconds have passed
        bool waveComplete = MilitaryCount < (_currentWaveUnits / 2) ||
                            (DateTime.UtcNow - _lastWaveTime).TotalSeconds > 30;

        if (waveComplete)
        {
            // If the wave ended with significant losses (>30%), scale up the next required wave
            if (_currentWaveUnits > 0 && MilitaryCount < _currentWaveUnits * 0.7)
                _nextWaveMinimum = Math.Min(40, (int)Math.Ceiling(_currentWaveUnits * 1.5));

            Log($"✅ Wave #{_attackWaveNumber} completed. Rebuilding army... (Current: {MilitaryCount}, Next threshold: {GetAttackThreshold()})");
            _waveInProgress = false;
            _currentWaveUnits = 0;
            _attackEventLogged = false;
            BotMode = "Rebuilding Army";
        }
    }

    /// <summary>
    /// Log attack wave event to database
    /// </summary>
    private void LogAttackWaveEvent(int waveNumber, int unitCount)
    {
        var description = $"Attack Wave #{waveNumber} launched with {unitCount} units (Strategy: {CurrentStrategy})";
        _ = Task.Run(() => LogGameEventAsync("attack_wave", description));
        Log($"EVENT: {description}");
    }

    private void ExecuteCommand()
    {
        if (Game == null || _self == null || CommandReceived == null) return;

        switch (CommandReceived.ToLower())
        {
            case "attack":
                Log($"ATTACK command received! Engaging with {MilitaryCount} units...");
                AttackEnemy();
                break;

            case "defend":
                Log($"DEFEND command received! Pulling back {MilitaryCount} units...");
                DefendBase();
                break;

            case "retreat":
                Log($"RETREAT command received! Retreating all forces to base...");
                RetreatToBase();
                _retreating = true;
                BotMode = "Retreating (Manual)";
                break;

            case "emergency_defense":
                Log($"EMERGENCY DEFENSE command received! Intelligent response...");
                EmergencyDefense();
                break;

            case "expand":
                BotMode = "Expanding";
                Log($"EXPAND command received!");
                break;

            case "build_military":
                Log($"BUILD_MILITARY command received!");
                BotMode = "Build Military Override";
                ForceBuildMilitary();
                break;

            case "build_workers":
                Log($"BUILD_WORKERS command received!");
                BotMode = "Build Workers Override";
                ForceBuildWorkers();
                break;

            case "build_supply":
                Log($"BUILD_SUPPLY command received!");
                BuildSupply();
                break;

            case "build_production":
                Log($"BUILD_PRODUCTION command received!");
                BuildProductionBuilding();
                break;

            case "build_defense":
                Log($"BUILD_DEFENSE command received! Building defensive structure...");
                BuildDefensiveStructure();
                break;

            case "build_air":
                Log($"BUILD_AIR command received! Building air force...");
                if (!_airProductionBuilt)
                    BuildAirProductionBuilding();
                else
                    TrainAirUnits();
                break;

            case "all_in":
                Log($"ALL_IN command received! Sending EVERYTHING!");
                AllInAttack();
                break;

            case "air_bomb":
                Log($"AIR BOMB command received! Launching immediate air strike...");
                var bombUnits = GetAirMilitaryUnits();
                if (bombUnits.Count > 0)
                {
                    LaunchAirBombing(bombUnits);
                    BotMode = $"Air Strike! ({bombUnits.Count} units)";
                }
                else
                    Log("No air units available — use 'build_air' first to establish air production.");
                break;

            case "scout":
                Log($"SCOUT command received! Sending worker to scout...");
                SendScout();
                break;

            case "speed_fast":
                GameSpeedToSet = 0;
                Log($"Game speed set to FASTEST!");
                break;

            case "speed_normal":
                GameSpeedToSet = 24;
                Log($"Game speed set to NORMAL!");
                break;

        }

        CommandReceived = null;
    }

    private void AllInAttack()
    {
        if (Game == null || _self == null) return;
        
        BotMode = "ALL IN!";
        var allUnits = _self.GetUnits()
            .Where(u => !u.GetUnitType().IsBuilding())
            .ToList();
        
        Log($"ALL IN! Attacking with {allUnits.Count} units (workers + military)!");
        
        var enemyStartLocations = Game.GetStartLocations()
            .Where(loc => loc != _self.GetStartLocation())
            .ToList();
        
        if (enemyStartLocations.Count > 0)
        {
            var targetLocation = enemyStartLocations.First();
            var position = new Position(targetLocation.X * 32, targetLocation.Y * 32);
            
            foreach (var unit in allUnits)
            {
                unit.Attack(position);
            }
        }
    }

    private void SendScout()
    {
        if (Game == null || _self == null || ScoutSent) return;

        var worker = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType().IsWorker() && u.IsGatheringMinerals());

        if (worker == null) return;

        var enemyStartLocations = Game.GetStartLocations()
            .Where(loc => loc != _self.GetStartLocation())
            .ToList();

        if (enemyStartLocations.Count > 0)
        {
            var scoutLocation = enemyStartLocations.First();
            var position = new Position(scoutLocation.X * 32, scoutLocation.Y * 32);
            worker.Move(position);

            _scoutUnit = worker;
            ScoutSent = true;

            Log($"SCOUTING: Worker #{worker.GetID()} sent to scout at {position}");
            Log($"Scout mission: Discover enemy base location");
        }
    }

    private void EmergencyDefense()
    {
        if (Game == null || _self == null) return;

        BotMode = "Emergency Defense";

        // Step 1: Defend with existing military
        DefendBase();

        // Step 2: Check if supply blocked
        if (SupplyUsed >= SupplyTotal && SupplyTotal < 200)
        {
            Log("Emergency: Building supply first (supply blocked)");
            BuildSupply();
        }

        // Step 3: Check production buildings
        var productionBuildings = _self.GetUnits()
            .Where(u => u.GetUnitType().CanProduce() && 
                       !u.GetUnitType().IsResourceDepot() &&
                       u.IsCompleted())
            .ToList();

        if (productionBuildings.Count == 0 && Minerals >= 150)
        {
            Log("Emergency: No production buildings! Building one...");
            BuildProductionBuilding();
            return;
        }

        // Step 4: Build military units if we have minerals
        if (Minerals >= 50 && productionBuildings.Count > 0)
        {
            int militaryBuilt = 0;
            foreach (var building in productionBuildings)
            {
                if (!building.IsTraining())
                {
                    var militaryType = GetBasicMilitaryUnit();
                    if (militaryType != null && CanAfford(militaryType.Value))
                    {
                        building.Train(militaryType.Value);
                        militaryBuilt++;
                        Log($"Emergency: Training {militaryType.Value} for defense");
                    }
                }
            }

            if (militaryBuilt > 0)
            {
                Log($"Emergency: Built {militaryBuilt} military units to defend");
            }
            else
            {
                Log("Emergency: Cannot build military - insufficient resources or production busy");
            }
        }
        else
        {
            Log($"Emergency: Not enough minerals ({Minerals}) to build military units");
        }
    }

    private UnitType? GetWorkerType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Probe,
            Race.Terran => UnitType.Terran_SCV,
            Race.Zerg => UnitType.Zerg_Drone,
            _ => null
        };
    }

    private UnitType? GetBasicMilitaryUnit()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Zealot,
            Race.Terran => UnitType.Terran_Marine,
            Race.Zerg => UnitType.Zerg_Zergling,
            _ => null
        };
    }

    private UnitType? GetSupplyType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Pylon,
            Race.Terran => UnitType.Terran_Supply_Depot,
            Race.Zerg => UnitType.Zerg_Overlord,
            _ => null
        };
    }

    private UnitType? GetProductionBuildingType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Gateway,
            Race.Terran => UnitType.Terran_Barracks,
            Race.Zerg => UnitType.Zerg_Spawning_Pool,
            _ => null
        };
    }

    private UnitType? GetAdvancedProductionBuildingType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Cybernetics_Core, // Enables Dragoons
            Race.Terran => UnitType.Terran_Factory, // Enables Vultures/Tanks
            Race.Zerg => UnitType.Zerg_Hydralisk_Den, // Enables Hydralisks
            _ => null
        };
    }

    private UnitType? GetDefensiveBuildingType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Photon_Cannon,
            Race.Terran => UnitType.Terran_Bunker,
            Race.Zerg => UnitType.Zerg_Sunken_Colony,
            _ => null
        };
    }

    private UnitType? GetAdvancedMilitaryUnit()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Dragoon,
            Race.Terran => UnitType.Terran_Vulture,
            Race.Zerg => UnitType.Zerg_Hydralisk,
            _ => null
        };
    }

    private UnitType? GetExpansionBuildingType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Nexus,
            Race.Terran => UnitType.Terran_Command_Center,
            Race.Zerg => UnitType.Zerg_Hatchery,
            _ => null
        };
    }

    private bool CanAfford(UnitType unitType)
    {
        if (_self == null) return false;
        return _self.Minerals() >= unitType.MineralPrice() && 
               _self.Gas() >= unitType.GasPrice();
    }

    private void BuildSupply(bool allowDuplicate = false)
    {
        if (Game == null || _self == null) return;

        var supplyType = GetSupplyType();
        if (supplyType == null) return;

        // Allow concurrent supply builds when urgently needed; cap at 2 in-progress
        var buildingSupplyCount = _self.GetUnits()
            .Count(u => u.GetUnitType() == supplyType.Value && !u.IsCompleted());

        if (!allowDuplicate && buildingSupplyCount > 0) return;
        if (buildingSupplyCount >= 2) return;

        if (_race == Race.Zerg && supplyType == UnitType.Zerg_Overlord)
        {
            var larvae = _self.GetUnits().FirstOrDefault(u => u.GetUnitType() == UnitType.Zerg_Larva);
            if (larvae != null && CanAfford(supplyType.Value))
            {
                larvae.Morph(supplyType.Value);
                Log($"Morphing Overlord");
            }
            return;
        }

        if (!CanAfford(supplyType.Value)) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        var buildLocation = _self.GetStartLocation();
        var targetTile = Game.GetBuildLocation(supplyType.Value, buildLocation, 64, false);

        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(supplyType.Value, targetTile);
            Log($"Building {supplyType.Value} - Supply will be {SupplyTotal + 8}");
        }
    }

    private void BuildProductionBuilding()
    {
        if (Game == null || _self == null) return;

        var buildingType = GetProductionBuildingType();
        if (buildingType == null || !CanAfford(buildingType.Value)) return;

        // Check if already building one
        var buildingProduction = _self.GetUnits()
            .Any(u => u.GetUnitType() == buildingType.Value && !u.IsCompleted());
        
        if (buildingProduction) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        var buildLocation = _self.GetStartLocation();
        
        TilePosition targetTile;
        if (_race == Race.Protoss)
        {
            targetTile = BuildLocation.Get(Game, buildingType.Value, buildLocation, 64, 2);
        }
        else
        {
            targetTile = Game.GetBuildLocation(buildingType.Value, buildLocation, 64, buildingType.Value.RequiresCreep());
        }

        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(buildingType.Value, targetTile);
            _productionBuildingsBuilt++;
            BotMode = "Building Production";
            Log($"Building {buildingType.Value} #{_productionBuildingsBuilt}");
        }
    }

    private void AttackEnemy()
    {
        if (Game == null || _self == null) return;

        BotMode = "Attacking";

        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        if (military.Count == 0)
        {
            Log("Attack cancelled: No military available!");
            return;
        }

        if (!_attackEventLogged)
        {
            LogAttackEvent(military.Count);
            _attackEventLogged = true;
            HasSentAttack = true;
        }

        var visibleEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) && u.IsVisible())
            .ToList();

        if (visibleEnemies.Count > 0)
        {
            // Identify high-priority threats for focus fire
            var highPriorityTargets = visibleEnemies
                .Where(e =>
                {
                    var ut = e.GetUnitType();
                    return ut == UnitType.Terran_Siege_Tank_Siege_Mode ||
                           ut == UnitType.Zerg_Lurker ||
                           ut == UnitType.Protoss_High_Templar ||
                           ut == UnitType.Terran_Bunker;
                })
                .OrderBy(e => e.GetHitPoints())
                .ToList();

            // Assign ~30% of army to focus-fire highest-priority threat
            int focusCount = Math.Max(3, military.Count / 3);
            int assigned = 0;
            if (highPriorityTargets.Count > 0)
            {
                var focusTarget = highPriorityTargets.First();
                Log($"Focus-fire: {focusCount} units targeting {focusTarget.GetUnitType()} HP:{focusTarget.GetHitPoints()}");
                foreach (var unit in military.Take(focusCount))
                {
                    unit.Attack(focusTarget);
                    assigned++;
                }
            }

            // Remaining units: each attacks its own closest enemy for true distributed swarm
            var combatEnemies = visibleEnemies
                .Where(e => e.GetUnitType().CanAttack() || e.GetUnitType().IsBuilding())
                .ToList();
            if (combatEnemies.Count == 0) combatEnemies = visibleEnemies;

            Log($"Swarm attack: {military.Count - assigned} units engaging {combatEnemies.Count} enemies (distributed)");
            foreach (var unit in military.Skip(assigned))
            {
                var closest = combatEnemies
                    .OrderBy(e => unit.GetPosition().GetDistance(e.GetPosition()))
                    .First();
                unit.Attack(closest);
            }

            // Activate Stim Packs for Terran Marines during attack
            if (_race == Race.Terran)
                ActivateStimPacks(military);
        }
        else
        {
            // No visible enemies — attack-move to known enemy base or predicted start location
            TilePosition? knownLocation = EnemyBaseLocation;
            if (!knownLocation.HasValue)
            {
                var enemyStart = Game.GetStartLocations()
                    .Where(loc => loc != _self.GetStartLocation())
                    .OrderBy(loc => loc.GetDistance(_self.GetStartLocation()))
                    .FirstOrDefault();
                if (enemyStart.IsValid(Game))
                    knownLocation = enemyStart;
            }

            if (knownLocation.HasValue)
            {
                var position = new Position(knownLocation.Value.X * 32, knownLocation.Value.Y * 32);
                Log($"Swarm attack-moving {military.Count} units to {position}");
                foreach (var unit in military)
                    unit.Attack(position); // attack-move engages all enemies en route
            }
        }
    }

    /// <summary>
    /// Retreat all military units to base
    /// </summary>
    private void RetreatToBase()
    {
        if (Game == null || _self == null) return;
        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32 + 128, baseLocation.Y * 32 + 128);
        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() && !u.GetUnitType().IsWorker() && !u.GetUnitType().IsBuilding())
            .ToList();
        foreach (var unit in military)
        {
            unit.Attack(basePosition); // Use attack-move for retreat
        }
        Log($"All military units retreating to base at {basePosition}");
    }

    private void DefendBase()
    {
        if (Game == null || _self == null) return;

        BotMode = "Defending";

        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() && 
                       !u.GetUnitType().IsWorker() && 
                       !u.GetUnitType().IsBuilding())
            .ToList();

        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        // Find nearest enemy
        var nearbyEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) && 
                       u.GetPosition().GetDistance(basePosition) < 20 * 32)
            .OrderBy(e => e.GetPosition().GetDistance(basePosition))
            .ToList();

        if (nearbyEnemies.Count > 0)
        {
            var closestThreat = nearbyEnemies.First();
            Log($"Defending against {nearbyEnemies.Count} enemies! Engaging with {military.Count} units!");

            // Distributed defense: each unit attacks its closest enemy
            foreach (var unit in military)
            {
                var nearest = nearbyEnemies
                    .OrderBy(e => unit.GetPosition().GetDistance(e.GetPosition()))
                    .First();
                unit.Attack(nearest);
            }

            // Workers fight back if enemy is very close (emergency)
            if (nearbyEnemies.Count >= military.Count && nearbyEnemies[0].GetPosition().GetDistance(basePosition) < 10 * 32)
            {
                var workers = _self.GetUnits()
                    .Where(u => u.GetUnitType().IsWorker())
                    .Take(5) // Send 5 workers to help
                    .ToList();

                Log($"EMERGENCY! Sending {workers.Count} workers to defend!");
                foreach (var worker in workers)
                {
                    worker.Attack(closestThreat);
                }
            }
        }
        else
        {
            foreach (var unit in military)
            {
                unit.Move(basePosition);
            }
        }
    }

    private void AggressiveDefense()
    {
        if (Game == null || _self == null) return;

        BotMode = "COUNTER-ATTACK";

        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        // Get ALL military units for defense
        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() && 
                       !u.GetUnitType().IsWorker() && 
                       !u.GetUnitType().IsBuilding())
            .ToList();

        // Find ALL nearby enemy units (expanded range)
        var nearbyEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) && 
                       u.GetPosition().GetDistance(basePosition) < 25 * 32)
            .ToList();

        if (nearbyEnemies.Count == 0) return;

        // Prioritize targets: Combat units > Workers > Buildings
        var prioritizedEnemies = nearbyEnemies
            .OrderBy(e => e.GetUnitType().IsWorker() ? 2 : 0)  // Workers get priority 2
            .ThenBy(e => e.GetUnitType().IsBuilding() ? 3 : 1) // Combat units get priority 1, buildings 3
            .ThenBy(e => e.GetPosition().GetDistance(basePosition)) // Then by distance
            .ToList();

        var primaryTarget = prioritizedEnemies.First();

        Log($"Counter-attacking {nearbyEnemies.Count} enemies! Primary target: {primaryTarget.GetUnitType()}");

        // Distributed defense: each unit attacks its closest enemy
        foreach (var unit in military)
        {
            if (unit.IsIdle() || unit.GetPosition().GetDistance(primaryTarget.GetPosition()) > 8 * 32)
            {
                var closestThreat = prioritizedEnemies
                    .OrderBy(e => unit.GetPosition().GetDistance(e.GetPosition()))
                    .First();
                unit.Attack(closestThreat);
            }
        }

        // Emergency worker defense if we're heavily outnumbered
        var threatLevel = nearbyEnemies.Count(e => !e.GetUnitType().IsWorker());
        if (threatLevel > military.Count * 1.5 && primaryTarget.GetPosition().GetDistance(basePosition) < 12 * 32)
        {
            var workers = _self.GetUnits()
                .Where(u => u.GetUnitType().IsWorker())
                .OrderBy(w => w.GetPosition().GetDistance(primaryTarget.GetPosition()))
                .Take(Math.Min(8, threatLevel)) // Send up to 8 workers
                .ToList();

            if (workers.Count > 0)
            {
                Log($"CRITICAL THREAT! Mobilizing {workers.Count} workers to assist defense!");
                foreach (var worker in workers)
                {
                    worker.Attack(primaryTarget);
                }
            }
        }

        // Attack-move idle units to base position to intercept enemies
        var idleUnits = military.Where(u => u.IsIdle()).ToList();
        if (idleUnits.Count > 0)
        {
            foreach (var unit in idleUnits)
            {
                unit.Attack(basePosition);
            }
        }
    }

    private void ForceBuildMilitary()
    {
        if (Game == null || _self == null) return;

        var productionBuildings = _self.GetUnits()
            .Where(u => u.GetUnitType().CanProduce() && 
                       !u.GetUnitType().IsResourceDepot() &&
                       u.IsCompleted())
            .ToList();

        if (productionBuildings.Count == 0)
        {
            Log("No production buildings available. Building one...");
            BuildProductionBuilding();
            return;
        }

        bool anyTraining = false;
        foreach (var building in productionBuildings)
        {
            if (!building.IsTraining())
            {
                var militaryType = GetBasicMilitaryUnit();
                if (militaryType != null && CanAfford(militaryType.Value))
                {
                    building.Train(militaryType.Value);
                    Log($"Force training {militaryType.Value}");
                    anyTraining = true;
                }
                else if (militaryType != null)
                {
                    Log($"Cannot afford {militaryType.Value} - Need {militaryType.Value.MineralPrice()} minerals, {militaryType.Value.GasPrice()} gas");
                }
            }
        }

        if (!anyTraining)
        {
            Log("All production buildings busy or insufficient resources");
        }
    }

    private void ForceBuildWorkers()
    {
        if (Game == null || _self == null) return;

        var bases = _self.GetUnits().Where(u => u.GetUnitType().IsResourceDepot()).ToList();
        
        if (bases.Count == 0)
        {
            Log("No resource depots available!");
            return;
        }

        bool anyTraining = false;
        foreach (var baseUnit in bases)
        {
            if (baseUnit.IsIdle() && !baseUnit.IsTraining())
            {
                var workerType = GetWorkerType();
                if (workerType != null && CanAfford(workerType.Value))
                {
                    baseUnit.Train(workerType.Value);
                    Log($"Force training worker #{WorkerCount + 1}");
                    anyTraining = true;
                }
                else if (workerType != null)
                {
                    Log($"Cannot afford worker - Need {workerType.Value.MineralPrice()} minerals");
                }
            }
        }

        if (!anyTraining)
        {
            Log("All bases busy training or insufficient resources");
        }
    }

    public override void OnUnitComplete(Unit unit)
    {
        if (unit.GetPlayer() != _self) return;
        
        var unitType = unit.GetUnitType();
        
        if (unitType.IsWorker())
        {
            _totalWorkersBuilt++;
            Log($"Worker completed: {unitType} (Total built: {_totalWorkersBuilt})");
        }
        else if (unitType.CanAttack() && !unitType.IsBuilding())
        {
            _militaryUnitsCreated++;
            Log($"Military completed: {unitType} (Total created: {_militaryUnitsCreated})");
        }
        else if (unitType.IsBuilding())
        {
            Log($"Building completed: {unitType}");
        }
    }

    public override void OnUnitDestroy(Unit unit)
    {
        if (unit.GetPlayer() == _self)
        {
            Log($"Our {unit.GetUnitType()} destroyed!");
        }
        else if (unit.GetPlayer().IsEnemy(_self))
        {
            Log($"Enemy {unit.GetUnitType()} destroyed!");
        }
    }

    // Successfully expands to second base
    private void ManageExpansion()
    {
        if (Game == null || _self == null) return;

        // Aggressive never expands — all resources go into constant attack waves.
        if (CurrentStrategy == BotStrategy.Aggressive) return;

        // Defensive never expands — staying put is the whole strategy.
        if (CurrentStrategy == BotStrategy.Defensive) return;

        // Economic expands as soon as possible — just needs workers and minerals, no military req.
        if (CurrentStrategy == BotStrategy.Economic)
        {
            if (!_hasExpanded && WorkerCount >= 12 && Minerals >= 400)
                BuildExpansion();
            return;
        }

        // Balanced: expand once there is a defensive army to protect the new base.
        if (!_hasExpanded && WorkerCount >= 16 && Minerals >= 400 && MilitaryCount >= 15)
            BuildExpansion();
        if (!_hasExpanded && WorkerCount >= 20 && Minerals > 800 && MilitaryCount >= 15)
            BuildExpansion();
    }

    private void BuildExpansion()
    {
        if (Game == null || _self == null || _hasExpanded) return;

        var expansionType = GetExpansionBuildingType();
        if (expansionType == null || !CanAfford(expansionType.Value)) return;

        // Find expansion location
        if (_expansionLocation == null)
        {
            var startLocations = Game.GetStartLocations().ToList();
            var myStart = _self.GetStartLocation();

            // Find closest expansion (not our starting location)
            var expansionLoc = startLocations
                .Where(loc => loc != myStart)
                .OrderBy(loc => loc.GetDistance(myStart))
                .FirstOrDefault();

            if (expansionLoc == null || !expansionLoc.IsValid(Game))
            {
                Log("Could not find valid expansion location");
                return;
            }

            _expansionLocation = expansionLoc;
        }

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null || _expansionLocation == null) return;

        builder.Build(expansionType.Value, _expansionLocation.Value);
        _hasExpanded = true;
        BotMode = "Expanding!";
        Log($"Building expansion {expansionType.Value} at {_expansionLocation}");
        LogExpansionEvent();
    }
    // Full tech progression: gas infrastructure, upgrade buildings, and all upgrade levels 1→2→3
    private void ManageUpgrades()
    {
        if (Game == null || _self == null) return;

        // Build gas refinery early for tech access.
        // Economic builds gas as soon as possible — tech upgrades are their mid-game strength.
        int gasRefineryWorkerTrigger = CurrentStrategy == BotStrategy.Economic ? 8 : 10;
        if (WorkerCount >= gasRefineryWorkerTrigger)
            BuildGasRefinery();

        // Assign workers to gas once refinery is up
        AssignWorkersToGas();

        // Build upgrade building for weapons/armor research
        if (WorkerCount >= 10 && MilitaryCount >= 4)
            EnsureUpgradeBuildingBuilt();

        // Build tech lab for race-specific combat abilities
        if (MilitaryCount >= 8 && Gas >= 50)
            BuildTechLab();

        // Research continuously through all levels
        if (MilitaryCount >= 4 && Gas >= 50)
            ResearchUpgrades();

        // Research race-specific combat abilities (Psionic Storm, Siege Mode, Lurker Aspect…)
        if (MilitaryCount >= 6 && Gas >= 100)
            ResearchAbilities();
    }

    private void ResearchUpgrades()
    {
        if (Game == null || _self == null) return;

        UnitType? upgradeBuilding = _race switch
        {
            Race.Protoss => UnitType.Protoss_Forge,
            Race.Terran => UnitType.Terran_Engineering_Bay,
            Race.Zerg => UnitType.Zerg_Evolution_Chamber,
            _ => null
        };

        if (upgradeBuilding == null) return;

        var upgradeStructure = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == upgradeBuilding.Value && u.IsCompleted());

        if (upgradeStructure == null || upgradeStructure.IsUpgrading() || upgradeStructure.IsResearching()) return;

        var weaponUpgrade = _race switch
        {
            Race.Protoss => UpgradeType.Protoss_Ground_Weapons,
            Race.Terran => UpgradeType.Terran_Infantry_Weapons,
            Race.Zerg => UpgradeType.Zerg_Melee_Attacks,
            _ => UpgradeType.None
        };

        var armorUpgrade = _race switch
        {
            Race.Protoss => UpgradeType.Protoss_Ground_Armor,
            Race.Terran => UpgradeType.Terran_Infantry_Armor,
            Race.Zerg => UpgradeType.Zerg_Carapace,
            _ => UpgradeType.None
        };

        if (weaponUpgrade == UpgradeType.None) return;

        int weaponLevel = _self.GetUpgradeLevel(weaponUpgrade);
        int armorLevel = _self.GetUpgradeLevel(armorUpgrade);

        // Research weapons to level 3 first, then armor to level 3
        UpgradeType toResearch = UpgradeType.None;
        if (weaponLevel < 3)
            toResearch = weaponUpgrade;
        else if (armorLevel < 3)
            toResearch = armorUpgrade;

        if (toResearch == UpgradeType.None) return;

        int currentLevel = toResearch == weaponUpgrade ? weaponLevel : armorLevel;
        if (Minerals >= toResearch.MineralPrice() && Gas >= toResearch.GasPrice())
        {
            upgradeStructure.Upgrade(toResearch);
            _upgradesResearched++;
            Log($"🔬 Researching {toResearch} Level {currentLevel + 1}/3");
        }

        // Also research Stim Packs if Terran Academy is available
        if (_race == Race.Terran)
            ResearchTerranAbilities();
    }

    private void ManageDefensiveStructures()
    {
        if (Game == null || _self == null) return;

        // Strategy-based defensive building targets (Feature 2)
        int defenseTarget = CurrentStrategy switch
        {
            BotStrategy.Defensive => 8, // Turtles behind a wall of static defenses
            BotStrategy.Economic => 2,  // Minimal — relies on economy advantage
            BotStrategy.Aggressive => 0, // Never — every mineral goes to the rush
            _ => 3 // Balanced
        };

        if (_defensiveBuildingsBuilt >= defenseTarget) return;

        // Build defensive structures based on strategy
        if (WorkerCount >= 12 && Minerals >= 150)
        {
            BuildDefensiveStructure();
        }
    }

    private void BuildDefensiveStructure()
    {
        if (Game == null || _self == null) return;

        // Check defense target based on strategy
        int defenseTarget = CurrentStrategy switch
        {
            BotStrategy.Defensive => 8,
            BotStrategy.Economic => 2,
            BotStrategy.Aggressive => 0,
            _ => 3
        };

        if (_defensiveBuildingsBuilt >= defenseTarget) return;

        var defenseType = GetDefensiveBuildingType();
        if (defenseType == null) return;

        // For Zerg, need to build Creep Colony first, then morph to Sunken
        if (_race == Race.Zerg && defenseType == UnitType.Zerg_Sunken_Colony)
        {
            // Check if we have a Creep Colony to morph
            var creepColony = _self.GetUnits()
                .FirstOrDefault(u => u.GetUnitType() == UnitType.Zerg_Creep_Colony && u.IsCompleted());

            if (creepColony != null && Minerals >= 50)
            {
                creepColony.Morph(UnitType.Zerg_Sunken_Colony);
                _defensiveBuildingsBuilt++;
                Log($"Morphing Sunken Colony (Defense {_defensiveBuildingsBuilt}/{defenseTarget}, Strategy: {CurrentStrategy})");
                return;
            }

            // Build Creep Colony if we don't have one being built
            var buildingCreep = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Zerg_Creep_Colony);

            if (!buildingCreep && Minerals >= 75)
            {
                var builder = _self.GetUnits()
                    .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
                    .FirstOrDefault();

                if (builder != null)
                {
                    var buildLocation = _self.GetStartLocation();
                    var targetTile = Game.GetBuildLocation(UnitType.Zerg_Creep_Colony, buildLocation, 20, true);

                    if (targetTile != null && targetTile.IsValid(Game))
                    {
                        builder.Build(UnitType.Zerg_Creep_Colony, targetTile);
                        Log($"Building Creep Colony for Sunken");
                    }
                }
            }
            return;
        }

        //For Terran and Protoss, directly build the defensive structure
        if (CanAfford(defenseType.Value))
        {
            var builder = _self.GetUnits()
                .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
                .FirstOrDefault();

            if (builder != null)
            {
                var buildLocation = _self.GetStartLocation();
                TilePosition targetTile;

                if (_race == Race.Protoss)
                {
                    targetTile = BuildLocation.Get(Game, defenseType.Value, buildLocation, 20, 2);
                }
                else
                {
                    targetTile = Game.GetBuildLocation(defenseType.Value, buildLocation, 20, false);
                }

                if (targetTile != null && targetTile.IsValid(Game))
                {
                    builder.Build(defenseType.Value, targetTile);
                    _defensiveBuildingsBuilt++;
                    Log($"Building {defenseType.Value} (Defense {_defensiveBuildingsBuilt}/{defenseTarget}, Strategy: {CurrentStrategy})");
                }
            }
        }
    }

    private void BuildAdvancedProductionBuilding()
    {
        if (Game == null || _self == null || _advancedProductionBuilt) return;

        var buildingType = GetAdvancedProductionBuildingType();
        if (buildingType == null || !CanAfford(buildingType.Value)) return;

        // For Protoss Cybernetics Core, need Gateway first
        if (_race == Race.Protoss && buildingType == UnitType.Protoss_Cybernetics_Core)
        {
            var hasGateway = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Protoss_Gateway && u.IsCompleted());

            if (!hasGateway) return;
        }

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        var buildLocation = _self.GetStartLocation();
        TilePosition targetTile;

        if (_race == Race.Protoss)
        {
            targetTile = BuildLocation.Get(Game, buildingType.Value, buildLocation, 64, 2);
        }
        else
        {
            targetTile = Game.GetBuildLocation(buildingType.Value, buildLocation, 64, buildingType.Value.RequiresCreep());
        }

        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(buildingType.Value, targetTile);
            _advancedProductionBuilt = true;
            Log($"Building {buildingType.Value} for advanced units");
        }
    }

    private UnitType? GetMilitaryUnitToBuild(Unit productionBuilding)
    {
        if (_self == null) return null;

        var buildingType = productionBuilding.GetUnitType();

        if (buildingType == UnitType.Protoss_Gateway)
        {
            var hasCyberCore = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Protoss_Cybernetics_Core && u.IsCompleted());
            var hasTemplarArchives = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Protoss_Templar_Archives && u.IsCompleted());

            bool gasRich = Gas > 300;

            // Pro composition with gas spending: Zealots + Dragoons + Dark Templar (cloaked) + High Templar
            int slot = MilitaryCount % 7;
            if (hasTemplarArchives && (slot == 5 || (gasRich && slot % 3 == 0)))
                return UnitType.Protoss_Dark_Templar; // Permanently cloaked assassin
            if (hasTemplarArchives && (slot == 6 || (gasRich && slot % 4 == 0)))
                return UnitType.Protoss_High_Templar;
            if (hasCyberCore && (slot >= 2 || gasRich))
                return UnitType.Protoss_Dragoon; // Costs 50 gas - helps spend gas
            return UnitType.Protoss_Zealot;
        }
        else if (buildingType == UnitType.Terran_Barracks)
        {
            bool gasRich = Gas > 300;
            // Bio composition: Marines + Medics; extra Medics when gas piling up — Medics keep Marines alive, effectively doubling army lifespan
            var hasAcademy = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Terran_Academy && u.IsCompleted());
            if (hasAcademy && (MilitaryCount % 3 == 2 || gasRich))
                return UnitType.Terran_Medic; // Costs 25 gas - helps spend gas
            return UnitType.Terran_Marine;
        }
        else if (buildingType == UnitType.Zerg_Spawning_Pool)
        {
            return UnitType.Zerg_Zergling;
        }
        // Advanced production buildings
        else if (buildingType == UnitType.Terran_Factory)
        {
            // Siege Tanks are the strongest Terran unit — build them as soon as Machine Shop exists
            var hasMachineShop = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Terran_Machine_Shop && u.IsCompleted());
            if (hasMachineShop)
                return UnitType.Terran_Siege_Tank_Tank_Mode; // Costs 100 gas
            // Goliath for anti-air when gas is plentiful
            if (Gas > 200)
                return UnitType.Terran_Goliath; // Costs 50 gas
            return UnitType.Terran_Vulture;
        }
        else if (buildingType == UnitType.Zerg_Hydralisk_Den)
        {
            return UnitType.Zerg_Hydralisk;
        }

        return GetBasicMilitaryUnit();
    }


    /// Check scouting progress and detect enemy base

    private void CheckScoutingProgress()
    {
        if (Game == null || _self == null || !ScoutSent || EnemyLocationDiscovered) return;

        // Check if scout is still alive
        if (_scoutUnit == null || !_scoutUnit.Exists())
        {
            Log("Scout unit lost! Consider sending another scout.");
            _scoutUnit = null;
            return;
        }

        // Check if scout can see enemy buildings
        var scoutPosition = _scoutUnit.GetPosition();
        var visibleEnemyBuildings = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) && 
                       u.GetUnitType().IsBuilding() &&
                       _scoutUnit.GetDistance(u) < 10 * 32) // Within scout's sight range
            .ToList();

        if (visibleEnemyBuildings.Count > 0)
        {
            var enemyBuilding = visibleEnemyBuildings.First();
            EnemyBaseLocation = enemyBuilding.GetTilePosition();
            EnemyLocationDiscovered = true;

            Log($"ENEMY DISCOVERED! Scout found enemy base at {EnemyBaseLocation}");
            Log($"Enemy has {visibleEnemyBuildings.Count} visible buildings");
            Log($"Scouting mission complete!");
            LogScoutEvent();

            // Return scout to base
            var baseLocation = _self.GetStartLocation();
            var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);
            _scoutUnit.Move(basePosition);
        }
    }

    /// <summary>
    /// Check for completed tech upgrades and log them
    /// </summary>
    private void CheckTechUpgrades()
    {
        if (Game == null || _self == null) return;

        // Check every 2 seconds
        if (_frameCount % 48 != 0) return;

        // List of upgrades to check based on race
        var upgradeList = _race switch
        {
            Race.Protoss => new[] 
            { 
                UpgradeType.Protoss_Ground_Weapons,
                UpgradeType.Protoss_Ground_Armor,
                UpgradeType.Protoss_Plasma_Shields
            },
            Race.Terran => new[]
            {
                UpgradeType.Terran_Infantry_Weapons,
                UpgradeType.Terran_Infantry_Armor,
                UpgradeType.Terran_Vehicle_Weapons,
                UpgradeType.Terran_Vehicle_Plating
            },
            Race.Zerg => new[]
            {
                UpgradeType.Zerg_Melee_Attacks,
                UpgradeType.Zerg_Missile_Attacks,
                UpgradeType.Zerg_Carapace,
                UpgradeType.Zerg_Flyer_Attacks
            },
            _ => Array.Empty<UpgradeType>()
        };

        foreach (var upgrade in upgradeList)
        {
            var upgradeName = upgrade.ToString();

            // Check if upgrade is complete and not already logged
            if (_self.GetUpgradeLevel(upgrade) > 0 && !_completedUpgrades.Contains(upgradeName))
            {
                _completedUpgrades.Add(upgradeName);

                Log($"🔬 TECH COMPLETE: {upgradeName} Level {_self.GetUpgradeLevel(upgrade)} (Total upgrades tracked: {_completedUpgrades.Count})");
                LogUpgradeEvent(upgradeName);
            }
        }
    }

    ///
    /// Check if bot is supply blocked and track duration
    /// 
    private void CheckSupplyBlocking()
    {
        if (Game == null || _self == null) return;

        bool currentlyBlocked = (SupplyUsed >= SupplyTotal && SupplyTotal < 200);

        if (currentlyBlocked)
        {
            if (!_wasSupplyBlocked)
            {
                Log("SUPPLY BLOCKED! Building supply immediately...");
                BuildSupply(allowDuplicate: true);
            }

            SupplyBlockedFrames++;

            // Warn every 5 seconds (120 frames = 5 seconds at normal speed)
            if (SupplyBlockedFrames % 120 == 0)
            {
                int seconds = SupplyBlockedFrames / 24; // 24 frames per second
                Log($"WARNING: Supply blocked for {seconds} seconds!");
                LogSupplyBlockedEvent(seconds);

                if (seconds >= 15)
                {
                    Log($"CRITICAL: Supply blocked for 15+ seconds! This is a problem!");
                }
            }

            _wasSupplyBlocked = true;
        }
        else
        {
            if (_wasSupplyBlocked && SupplyBlockedFrames > 0)
            {
                int seconds = SupplyBlockedFrames / 24;
                Log($"Supply unblocked after {seconds} seconds");
            }

            SupplyBlockedFrames = 0;
            _wasSupplyBlocked = false;
        }
    }


    /// <summary>
    /// Create a new match record via HTTP POST to /api/matches
    /// </summary>
    private async Task<int?> CreateMatchRecordAsync(string race)
    {
        try
        {
            var requestData = new { race = race };
            var json = System.Text.Json.JsonSerializer.Serialize(requestData);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/matches", content);

            if (response.IsSuccessStatusCode)
            {
                var responseJson = await response.Content.ReadAsStringAsync();
                var matchResponse = System.Text.Json.JsonSerializer.Deserialize<MatchResponse>(responseJson, 
                    new System.Text.Json.JsonSerializerOptions 
                    { 
                        PropertyNameCaseInsensitive = true 
                    });
                return matchResponse?.Id;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                Log($"API Error creating match: {response.StatusCode} - {error}");
                return null;
            }
        }
        catch (HttpRequestException ex)
        {
            Log($"HTTP Error creating match: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Update match record via HTTP PUT to /api/matches/{id}
    /// </summary>
    private async Task UpdateMatchRecordAsync(int matchId, MatchEndData matchEndData)
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(matchEndData);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PutAsync($"/api/matches/{matchId}", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Log($"API Error updating match: {response.StatusCode} - {error}");
            }
        }
        catch (HttpRequestException ex)
        {
            Log($"HTTP Error updating match: {ex.Message}");
        }
    }

    /// <summary>
    /// Response model for match creation
    /// </summary>
    private class MatchResponse
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// Log a game event to the database via HTTP POST
    /// </summary>
    private async Task LogGameEventAsync(string eventType, string description)
    {
        if (!_currentMatchId.HasValue) return;

        try
        {
            var eventData = new
            {
                matchId = _currentMatchId.Value,
                timestamp = DateTime.UtcNow,
                eventType = eventType,
                description = description
            };

            var json = System.Text.Json.JsonSerializer.Serialize(eventData);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/events", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Log($"Failed to log event: {response.StatusCode} - {error}");
            }
        }
        catch (Exception ex)
        {
            Log($"Error logging event: {ex.Message}");
        }
    }

    /// <summary>
    /// Log expansion event
    /// </summary>
    private void LogExpansionEvent()
    {
        var description = $"Expansion started at {_expansionLocation}";
        _ = Task.Run(() => LogGameEventAsync("expansion", description));
        Log($"EVENT: {description}");
    }

    /// <summary>
    /// Log upgrade event
    /// </summary>
    private void LogUpgradeEvent(string upgradeName)
    {
        var description = $"Research completed: {upgradeName}";
        _ = Task.Run(() => LogGameEventAsync("upgrade", description));

        // Log to TechUpgrades table
        _ = Task.Run(() => LogTechUpgradeAsync(upgradeName));

        Log($"EVENT: {description}");
    }

    /// <summary>
    /// Log tech upgrade completion to TechUpgrades table
    /// </summary>
    private async Task LogTechUpgradeAsync(string upgradeName)
    {
        if (!_currentMatchId.HasValue) return;

        try
        {
            var techData = new
            {
                matchId = _currentMatchId.Value,
                upgradeName = upgradeName,
                completionTime = DateTime.UtcNow
            };

            var json = System.Text.Json.JsonSerializer.Serialize(techData);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/tech", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                Log($"Failed to log tech upgrade: {response.StatusCode} - {error}");
            }
        }
        catch (Exception ex)
        {
            Log($"Error logging tech upgrade: {ex.Message}");
        }
    }

    /// <summary>
    /// Log scout event
    /// </summary>
    private void LogScoutEvent()
    {
        var description = $"Enemy base discovered at {EnemyBaseLocation}";
        _ = Task.Run(() => LogGameEventAsync("scout", description));
        Log($"EVENT: {description}");
    }

    /// <summary>
    /// Log attack event
    /// </summary>
    private void LogAttackEvent(int unitCount)
    {
        var description = $"Attack initiated with {unitCount} units";
        _ = Task.Run(() => LogGameEventAsync("attack", description));
        Log($"EVENT: {description}");
    }

    /// <summary>
    /// Log supply blocked event (only once per blocked period)
    /// </summary>
    private void LogSupplyBlockedEvent(int seconds)
    {
        // Only log if it's been at least 10 seconds since last event
        if ((DateTime.UtcNow - _lastSupplyBlockedEvent).TotalSeconds < 10) return;

        var description = $"Supply blocked for {seconds} seconds";
        _ = Task.Run(() => LogGameEventAsync("supply_blocked", description));
        _lastSupplyBlockedEvent = DateTime.UtcNow;
        Log($"EVENT: {description}");
    }



    public override void OnUnitMorph(Unit unit) { }
    public override void OnSendText(string text) { }
    public override void OnReceiveText(Player player, string text) { }
    public override void OnPlayerLeft(Player player) { }
    public override void OnNukeDetect(Position target) { }
    public override void OnUnitEvade(Unit unit) { }
    public override void OnUnitShow(Unit unit) { }
    public override void OnUnitHide(Unit unit) { }
    public override void OnUnitCreate(Unit unit) { }
    public override void OnUnitRenegade(Unit unit) { }
    public override void OnSaveGame(string gameName) { }
    public override void OnUnitDiscover(Unit unit) { }

    /// <summary>
    /// Hold defensive position near base — units attack-move to a choke point so they auto-engage intruders
    /// </summary>
    private void HoldDefensivePosition(List<Unit> military)
    {
        if (Game == null || _self == null) return;
        var baseLocation = _self.GetStartLocation();
        var defensePoint = new Position(baseLocation.X * 32 + 192, baseLocation.Y * 32 + 128);
        BotMode = $"Defending Base ({military.Count} units)";
        foreach (var unit in military)
        {
            if (unit.IsIdle())
                unit.Attack(defensePoint); // attack-move so they auto-engage any approaching threat
        }
    }

    /// <summary>
    /// Rally all units to a central point before unleashing a coordinated swarm attack
    /// </summary>
    private void ExecuteRallyPhase(List<Unit> military)
    {
        if (Game == null || _self == null) return;

        var baseLocation = _self.GetStartLocation();
        var rallyPoint = new Position(baseLocation.X * 32 + 128, baseLocation.Y * 32 + 128);

        int grouped = 0;
        foreach (var unit in military)
        {
            if (unit.GetPosition().GetDistance(rallyPoint) <= 200)
                grouped++;
            else
                unit.Move(rallyPoint);
        }

        // Aggressive uses a minimal rally window — troops attack the moment enough are grouped.
        double maxRallySeconds = CurrentStrategy == BotStrategy.Aggressive ? 2 : 7;
        bool rallyComplete = grouped >= (int)(military.Count * 0.8) ||
                             (DateTime.UtcNow - _rallyStartTime).TotalSeconds > maxRallySeconds;

        if (rallyComplete)
        {
            _rallyingForSwarm = false;
            _attackWaveNumber++;
            _currentWaveUnits = military.Count;
            _waveInProgress = true;
            _lastWaveTime = DateTime.UtcNow;
            _attackEventLogged = false;
            Log($"\ud83c\udf0a SWARM WAVE #{_attackWaveNumber} LAUNCHED! {_currentWaveUnits} units attacking as one!");
            LogAttackWaveEvent(_attackWaveNumber, _currentWaveUnits);
            AttackEnemy();
            BotMode = $"Swarm Wave #{_attackWaveNumber}";
        }
        else
        {
            BotMode = $"Rallying ({grouped}/{military.Count} grouped)";
        }
    }

    /// <summary>
    /// Build a gas refinery on the nearest vespene geyser
    /// </summary>
    private void BuildGasRefinery()
    {
        if (Game == null || _self == null) return;

        UnitType? refineryType = _race switch
        {
            Race.Terran => UnitType.Terran_Refinery,
            Race.Protoss => UnitType.Protoss_Assimilator,
            Race.Zerg => UnitType.Zerg_Extractor,
            _ => null
        };

        if (refineryType == null) return;

        var existing = _self.GetUnits().Any(u => u.GetUnitType() == refineryType.Value);
        if (existing) { _gasRefineryBuilt = true; return; }

        if (!CanAfford(refineryType.Value)) return;

        var basePos = new Position(_self.GetStartLocation().X * 32, _self.GetStartLocation().Y * 32);
        var geyser = Game.GetGeysers()
            .Where(g => g.GetResources() > 0)
            .OrderBy(g => g.GetPosition().GetDistance(basePos))
            .FirstOrDefault();

        if (geyser == null) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        builder.Build(refineryType.Value, geyser.GetTilePosition());
        _gasRefineryBuilt = true;
        Log($"Building {refineryType.Value} on vespene geyser");
    }

    /// <summary>
    /// Assign workers to gas — maintain 3 workers per refinery
    /// </summary>
    private void AssignWorkersToGas()
    {
        if (Game == null || _self == null) return;

        UnitType? refineryType = _race switch
        {
            Race.Terran => UnitType.Terran_Refinery,
            Race.Protoss => UnitType.Protoss_Assimilator,
            Race.Zerg => UnitType.Zerg_Extractor,
            _ => null
        };

        if (refineryType == null) return;

        var refineries = _self.GetUnits()
            .Where(u => u.GetUnitType() == refineryType.Value && u.IsCompleted())
            .ToList();

        if (refineries.Count == 0) return;

        var gasWorkers = _self.GetUnits().Count(u => u.GetUnitType().IsWorker() && u.IsGatheringGas());
        int desiredGasWorkers = Math.Min(refineries.Count * 3, WorkerCount / 3);

        if (gasWorkers < desiredGasWorkers && WorkerCount > 10)
        {
            var mineralWorker = _self.GetUnits()
                .FirstOrDefault(u => u.GetUnitType().IsWorker() && u.IsGatheringMinerals());
            if (mineralWorker != null)
                mineralWorker.Gather(refineries.First());
        }
    }

    /// <summary>
    /// Ensure the upgrade building (Forge / Engineering Bay / Evolution Chamber) is built
    /// </summary>
    private void EnsureUpgradeBuildingBuilt()
    {
        if (Game == null || _self == null) return;

        UnitType? upgradeBuilding = _race switch
        {
            Race.Protoss => UnitType.Protoss_Forge,
            Race.Terran => UnitType.Terran_Engineering_Bay,
            Race.Zerg => UnitType.Zerg_Evolution_Chamber,
            _ => null
        };

        if (upgradeBuilding == null) return;

        var hasBuilding = _self.GetUnits().Any(u => u.GetUnitType() == upgradeBuilding.Value);
        if (hasBuilding) return;

        if (!CanAfford(upgradeBuilding.Value)) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        var buildLocation = _self.GetStartLocation();
        TilePosition targetTile = _race == Race.Protoss
            ? BuildLocation.Get(Game, upgradeBuilding.Value, buildLocation, 64, 2)
            : Game.GetBuildLocation(upgradeBuilding.Value, buildLocation, 64, upgradeBuilding.Value.RequiresCreep());

        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(upgradeBuilding.Value, targetTile);
            Log($"Building {upgradeBuilding.Value} for tech upgrades");
        }
    }

    /// <summary>
    /// Build the race-specific tech lab: Terran Academy (Stimpack), others handled by advanced production
    /// </summary>
    private void BuildTechLab()
    {
        if (Game == null || _self == null || _academyBuilt) return;

        // Only Terran needs explicit Academy — Protoss/Zerg tech is covered by advanced production
        if (_race != Race.Terran) { _academyBuilt = true; return; }

        var hasAcademy = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Terran_Academy);
        if (hasAcademy) { _academyBuilt = true; return; }

        if (!CanAfford(UnitType.Terran_Academy)) return;

        var hasBarracks = _self.GetUnits()
            .Any(u => u.GetUnitType() == UnitType.Terran_Barracks && u.IsCompleted());
        if (!hasBarracks) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        var targetTile = Game.GetBuildLocation(UnitType.Terran_Academy, _self.GetStartLocation(), 64, false);
        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(UnitType.Terran_Academy, targetTile);
            _academyBuilt = true;
            Log("Building Terran_Academy \u2014 enables Stimpack and Combat Shield");
        }
    }

    /// <summary>
    /// Research Stim Packs from Academy for massive Marine combat boost
    /// </summary>
    private void ResearchTerranAbilities()
    {
        if (Game == null || _self == null) return;

        var academy = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Terran_Academy && u.IsCompleted());

        if (academy == null || academy.IsResearching() || academy.IsUpgrading()) return;

        if (Minerals >= 100 && Gas >= 100)
        {
            academy.Research(TechType.Stim_Packs);
            Log("\ud83d\udd2c Researching Stim_Packs \u2014 massive Marine combat boost!");
        }
    }

    /// <summary>
    /// Build multiple production buildings and defensive structures to spend minerals effectively
    /// </summary>
    private void ManageStrategicBuildings()
    {
        if (Game == null || _self == null) return;

        var productionType = GetProductionBuildingType();
        if (productionType != null)
        {
            int prodCount = _self.GetUnits()
                .Count(u => u.GetUnitType() == productionType.Value && u.IsCompleted());
            bool building = _self.GetUnits()
                .Any(u => u.GetUnitType() == productionType.Value && !u.IsCompleted());

            if (!building)
            {
                if (Minerals >= 400 && prodCount < 3)
                    BuildProductionBuilding();
                else if (Minerals >= 700 && prodCount < 5)
                    BuildProductionBuilding();
            }
        }

        // Terran: build up to 4 bunkers near base entrance for ruthless defense
        if (_race == Race.Terran && WorkerCount >= 12)
            BuildExtraBunker();
    }

    /// <summary>
    /// Build additional Terran bunkers near base for layered defense (up to 4 total)
    /// </summary>
    private void BuildExtraBunker()
    {
        if (Game == null || _self == null || _race != Race.Terran) return;

        if (!CanAfford(UnitType.Terran_Bunker)) return;

        var bunkerCount = _self.GetUnits().Count(u => u.GetUnitType() == UnitType.Terran_Bunker);
        var building = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Terran_Bunker && !u.IsCompleted());
        if (building || bunkerCount >= 4) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (builder == null) return;

        var targetTile = Game.GetBuildLocation(UnitType.Terran_Bunker, _self.GetStartLocation(), 20, false);
        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(UnitType.Terran_Bunker, targetTile);
            Log($"Building Bunker #{bunkerCount + 1} for base defense");
        }
    }

    private void TrackStrategyChange(BotStrategy newStrategy)
    {
        if (newStrategy != _lastStrategy)
        {
            if (!_strategyUsage.ContainsKey(newStrategy))
                _strategyUsage[newStrategy] = 0;
            _strategyUsage[newStrategy]++;
            _lastStrategy = newStrategy;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // PRO-STRATEGY TIER — Elite tech buildings, abilities, and combat micro
    // Based on real StarCraft Brood War pro play:
    //   Terran  — Marine/Medic bio + Siege Tanks + Spider Mines
    //   Protoss — Zealot/Dragoon + High Templar Psionic Storm + Singularity Charge
    //   Zerg    — Hydralisk/Lurker burrow + Mutalisk harass
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Active per-unit ability micro: siege tanks, Psionic Storm, Lurker burrow,
    /// Vulture spider mines, and injured-unit retreat. Runs every 4 frames.
    /// </summary>
    private void ManageCombatMicro()
    {
        if (Game == null || _self == null) return;
        if (_frameCount % 4 != 0) return; // throttle to avoid issuing too many commands per second

        foreach (var unit in _self.GetUnits())
        {
            var type = unit.GetUnitType();

            // ── Siege Tanks: siege up when enemies enter attack range ─────
            if (type == UnitType.Terran_Siege_Tank_Tank_Mode && !unit.IsMoving())
            {
                var nearEnemies = GetEnemiesNear(unit.GetPosition(), 9 * 32);
                if (nearEnemies.Count >= 1)
                    unit.Siege();
            }
            else if (type == UnitType.Terran_Siege_Tank_Siege_Mode)
            {
                // Unsiege and reposition when there are no targets in range
                var nearEnemies = GetEnemiesNear(unit.GetPosition(), 12 * 32);
                if (nearEnemies.Count == 0 && !_isUnderAttack)
                    unit.Unsiege();
            }

            // ── Protoss High Templar: cast Psionic Storm on enemy clusters ─
            else if (type == UnitType.Protoss_High_Templar && unit.GetEnergy() >= 75)
            {
                CastPsionicStorm(unit);
            }

            // ── Zerg Lurker: burrow when near enemies, unburrow to chase ──
            else if (type == UnitType.Zerg_Lurker && !unit.IsBurrowed() && !unit.IsMoving())
            {
                var nearEnemies = GetEnemiesNear(unit.GetPosition(), 7 * 32);
                if (nearEnemies.Count >= 1)
                    unit.Burrow();
            }
            else if (type == UnitType.Zerg_Lurker && unit.IsBurrowed())
            {
                var nearEnemies = GetEnemiesNear(unit.GetPosition(), 8 * 32);
                if (nearEnemies.Count == 0 && !_isUnderAttack)
                    unit.Unburrow();
            }

            // ── Vulture: lay spider mines at choke point when idle ────────
            else if (type == UnitType.Terran_Vulture && unit.IsIdle() &&
                     !_waveInProgress && !_isUnderAttack)
            {
                if (unit.GetSpiderMineCount() > 0)
                    unit.UseTech(TechType.Spider_Mines, unit.GetPosition());
            }

            // ── Wraith: Cloak when engaging enemies for invisible air strikes
            else if (type == UnitType.Terran_Wraith &&
                     _self.HasResearched(TechType.Cloaking_Field) && unit.GetEnergy() >= 25)
            {
                var nearEnemies = GetEnemiesNear(unit.GetPosition(), 8 * 32);
                if (nearEnemies.Count >= 1)
                    unit.UseTech(TechType.Cloaking_Field);
            }

            // ── Dark Templar: attack closest enemy (permanently cloaked)
            else if (type == UnitType.Protoss_Dark_Templar && unit.IsIdle())
            {
                var nearEnemies = GetEnemiesNear(unit.GetPosition(), 10 * 32);
                if (nearEnemies.Count > 0)
                {
                    var closest = nearEnemies.OrderBy(e => unit.GetPosition().GetDistance(e.GetPosition())).First();
                    unit.Attack(closest);
                }
            }

            // ── Injured unit micro: pull back units below 20% HP ──────────
            if (type.CanAttack() && !type.IsBuilding() && !type.IsWorker() &&
                unit.GetHitPoints() < type.MaxHitPoints() * 0.2 && !_isUnderAttack && !unit.IsMoving())
            {
                var basePos = new Position(_self.GetStartLocation().X * 32, _self.GetStartLocation().Y * 32);
                unit.Move(basePos);
            }
        }

        // ── Zerg: morph idle Hydralisks into Lurkers once aspect researched ─
        if (_race == Race.Zerg)
            MorphHydrasToLurkers();
    }

    /// <summary>
    /// Find the largest cluster of enemy units within storm range and cast Psionic Storm on it.
    /// Only fires when 3+ enemies are in the splash radius (cost-effective threshold).
    /// </summary>
    private void CastPsionicStorm(Unit templar)
    {
        if (Game == null || _self == null) return;

        var allEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) && !u.GetUnitType().IsBuilding())
            .ToList();

        Position? bestTarget = null;
        int bestCount = 0;

        foreach (var enemy in allEnemies)
        {
            if (templar.GetDistance(enemy) > 9 * 32) continue; // cast range

            // Count enemies within storm splash radius (~1.5 tiles)
            int count = allEnemies.Count(e => e.GetPosition().GetDistance(enemy.GetPosition()) < 48);
            if (count > bestCount)
            {
                bestCount = count;
                bestTarget = enemy.GetPosition();
            }
        }

        if (bestTarget.HasValue && bestCount >= 3)
        {
            templar.UseTech(TechType.Psionic_Storm, bestTarget.Value);
            Log($"⚡ Psionic Storm on {bestCount} enemies at {bestTarget}!");
        }
    }

    /// <summary>
    /// Morph idle Hydralisks into Lurkers once Lurker Aspect is researched.
    /// Keeps a 50/50 Hydra/Lurker split — Lurkers for terrain control, Hydras for mobile ranged fire.
    /// </summary>
    private void MorphHydrasToLurkers()
    {
        if (Game == null || _self == null) return;
        if (!_self.HasResearched(TechType.Lurker_Aspect)) return;
        _lurkerAspectResearched = true;

        var lurkerCount = _self.GetUnits().Count(u => u.GetUnitType() == UnitType.Zerg_Lurker);
        var idleHydras = _self.GetUnits()
            .Where(u => u.GetUnitType() == UnitType.Zerg_Hydralisk && u.IsCompleted() && u.IsIdle())
            .ToList();

        // Morph one at a time, targeting a 50/50 split, only when not under attack
        if (!_isUnderAttack && idleHydras.Count >= 2 &&
            lurkerCount < idleHydras.Count &&
            CanAfford(UnitType.Zerg_Lurker))
        {
            idleHydras[0].Morph(UnitType.Zerg_Lurker);
            Log($"Morphing Hydralisk → Lurker (Lurkers: {lurkerCount + 1})");
        }
    }

    /// <summary>
    /// Returns all enemy mobile units within the given pixel range of a position.
    /// </summary>
    private List<Unit> GetEnemiesNear(Position position, int pixelRange)
    {
        if (Game == null || _self == null) return new List<Unit>();
        return Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       !u.GetUnitType().IsBuilding() &&
                       u.GetPosition().GetDistance(position) < pixelRange)
            .ToList();
    }

    /// <summary>
    /// Returns the first idle or mineral-gathering worker, used by elite tech build methods.
    /// </summary>
    private Unit? GetIdleWorker()
    {
        return _self?.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();
    }

    // ── Elite tech buildings ─────────────────────────────────────────────

    /// <summary>
    /// Builds the race-specific tier-2 tech buildings that unlock game-changing units and abilities.
    /// </summary>
    private void BuildEliteTechBuildings()
    {
        if (Game == null || _self == null) return;

        switch (_race)
        {
            case Race.Protoss: BuildProtossEliteTech(); break;
            case Race.Terran:  BuildTerranEliteTech();  break;
            case Race.Zerg:    BuildZergEliteTech();    break;
        }
    }

    private void BuildProtossEliteTech()
    {
        if (Game == null || _self == null) return;

        // Step 1: Citadel of Adun — enables Zealot leg speed (prerequisite for Templar Archives)
        bool hasCyberCore = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Cybernetics_Core && u.IsCompleted());
        if (!hasCyberCore) return;

        bool hasCitadel = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Citadel_of_Adun);
        if (!hasCitadel && CanAfford(UnitType.Protoss_Citadel_of_Adun))
        {
            var builder = GetIdleWorker();
            if (builder != null)
            {
                var tile = BuildLocation.Get(Game, UnitType.Protoss_Citadel_of_Adun, _self.GetStartLocation(), 64, 2);
                if (tile != null && tile.IsValid(Game))
                {
                    builder.Build(UnitType.Protoss_Citadel_of_Adun, tile);
                    Log("Building Citadel of Adun — enables Zealot leg speed + path to Templar Archives!");
                }
            }
            return;
        }

        // Step 2: Templar Archives — enables High Templar (Psionic Storm, 100 AOE damage)
        bool citadelDone = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Citadel_of_Adun && u.IsCompleted());
        if (!citadelDone) return;

        if (!_templarArchivesBuilt && !_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Templar_Archives) &&
            CanAfford(UnitType.Protoss_Templar_Archives))
        {
            var builder = GetIdleWorker();
            if (builder != null)
            {
                var tile = BuildLocation.Get(Game, UnitType.Protoss_Templar_Archives, _self.GetStartLocation(), 64, 2);
                if (tile != null && tile.IsValid(Game))
                {
                    builder.Build(UnitType.Protoss_Templar_Archives, tile);
                    _templarArchivesBuilt = true;
                    Log("Building Templar Archives — High Templars and Psionic Storm unlocked!");
                }
            }
        }
        else if (_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Templar_Archives))
        {
            _templarArchivesBuilt = true;
        }
    }

    private void BuildTerranEliteTech()
    {
        if (Game == null || _self == null) return;

        // Machine Shop add-on on Factory — enables Siege Tanks and Siege Mode research
        var factory = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Terran_Factory &&
                                 u.IsCompleted() && !u.IsConstructing());
        if (factory == null) return;

        bool hasMachineShop = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Terran_Machine_Shop);
        if (hasMachineShop)
        {
            _machineShopBuilt = true;
            return;
        }

        if (!_machineShopBuilt && Minerals >= 50 && Gas >= 50)
        {
            factory.BuildAddon(UnitType.Terran_Machine_Shop);
            _machineShopBuilt = true;
            Log("Building Machine Shop on Factory — Siege Tanks and Siege Mode now available!");
        }
    }

    private void BuildZergEliteTech()
    {
        if (Game == null || _self == null) return;

        // Research Lurker Aspect at Hydralisk Den — morphs Hydralisks into burrowed Lurkers
        if (_lurkerAspectResearched) return;
        if (_self.HasResearched(TechType.Lurker_Aspect)) { _lurkerAspectResearched = true; return; }

        var hydraDen = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Zerg_Hydralisk_Den && u.IsCompleted() && !u.IsResearching());

        if (hydraDen != null && Minerals >= 200 && Gas >= 150)
        {
            hydraDen.Research(TechType.Lurker_Aspect);
            _lurkerAspectResearched = true;
            Log("Researching Lurker Aspect — Hydralisks can now morph into devastating burrowed Lurkers!");
        }
    }

    // ── Ability research ─────────────────────────────────────────────────

    /// <summary>
    /// Research race-specific combat abilities that separate pro play from baseline:
    ///   Protoss — Singularity Charge (Dragoon range ×2), Leg Enhancements (Zealot speed), Psionic Storm
    ///   Terran  — Tank Siege Mode (70 splash damage fortress)
    /// </summary>
    private void ResearchAbilities()
    {
        if (Game == null || _self == null) return;

        if (_race == Race.Protoss)
        {
            // Singularity Charge: doubles Dragoon attack range — the single biggest Protoss DPS upgrade
            var cyberCore = _self.GetUnits()
                .FirstOrDefault(u => u.GetUnitType() == UnitType.Protoss_Cybernetics_Core &&
                                     u.IsCompleted() && !u.IsUpgrading() && !u.IsResearching());
            if (cyberCore != null && _self.GetUpgradeLevel(UpgradeType.Singularity_Charge) == 0 &&
                Minerals >= 150 && Gas >= 150)
            {
                cyberCore.Upgrade(UpgradeType.Singularity_Charge);
                Log("🎯 Researching Singularity Charge — Dragoon range doubled (the #1 Protoss upgrade)!");
            }

            // Leg Enhancements: Zealots run at full speed — essential for closing distance on ranged units
            var citadel = _self.GetUnits()
                .FirstOrDefault(u => u.GetUnitType() == UnitType.Protoss_Citadel_of_Adun &&
                                     u.IsCompleted() && !u.IsUpgrading() && !u.IsResearching());
            if (citadel != null && _self.GetUpgradeLevel(UpgradeType.Leg_Enhancements) == 0 &&
                Minerals >= 150 && Gas >= 150)
            {
                citadel.Upgrade(UpgradeType.Leg_Enhancements);
                Log("⚡ Researching Leg Enhancements — Zealots now close the gap instantly!");
            }

            // Psionic Storm: 112 total damage to all units in the area — one cast can wipe a bio army
            if (!_psiStormResearched)
            {
                var archives = _self.GetUnits()
                    .FirstOrDefault(u => u.GetUnitType() == UnitType.Protoss_Templar_Archives &&
                                         u.IsCompleted() && !u.IsResearching());
                if (archives != null && Minerals >= 200 && Gas >= 200)
                {
                    archives.Research(TechType.Psionic_Storm);
                    _psiStormResearched = true;
                    Log("⚡ Researching Psionic Storm — instant army-wipe ability unlocked!");
                }
                else if (_self.HasResearched(TechType.Psionic_Storm))
                {
                    _psiStormResearched = true;
                }
            }
        }
        else if (_race == Race.Terran)
        {
            // Tank Siege Mode: transforms tanks into 70-splash-damage stationary artillery
            if (!_siegeModeResearched)
            {
                var machineShop = _self.GetUnits()
                    .FirstOrDefault(u => u.GetUnitType() == UnitType.Terran_Machine_Shop &&
                                         u.IsCompleted() && !u.IsResearching());
                if (machineShop != null && !_self.HasResearched(TechType.Tank_Siege_Mode) &&
                    Minerals >= 150 && Gas >= 150)
                {
                    machineShop.Research(TechType.Tank_Siege_Mode);
                    _siegeModeResearched = true;
                    Log("🚀 Researching Tank Siege Mode — Siege Tanks become unstoppable fortresses!");
                }
                else if (_self.HasResearched(TechType.Tank_Siege_Mode))
                {
                    _siegeModeResearched = true;
                }
            }
        }
    }

    /// <summary>
    /// Build air production buildings and manage air units for bombing runs.
    /// Air units bomb enemies while ground forces recover after a defeated wave.
    /// </summary>
    private void ManageAirForce()
    {
        if (Game == null || _self == null) return;

        // Don't invest in air until we have a solid ground force
        if (MilitaryCount < 8 && !_airBombingActive) return;

        // Build air production building once we have enough military and minerals
        if (!_airProductionBuilt && Minerals >= 150)
        {
            BuildAirProductionBuilding();
            return;
        }

        // Train air units if we have the production facility
        if (_airProductionBuilt && Minerals >= 100)
            TrainAirUnits();

        // Launch bombing when ground forces are retreating after a failed wave
        if (_retreating || _wavesFailed > 0)
        {
            var airUnits = GetAirMilitaryUnits();
            if (airUnits.Count >= 2)
                LaunchAirBombing(airUnits);
        }
    }

    /// <summary>
    /// Build the race-appropriate air production structure
    /// </summary>
    private void BuildAirProductionBuilding()
    {
        if (Game == null || _self == null) return;

        var airBuildingType = GetAirProductionBuildingType();
        if (airBuildingType == null) return;

        // Check prerequisites per race
        if (_race == Race.Protoss)
        {
            var hasCyberCore = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Protoss_Cybernetics_Core && u.IsCompleted());
            if (!hasCyberCore) return;
        }
        else if (_race == Race.Terran)
        {
            var hasBarracks = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Terran_Barracks && u.IsCompleted());
            if (!hasBarracks) return;
        }
        else if (_race == Race.Zerg)
        {
            // Spire requires a Lair (Hatchery upgrade)
            var hasLair = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Zerg_Lair && u.IsCompleted());
            if (!hasLair) return;
        }

        // Already building or built
        if (_self.GetUnits().Any(u => u.GetUnitType() == airBuildingType.Value))
        {
            _airProductionBuilt = true;
            return;
        }

        if (!CanAfford(airBuildingType.Value)) return;

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();
        if (builder == null) return;

        var buildLocation = _self.GetStartLocation();
        TilePosition targetTile = _race == Race.Protoss
            ? BuildLocation.Get(Game, airBuildingType.Value, buildLocation, 64, 2)
            : Game.GetBuildLocation(airBuildingType.Value, buildLocation, 64,
                airBuildingType.Value.RequiresCreep());

        if (targetTile != null && targetTile.IsValid(Game))
        {
            builder.Build(airBuildingType.Value, targetTile);
            _airProductionBuilt = true;
            Log($"Building air production: {airBuildingType.Value} — air bombing capability unlocked!");
        }
    }

    /// <summary>
    /// Train air combat units from available air production buildings
    /// </summary>
    private void TrainAirUnits()
    {
        if (Game == null || _self == null) return;

        var airBuildingType = GetAirProductionBuildingType();
        if (airBuildingType == null) return;

        var airBuildings = _self.GetUnits()
            .Where(u => u.GetUnitType() == airBuildingType.Value && u.IsCompleted())
            .ToList();
        if (airBuildings.Count == 0) return;

        var airUnitType = GetAirUnitType();
        if (airUnitType == null) return;

        // For Zerg, train from Larvae
        if (_race == Race.Zerg)
        {
            var larvae = _self.GetUnits()
                .Where(u => u.GetUnitType() == UnitType.Zerg_Larva)
                .ToList();
            foreach (var larva in larvae)
            {
                if (CanAfford(airUnitType.Value))
                {
                    larva.Morph(airUnitType.Value);
                    _airUnitsCreated++;
                    Log($"Morphing {airUnitType.Value} (Air units: {_airUnitsCreated})");
                    break; // one at a time
                }
            }
            return;
        }

        foreach (var building in airBuildings)
        {
            if (!building.IsTraining() && CanAfford(airUnitType.Value))
            {
                building.Train(airUnitType.Value);
                _airUnitsCreated++;
                Log($"Training {airUnitType.Value} (Air units: {_airUnitsCreated})");
            }
        }
    }

    /// <summary>
    /// Send all air units on a bombing run against the enemy base or visible enemies
    /// </summary>
    private void LaunchAirBombing(List<Unit> airUnits)
    {
        if (Game == null || _self == null || airUnits.Count == 0) return;

        _airBombingActive = true;
        BotMode = "Air Bombing Run";

        // Target visible enemy structures first (high-value targets)
        var visibleEnemyStructures = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) && u.GetUnitType().IsBuilding() && u.IsVisible())
            .OrderBy(u => u.GetUnitType().IsResourceDepot() ? 0 : u.GetUnitType().CanProduce() ? 1 : 2)
            .ToList();

        if (visibleEnemyStructures.Count > 0)
        {
            var bombTarget = visibleEnemyStructures.First();
            Log($"Air bombing: {airUnits.Count} units targeting {bombTarget.GetUnitType()} at {bombTarget.GetPosition()}!");
            foreach (var unit in airUnits)
                unit.Attack(bombTarget);
            return;
        }

        // Fall back to known or predicted enemy base
        TilePosition? targetLocation = EnemyBaseLocation;
        if (!targetLocation.HasValue)
        {
            var enemyStart = Game.GetStartLocations()
                .Where(loc => loc != _self.GetStartLocation())
                .OrderBy(loc => loc.GetDistance(_self.GetStartLocation()))
                .FirstOrDefault();
            if (enemyStart.IsValid(Game))
                targetLocation = enemyStart;
        }

        if (!targetLocation.HasValue) return;

        var position = new Position(targetLocation.Value.X * 32, targetLocation.Value.Y * 32);
        Log($"Air bombing: {airUnits.Count} air units attack-moving to enemy base at {position}!");
        foreach (var unit in airUnits)
            unit.Attack(position);
    }

    /// <summary>
    /// Return all currently alive air military units
    /// </summary>
    private List<Unit> GetAirMilitaryUnits()
    {
        if (Game == null || _self == null) return new List<Unit>();
        var airUnitType = GetAirUnitType();
        if (airUnitType == null) return new List<Unit>();
        return _self.GetUnits()
            .Where(u => u.GetUnitType() == airUnitType.Value)
            .ToList();
    }

    private UnitType? GetAirProductionBuildingType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Stargate,
            Race.Terran => UnitType.Terran_Starport,
            Race.Zerg => UnitType.Zerg_Spire,
            _ => null
        };
    }

    private UnitType? GetAirUnitType()
    {
        return _race switch
        {
            Race.Protoss => UnitType.Protoss_Scout,
            Race.Terran => UnitType.Terran_Wraith,
            Race.Zerg => UnitType.Zerg_Mutalisk,
            _ => null
        };
    }

    /// <summary>
    /// Actively spend accumulated gas on advanced tech, upgrades, and cloaking.
    /// Prevents gas from stacking up to 1500+ unused.
    /// </summary>
    private void ManageGasSpending()
    {
        if (Game == null || _self == null) return;
        if (Gas < 200) return;

        // Build a second advanced production building for more gas-heavy units
        if (Gas > 300 && Minerals > 150)
        {
            var advType = GetAdvancedProductionBuildingType();
            if (advType != null)
            {
                int count = _self.GetUnits().Count(u => u.GetUnitType() == advType.Value);
                bool building = _self.GetUnits().Any(u => u.GetUnitType() == advType.Value && !u.IsCompleted());
                if (count < 2 && !building && CanAfford(advType.Value))
                {
                    var builder = GetIdleWorker();
                    if (builder != null)
                    {
                        var loc = _self.GetStartLocation();
                        var tile = _race == Race.Protoss
                            ? BuildLocation.Get(Game, advType.Value, loc, 64, 2)
                            : Game.GetBuildLocation(advType.Value, loc, 64, advType.Value.RequiresCreep());
                        if (tile != null && tile.IsValid(Game))
                        {
                            builder.Build(advType.Value, tile);
                            Log($"Building extra {advType.Value} (gas dump)");
                        }
                    }
                }
            }
        }

        // Race-specific gas tech spending
        if (_race == Race.Terran)
            ManageTerranGasTech();
        else if (_race == Race.Protoss)
            ManageProtossGasTech();
        else if (_race == Race.Zerg)
            ManageZergGasTech();

        // Build extra air units when gas is very high
        if (Gas > 500 && _airProductionBuilt)
            TrainAirUnits();
    }

    private void ManageTerranGasTech()
    {
        if (Game == null || _self == null) return;

        // Build Armory for vehicle weapon/armor upgrades
        var armory = _self.GetUnits().FirstOrDefault(u => u.GetUnitType() == UnitType.Terran_Armory && u.IsCompleted());
        if (armory == null && !_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Terran_Armory) &&
            Minerals >= 100 && Gas >= 50)
        {
            var builder = GetIdleWorker();
            if (builder != null)
            {
                var tile = Game.GetBuildLocation(UnitType.Terran_Armory, _self.GetStartLocation(), 64, false);
                if (tile != null && tile.IsValid(Game))
                {
                    builder.Build(UnitType.Terran_Armory, tile);
                    Log("Building Armory for vehicle upgrades (gas dump)");
                }
            }
        }
        else if (armory != null && !armory.IsUpgrading())
        {
            if (_self.GetUpgradeLevel(UpgradeType.Terran_Vehicle_Weapons) < 3)
                armory.Upgrade(UpgradeType.Terran_Vehicle_Weapons);
            else if (_self.GetUpgradeLevel(UpgradeType.Terran_Vehicle_Plating) < 3)
                armory.Upgrade(UpgradeType.Terran_Vehicle_Plating);
        }

        // Build Control Tower add-on on Starport for Wraith Cloaking Field
        var starport = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Terran_Starport && u.IsCompleted() && !u.IsConstructing());
        bool hasControlTower = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Terran_Control_Tower);
        if (starport != null && !hasControlTower && Minerals >= 50 && Gas >= 50)
        {
            starport.BuildAddon(UnitType.Terran_Control_Tower);
            Log("Building Control Tower for Wraith Cloaking Field!");
        }

        // Research Cloaking Field at Control Tower
        var controlTower = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Terran_Control_Tower && u.IsCompleted() && !u.IsResearching());
        if (controlTower != null && !_self.HasResearched(TechType.Cloaking_Field) &&
            Minerals >= 150 && Gas >= 150)
        {
            controlTower.Research(TechType.Cloaking_Field);
            Log("Researching Cloaking Field â€” Wraiths become invisible!");
        }
    }

    private void ManageProtossGasTech()
    {
        if (Game == null || _self == null) return;

        // Shield upgrades at Forge (uses gas)
        var forge = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Protoss_Forge && u.IsCompleted() && !u.IsUpgrading());
        if (forge != null && _self.GetUpgradeLevel(UpgradeType.Protoss_Plasma_Shields) < 3)
            forge.Upgrade(UpgradeType.Protoss_Plasma_Shields);

        // Build Robotics Facility for Observers (invisible detector)
        bool hasRoboFacility = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Robotics_Facility && u.IsCompleted());
        if (!hasRoboFacility && !_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Robotics_Facility) &&
            Minerals >= 200 && Gas >= 200)
        {
            var builder = GetIdleWorker();
            if (builder != null)
            {
                var tile = BuildLocation.Get(Game, UnitType.Protoss_Robotics_Facility, _self.GetStartLocation(), 64, 2);
                if (tile != null && tile.IsValid(Game))
                {
                    builder.Build(UnitType.Protoss_Robotics_Facility, tile);
                    Log("Building Robotics Facility â€” path to Observers and Reavers!");
                }
            }
        }

        // Build Observatory for Observer detection
        bool hasObservatory = _self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Observatory);
        if (hasRoboFacility && !hasObservatory &&
            !_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Observatory) &&
            Minerals >= 50 && Gas >= 100)
        {
            var builder = GetIdleWorker();
            if (builder != null)
            {
                var tile = BuildLocation.Get(Game, UnitType.Protoss_Observatory, _self.GetStartLocation(), 64, 2);
                if (tile != null && tile.IsValid(Game))
                {
                    builder.Build(UnitType.Protoss_Observatory, tile);
                    Log("Building Observatory â€” Observers (invisible detectors) unlocked!");
                }
            }
        }

        // Train Observers from Robotics Facility
        if (_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Protoss_Observatory && u.IsCompleted()))
        {
            var roboFacility = _self.GetUnits()
                .FirstOrDefault(u => u.GetUnitType() == UnitType.Protoss_Robotics_Facility && u.IsCompleted() && !u.IsTraining());
            var observerCount = _self.GetUnits().Count(u => u.GetUnitType() == UnitType.Protoss_Observer);
            if (roboFacility != null && observerCount < 2 && CanAfford(UnitType.Protoss_Observer))
            {
                roboFacility.Train(UnitType.Protoss_Observer);
                Log($"Training Observer #{observerCount + 1} â€” invisible flying detector!");
            }
        }
    }

    private void ManageZergGasTech()
    {
        if (Game == null || _self == null) return;

        // Missile attack upgrades at Evolution Chamber (for Hydralisks)
        var evoChamber = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == UnitType.Zerg_Evolution_Chamber && u.IsCompleted() && !u.IsUpgrading());
        if (evoChamber != null && _self.GetUpgradeLevel(UpgradeType.Zerg_Missile_Attacks) < 3)
            evoChamber.Upgrade(UpgradeType.Zerg_Missile_Attacks);

        // Upgrade Hatchery to Lair for Spire access (Mutalisks)
        if (!_self.GetUnits().Any(u => u.GetUnitType() == UnitType.Zerg_Lair || u.GetUnitType() == UnitType.Zerg_Hive))
        {
            var hatchery = _self.GetUnits()
                .FirstOrDefault(u => u.GetUnitType() == UnitType.Zerg_Hatchery && u.IsCompleted());
            if (hatchery != null && Minerals >= 150 && Gas >= 100)
            {
                hatchery.Morph(UnitType.Zerg_Lair);
                Log("Morphing Hatchery to Lair â€” unlocks Spire for Mutalisks!");
            }
        }
    }}
