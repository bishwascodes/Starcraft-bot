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

    private Player? _self;
    private Race _race = Race.Unknown;
    private int _frameCount = 0;
    private int _militaryUnitsCreated = 0;
    private bool _isUnderAttack = false;
    private int _productionBuildingsBuilt = 0;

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
        Log($"Final Stats - Workers: {WorkerCount}, Military: {MilitaryCount}, Military Created: {_militaryUnitsCreated}");
        Log($"Enhancements - Expanded: {_hasExpanded}, Upgrades: {_upgradesResearched}, Defenses: {_defensiveBuildingsBuilt}");

        // Capture final stats BEFORE resetting (to avoid race condition)
        var finalWorkerCount = WorkerCount;
        var finalMilitaryCount = MilitaryCount;
        var finalMinerals = Minerals;
        var finalGas = Gas;
        var finalExpanded = _hasExpanded;
        var finalUpgrades = _upgradesResearched;
        var finalMilitaryCreated = _militaryUnitsCreated;
        var matchId = _currentMatchId;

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
                        TotalMilitaryCreated = finalMilitaryCreated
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

        // Execute AI logic with priority
        ManageEconomy();
        ManageExpansion();
        ManageUpgrades();
        ManageDefensiveStructures();
        ManageArmy();
        ManageMilitary(); // Control military units
        ExecuteCommand();

        // Display info on screen
        Game.DrawTextScreen(100, 100, $"Mode: {BotMode}");
        Game.DrawTextScreen(100, 120, $"Workers: {WorkerCount} | Military: {MilitaryCount}");
        Game.DrawTextScreen(100, 140, $"Minerals: {Minerals} | Supply: {SupplyUsed}/{SupplyTotal}");
        Game.DrawTextScreen(100, 160, $"Under Attack: {(_isUnderAttack ? "YES!" : "No")}");
        Game.DrawTextScreen(100, 180, $"Expansions: {(_hasExpanded ? "1" : "0")} | Upgrades: {_upgradesResearched} | Defense: {_defensiveBuildingsBuilt}");
        Game.DrawTextScreen(100, 200, $"Strategy: {CurrentStrategy} | Scout: {(ScoutSent ? "Sent" : "No")} | Enemy Found: {(EnemyLocationDiscovered ? "YES" : "No")}");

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

        Minerals = _self.Minerals();
        Gas = _self.Gas();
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

        // Detect enemy combat units near base (within 25 tiles)
        var nearbyEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       !u.GetUnitType().IsBuilding() &&
                       u.GetPosition().GetDistance(basePosition) < 25 * 32)
            .ToList();

        var wasUnderAttack = _isUnderAttack;
        _isUnderAttack = nearbyEnemies.Count > 0;

        if (_isUnderAttack && !wasUnderAttack)
        {
            Log($"UNDER ATTACK! {nearbyEnemies.Count} enemy units near base!");
            AggressiveDefense();
        }
        else if (_isUnderAttack && _frameCount % 12 == 0)
        {
            // Re-evaluate targets every 12 frames (~0.5s) while under attack
            AggressiveDefense();
        }
        else if (!_isUnderAttack && wasUnderAttack)
        {
            Log($"Threat eliminated! Base secured.");
            _attackEventLogged = false; // allow logging next attack wave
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

        // IMPROVED: Get to 15 workers quickly, then focus on army with occasional worker production
        int workerTarget = CurrentStrategy switch
        {
            BotStrategy.Aggressive => 15, // Get 15 then army focus
            BotStrategy.Economic => 30,   // Economic still builds more
            BotStrategy.Defensive => 18,  // Defense builds slightly more
            _ => 15 // Balanced: 15 workers then army focus!
        };

        // Build workers up to 15, then only build if we have excess minerals (400+)
        bool shouldBuildWorker = WorkerCount < workerTarget || 
                                (WorkerCount < 24 && Minerals >= 400 && MilitaryCount >= 10);

        if (shouldBuildWorker)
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

        // IMPROVED: Auto-assign workers to gas when we have 12+ workers
        if (WorkerCount >= 12)
        {
            AssignWorkersToGas();
        }

        // Improved supply management - Build ahead of time
        if (SupplyTotal < 200)
        {
            // Build supply if within 4 supply of max OR at 75% capacity
            // More aggressive to prevent supply blocks
            bool needsSupply = (SupplyTotal - SupplyUsed <= 4) || 
                              (SupplyUsed >= SupplyTotal * 0.75) ||
                              (SupplyUsed >= SupplyTotal && SupplyTotal < 200);

            if (needsSupply)
            {
                BuildSupply();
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

        // IMPROVED: Build first production building after 8 workers (earlier start!)
        if (productionBuildings.Count == 0 && WorkerCount >= 8)
        {
            if (_frameCount % 120 == 0)
            {
                Log($"Building first production building...");
            }
            BuildProductionBuilding();
            return;
        }

        // IMPROVED: Build multiple production buildings aggressively (3-5 total)
        int productionTarget = CurrentStrategy switch
        {
            BotStrategy.Aggressive => 5, // Aggressive builds 5 production
            BotStrategy.Economic => 3,   // Economic builds 3
            BotStrategy.Defensive => 4,  // Defensive builds 4
            _ => 4 // Balanced: 4 production buildings
        };

        // Build second production when we have first + 6 military OR 200 minerals
        if (productionBuildings.Count == 1 && (MilitaryCount >= 6 || Minerals >= 200))
        {
            Log($"Building second production building!");
            BuildProductionBuilding();
        }
        // Build third production when we have 10+ military
        else if (productionBuildings.Count == 2 && MilitaryCount >= 10 && Minerals >= 150)
        {
            Log($"Building third production building for massive army!");
            BuildProductionBuilding();
        }
        // Build fourth and fifth based on target
        else if (productionBuildings.Count < productionTarget && MilitaryCount >= 12 && Minerals >= 200)
        {
            Log($"Building production #{productionBuildings.Count + 1} (Target: {productionTarget})");
            BuildProductionBuilding();
        }

        // Build advanced production building for unit diversity
        if (!_advancedProductionBuilt && MilitaryCount >= 6 && Minerals >= 150)
        {
            BuildAdvancedProductionBuilding();
        }

        // IMPROVED: Continuous military production - never stop until 40+ units!
        int militaryTarget = 40; // Always build to 40+ for powerhouse army

        // Train military units AGGRESSIVELY from ALL production buildings
        if (MilitaryCount < militaryTarget || Minerals >= 300)
        {
            foreach (var building in productionBuildings)
            {
                if (!building.IsTraining())
                {
                    var militaryType = GetMilitaryUnitToBuild(building);
                    if (militaryType != null && CanAfford(militaryType.Value))
                    {
                        building.Train(militaryType.Value);
                        BotMode = "Building Army";
                        if (_frameCount % 60 == 0) // Log less frequently
                        {
                            Log($"Training {militaryType.Value} - Army size: {MilitaryCount + 1}");
                        }
                    }
                }
            }
        }

        // Update bot mode based on military strength
        if (MilitaryCount >= 20)
        {
            BotMode = "POWERHOUSE - Ready to Dominate";
            if (MilitaryCount == 20)
            {
                Log($"★★★ POWERHOUSE ACHIEVED: 20 military units! Total created: {_militaryUnitsCreated} ★★★");
            }
        }
        else if (MilitaryCount >= 15)
        {
            BotMode = "Strong Army - Building Power";
            if (MilitaryCount == 15)
            {
                Log($"MILESTONE: 15 military units! Total created: {_militaryUnitsCreated}");
            }
        }
    }

    private void ManageMilitary()
    {
        if (Game == null || _self == null) return;

        // Don't interfere when counter-attack is handling things
        if (_isUnderAttack) return;

        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        if (military.Count == 0) return;

        var baseLocation = _self.GetStartLocation();
        var mapWidth = Game.MapWidth() * 32;
        var mapHeight = Game.MapHeight() * 32;
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        // Determine attack threshold based on strategy
        int attackThreshold = CurrentStrategy switch
        {
            BotStrategy.Aggressive => 12,
            BotStrategy.Economic => 20,
            BotStrategy.Defensive => 20,
            _ => 16 // Balanced
        };

        // ATTACK WAVE: send attack when we have enough units
        if (MilitaryCount >= attackThreshold)
        {
            // Send a wave periodically (every ~20 seconds) or on POWERHOUSE threshold
            if (_frameCount % 480 == 0 || (MilitaryCount >= 20 && !HasSentAttack))
            {
                Log($"Launching attack wave: {MilitaryCount} units (threshold: {attackThreshold})");
                _attackEventLogged = false; // allow re-logging
                AttackEnemy();
                return; // AttackEnemy directs all units, don't override below
            }
        }

        // REINFORCEMENTS: If we already sent an attack, send any idle units as reinforcements
        if (HasSentAttack)
        {
            foreach (var unit in military)
            {
                if (unit.IsIdle())
                {
                    // Send idle reinforcements toward the enemy base
                    Position reinforceTarget;
                    if (EnemyLocationDiscovered && EnemyBaseLocation != null)
                    {
                        reinforceTarget = new Position(EnemyBaseLocation.Value.X * 32, EnemyBaseLocation.Value.Y * 32);
                    }
                    else
                    {
                        var enemyStart = Game.GetStartLocations()
                            .FirstOrDefault(loc => loc != baseLocation);
                        if (enemyStart == default) continue;
                        reinforceTarget = new Position(enemyStart.X * 32, enemyStart.Y * 32);
                    }
                    unit.Attack(reinforceTarget);
                }
            }
            BotMode = "Reinforcing Attack";
            return;
        }

        // PRE-ATTACK: Rally idle units near base (attack-move so they fight anything they see)
        var rallyPoint = new Position(
            Math.Clamp(baseLocation.X * 32 + 192, 0, mapWidth - 1),
            Math.Clamp(baseLocation.Y * 32 + 192, 0, mapHeight - 1));

        foreach (var unit in military)
        {
            if (unit.IsIdle())
            {
                unit.Attack(rallyPoint);
            }
        }

        // Update mode display
        if (MilitaryCount >= 20)
            BotMode = "POWERHOUSE";
        else if (MilitaryCount >= attackThreshold)
            BotMode = "Ready to Attack";
        else
            BotMode = $"Building Army ({MilitaryCount}/{attackThreshold})";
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
                
            case "all_in":
                Log($"ALL_IN command received! Sending EVERYTHING!");
                AllInAttack();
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

            case "counter_attack":
                Log($"COUNTER_ATTACK command! All units engage nearby enemies!");
                AggressiveDefense();
                break;

            case "retreat":
                Log($"RETREAT command! Pulling all units back to base!");
                RetreatToBase();
                break;

            case "reinforce":
                Log($"REINFORCE command! Sending idle units to support attack!");
                ReinforceAttack();
                break;

            case "rally":
                Log($"RALLY command! Grouping all units at rally point!");
                RallyUnits();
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

    private void BuildSupply()
    {
        if (Game == null || _self == null) return;

        var supplyType = GetSupplyType();
        if (supplyType == null) return;

        // Allow up to 2 supply buildings under construction at the same time
        var supplyBeingBuilt = _self.GetUnits()
            .Count(u => u.GetUnitType() == supplyType.Value && !u.IsCompleted());
        
        if (supplyBeingBuilt >= 2) return;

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

        // Allow up to 2 production buildings under construction simultaneously
        var alreadyBuilding = _self.GetUnits()
            .Count(u => u.GetUnitType() == buildingType.Value && !u.IsCompleted());
        
        if (alreadyBuilding >= 2) return;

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

        BotMode = "ATTACKING";

        // Log attack event once per wave
        if (!_attackEventLogged)
        {
            LogAttackEvent(military.Count);
            _attackEventLogged = true;
            HasSentAttack = true;
        }

        // Determine attack-move destination
        Position attackTarget;

        if (EnemyLocationDiscovered && EnemyBaseLocation != null)
        {
            attackTarget = new Position(EnemyBaseLocation.Value.X * 32, EnemyBaseLocation.Value.Y * 32);
        }
        else
        {
            var enemyStart = Game.GetStartLocations()
                .FirstOrDefault(loc => loc != _self.GetStartLocation());

            if (enemyStart == default) return;
            attackTarget = new Position(enemyStart.X * 32, enemyStart.Y * 32);
        }

        Log($"Attacking with {military.Count} units toward {attackTarget}");

        // KEY FIX: Attack-move to the enemy base POSITION.
        // This makes every unit auto-acquire and kill anything it encounters on the way.
        foreach (var unit in military)
        {
            unit.Attack(attackTarget);
        }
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

        // Workers keep mining - economy must not stop!
        // Only pull workers if enemy is literally in the mineral line
        var enemiesInMineralLine = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       !u.GetUnitType().IsBuilding() &&
                       u.GetPosition().GetDistance(basePosition) < 6 * 32)
            .ToList();

        if (enemiesInMineralLine.Count > 0 && military.Count < enemiesInMineralLine.Count)
        {
            // Only pull nearby idle/mining workers as emergency
            var nearbyWorkers = _self.GetUnits()
                .Where(u => u.GetUnitType().IsWorker() &&
                           u.GetPosition().GetDistance(basePosition) < 8 * 32)
                .Take(4)
                .ToList();

            var enemyCenter = new Position(
                (int)enemiesInMineralLine.Average(e => e.GetPosition().X),
                (int)enemiesInMineralLine.Average(e => e.GetPosition().Y));

            foreach (var worker in nearbyWorkers)
            {
                worker.Attack(enemyCenter);
            }
        }

        // Attack-move military to base to intercept any threats
        foreach (var unit in military)
        {
            if (unit.IsIdle())
            {
                unit.Attack(basePosition);
            }
        }
    }

    private void AggressiveDefense()
    {
        if (Game == null || _self == null) return;

        BotMode = "COUNTER-ATTACK";

        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        // Find all enemy units near our base (wide net)
        var nearbyEnemies = Game.GetAllUnits()
            .Where(u => u.GetPlayer().IsEnemy(_self) &&
                       u.GetPosition().GetDistance(basePosition) < 30 * 32)
            .ToList();

        if (nearbyEnemies.Count == 0) return;

        // Calculate the centroid of all nearby enemies
        int avgX = (int)nearbyEnemies.Average(e => e.GetPosition().X);
        int avgY = (int)nearbyEnemies.Average(e => e.GetPosition().Y);
        var enemyCentroid = new Position(
            Math.Clamp(avgX, 0, Game.MapWidth() * 32 - 1),
            Math.Clamp(avgY, 0, Game.MapHeight() * 32 - 1));

        if (_frameCount % 120 == 0)
        {
            Log($"COUNTER-ATTACK: {military.Count} army vs {nearbyEnemies.Count} enemies");
        }

        // Attack-move ALL military units toward the enemy cluster centroid.
        // Attack-move ensures every unit auto-acquires and fights the closest enemy.
        // Re-issue orders to ALL units (not just idle) so they converge on the cluster.
        foreach (var unit in military)
        {
            // Only re-issue if idle OR far from the action (> 5 tiles from centroid)
            if (unit.IsIdle() || unit.GetPosition().GetDistance(enemyCentroid) > 5 * 32)
            {
                unit.Attack(enemyCentroid);
            }
        }

        // Emergency: pull workers ONLY when outnumbered and enemies are in our mineral line
        var combatEnemies = nearbyEnemies.Count(e => !e.GetUnitType().IsWorker());
        bool enemyInMineralLine = nearbyEnemies.Any(e => e.GetPosition().GetDistance(basePosition) < 6 * 32);

        if (combatEnemies > military.Count && enemyInMineralLine)
        {
            var nearWorkers = _self.GetUnits()
                .Where(u => u.GetUnitType().IsWorker() &&
                           u.GetPosition().GetDistance(basePosition) < 8 * 32)
                .Take(4)
                .ToList();

            foreach (var worker in nearWorkers)
            {
                worker.Attack(enemyCentroid);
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

    /// <summary>
    /// Retreat all units back to base
    /// </summary>
    private void RetreatToBase()
    {
        if (Game == null || _self == null) return;

        BotMode = "Retreating";
        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        var allCombat = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        Log($"Retreating {allCombat.Count} units back to base!");
        foreach (var unit in allCombat)
        {
            unit.Move(basePosition);
        }

        HasSentAttack = false; // reset attack state so reinforcements stop
    }

    /// <summary>
    /// Send idle units to reinforce an ongoing attack
    /// </summary>
    private void ReinforceAttack()
    {
        if (Game == null || _self == null) return;

        BotMode = "Reinforcing";

        Position target;
        if (EnemyLocationDiscovered && EnemyBaseLocation != null)
        {
            target = new Position(EnemyBaseLocation.Value.X * 32, EnemyBaseLocation.Value.Y * 32);
        }
        else
        {
            var enemyStart = Game.GetStartLocations()
                .FirstOrDefault(loc => loc != _self.GetStartLocation());
            if (enemyStart == default) return;
            target = new Position(enemyStart.X * 32, enemyStart.Y * 32);
        }

        var idleUnits = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding() &&
                       u.IsIdle())
            .ToList();

        Log($"Reinforcing with {idleUnits.Count} idle units!");
        foreach (var unit in idleUnits)
        {
            unit.Attack(target);
        }

        HasSentAttack = true;
    }

    /// <summary>
    /// Rally all military units to a staging point near base
    /// </summary>
    private void RallyUnits()
    {
        if (Game == null || _self == null) return;

        BotMode = "Rallying";
        var baseLocation = _self.GetStartLocation();
        var mapWidth = Game.MapWidth() * 32;
        var mapHeight = Game.MapHeight() * 32;
        var rallyPoint = new Position(
            Math.Clamp(baseLocation.X * 32 + 256, 0, mapWidth - 1),
            Math.Clamp(baseLocation.Y * 32 + 256, 0, mapHeight - 1));

        var military = _self.GetUnits()
            .Where(u => u.GetUnitType().CanAttack() &&
                       !u.GetUnitType().IsWorker() &&
                       !u.GetUnitType().IsBuilding())
            .ToList();

        Log($"Rallying {military.Count} units to staging point!");
        foreach (var unit in military)
        {
            unit.Attack(rallyPoint);
        }

        HasSentAttack = false;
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
            Log($"Worker completed: {unitType}");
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
        if (Game == null || _self == null || _hasExpanded) return;

        // IMPROVED: Expand earlier (at 12 workers instead of 16) and with 350 minerals
        if (WorkerCount >= 12 && Minerals >= 350)
        {
            BuildExpansion();
        }
    }

    private void BuildExpansion()
    {
        if (Game == null || _self == null || _hasExpanded) return;

        var expansionType = GetExpansionBuildingType();
        if (expansionType == null || !CanAfford(expansionType.Value)) return;

        // Find expansion location near mineral patches, NOT enemy start locations
        if (_expansionLocation == null)
        {
            var myStart = _self.GetStartLocation();
            var myPosition = new Position(myStart.X * 32, myStart.Y * 32);

            // Find mineral clusters that are far from our base but not at enemy start
            var enemyStarts = Game.GetStartLocations()
                .Where(loc => loc != myStart)
                .Select(loc => new Position(loc.X * 32, loc.Y * 32))
                .ToList();

            // Find resource depots (bases) we already own to avoid expanding on top of them
            var ownedBasePositions = _self.GetUnits()
                .Where(u => u.GetUnitType().IsResourceDepot())
                .Select(u => u.GetPosition())
                .ToList();

            // Look for mineral clusters away from our base
            var mineralFields = Game.GetMinerals()
                .Where(m => m.GetResources() > 0)
                .ToList();

            // Group minerals into clusters by proximity
            var visited = new HashSet<int>();
            TilePosition? bestExpansion = null;
            double bestDistance = double.MaxValue;

            foreach (var mineral in mineralFields)
            {
                if (visited.Contains(mineral.GetID())) continue;

                var clusterPos = mineral.GetPosition();
                // Skip minerals too close to our base (within 20 tiles = already at our main)
                if (clusterPos.GetDistance(myPosition) < 20 * 32) continue;

                // Skip minerals too close to enemy starts (within 15 tiles = too dangerous)
                if (enemyStarts.Any(ep => clusterPos.GetDistance(ep) < 15 * 32)) continue;

                // Skip if we already have a base there
                if (ownedBasePositions.Any(bp => clusterPos.GetDistance(bp) < 15 * 32)) continue;

                // Mark nearby minerals as part of this cluster
                foreach (var other in mineralFields)
                {
                    if (other.GetPosition().GetDistance(clusterPos) < 10 * 32)
                        visited.Add(other.GetID());
                }

                // Pick the closest valid mineral cluster
                var dist = clusterPos.GetDistance(myPosition);
                if (dist < bestDistance)
                {
                    bestDistance = dist;
                    bestExpansion = mineral.GetTilePosition();
                }
            }

            if (bestExpansion == null)
            {
                // Fallback: use closest start location that isn't ours
                var fallback = Game.GetStartLocations()
                    .Where(loc => loc != myStart)
                    .OrderBy(loc => loc.GetDistance(myStart))
                    .FirstOrDefault();

                if (fallback == default || !fallback.IsValid(Game))
                {
                    Log("Could not find valid expansion location");
                    return;
                }
                bestExpansion = fallback;
            }

            _expansionLocation = bestExpansion;
        }

        // Find the best build tile near the expansion mineral cluster
        var targetTile = Game.GetBuildLocation(expansionType.Value, _expansionLocation.Value, 64, expansionType.Value.RequiresCreep());
        if (targetTile == null || !targetTile.IsValid(Game))
        {
            Log("Could not find valid build tile for expansion");
            _expansionLocation = null; // reset and try again next time
            return;
        }

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .OrderBy(u => u.GetDistance(new Position(targetTile.X * 32, targetTile.Y * 32)))
            .FirstOrDefault();

        if (builder == null) return;

        builder.Build(expansionType.Value, targetTile);
        _hasExpanded = true;
        BotMode = "Expanding!";
        Log($"Building expansion {expansionType.Value} at {targetTile}");
        LogExpansionEvent();
    }
    // Researches at least 2 upgrades for military units to increase combat effectiveness
    private void ManageUpgrades()
    {
        if (Game == null || _self == null || _upgradesResearched >= 2) return;

        // Research upgrades after having military and good economy
        if (MilitaryCount >= 10 && Minerals >= 100 && Gas >= 100)
        {
            ResearchUpgrades();
        }
    }

    private void ResearchUpgrades()
    {
        if (Game == null || _self == null || _upgradesResearched >= 2) return;

        // Find appropriate upgrade building
        UnitType? upgradeBuilding = _race switch
        {
            Race.Protoss => UnitType.Protoss_Forge,
            Race.Terran => UnitType.Terran_Engineering_Bay,
            Race.Zerg => UnitType.Zerg_Evolution_Chamber,
            _ => null
        };

        if (upgradeBuilding == null) return;

        // Check if we have the upgrade building
        var upgradeStructure = _self.GetUnits()
            .FirstOrDefault(u => u.GetUnitType() == upgradeBuilding.Value && u.IsCompleted());

        // Build upgrade building if we don't have one
        if (upgradeStructure == null)
        {
            var existingConstruction = _self.GetUnits()
                .Any(u => u.GetUnitType() == upgradeBuilding.Value && !u.IsCompleted());

            if (!existingConstruction && CanAfford(upgradeBuilding.Value))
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
                        targetTile = BuildLocation.Get(Game, upgradeBuilding.Value, buildLocation, 64, 2);
                    }
                    else
                    {
                        targetTile = Game.GetBuildLocation(upgradeBuilding.Value, buildLocation, 64, upgradeBuilding.Value.RequiresCreep());
                    }

                    if (targetTile != null && targetTile.IsValid(Game))
                    {
                        builder.Build(upgradeBuilding.Value, targetTile);
                        Log($"Building {upgradeBuilding.Value} for upgrades");
                    }
                }
            }
            return;
        }

        // Research upgrades
        if (!upgradeStructure.IsUpgrading() && !upgradeStructure.IsResearching())
        {
            if (_upgradesResearched == 0)
            {
                // First upgrade: Weapon upgrade
                UpgradeType weaponUpgrade = _race switch
                {
                    Race.Protoss => UpgradeType.Protoss_Ground_Weapons,
                    Race.Terran => UpgradeType.Terran_Infantry_Weapons,
                    Race.Zerg => UpgradeType.Zerg_Melee_Attacks,
                    _ => UpgradeType.None
                };

                if (weaponUpgrade != UpgradeType.None && 
                    Minerals >= weaponUpgrade.MineralPrice() && 
                    Gas >= weaponUpgrade.GasPrice())
                {
                    upgradeStructure.Upgrade(weaponUpgrade);
                    _upgradesResearched++;
                    Log($"Researching {weaponUpgrade} (Upgrade {_upgradesResearched}/2)");
                }
            }
            else if (_upgradesResearched == 1)
            {
                // Second upgrade: Armor upgrade
                UpgradeType armorUpgrade = _race switch
                {
                    Race.Protoss => UpgradeType.Protoss_Ground_Armor,
                    Race.Terran => UpgradeType.Terran_Infantry_Armor,
                    Race.Zerg => UpgradeType.Zerg_Carapace,
                    _ => UpgradeType.None
                };

                if (armorUpgrade != UpgradeType.None && 
                    Minerals >= armorUpgrade.MineralPrice() && 
                    Gas >= armorUpgrade.GasPrice())
                {
                    upgradeStructure.Upgrade(armorUpgrade);
                    _upgradesResearched++;
                    Log($"Researching {armorUpgrade} (Upgrade {_upgradesResearched}/2)");
                    LogUpgradeEvent(armorUpgrade.ToString());
                }
            }
        }
    }

    private void ManageDefensiveStructures()
    {
        if (Game == null || _self == null) return;

        // IMPROVED: Build 3-5 defensive structures based on strategy
        int defenseTarget = CurrentStrategy switch
        {
            BotStrategy.Defensive => 5, // Defensive builds 5 defenses!
            BotStrategy.Economic => 3,  // Economic builds 3 defenses
            BotStrategy.Aggressive => 2, // Aggressive builds 2 defenses
            _ => 4 // Balanced: 4 defensive structures
        };

        if (_defensiveBuildingsBuilt >= defenseTarget) return;

        // Build defensive structures earlier and more aggressively
        if (WorkerCount >= 10 && Minerals >= 150)
        {
            BuildDefensiveStructure();
        }
        // If we have excess minerals, build more defenses
        else if (Minerals >= 400 && _defensiveBuildingsBuilt < defenseTarget)
        {
            Log($"Excess minerals! Building defensive structure #{_defensiveBuildingsBuilt + 1}");
            BuildDefensiveStructure();
        }
    }

    private void BuildDefensiveStructure()
    {
        if (Game == null || _self == null) return;

        // Use the same target as ManageDefensiveStructures
        int defenseTarget = CurrentStrategy switch
        {
            BotStrategy.Defensive => 5,
            BotStrategy.Economic => 3,
            BotStrategy.Aggressive => 2,
            _ => 4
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

        //Creates 2+ different military unit types

        // For Protoss and Terran, build directly
        if (!CanAfford(defenseType.Value)) return;

        var defBuilder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .FirstOrDefault();

        if (defBuilder == null) return;

        var defBuildLocation = _self.GetStartLocation();
        TilePosition defTargetTile;

        if (_race == Race.Protoss)
        {
            defTargetTile = BuildLocation.Get(Game, defenseType.Value, defBuildLocation, 20, 2);
        }
        else
        {
            defTargetTile = Game.GetBuildLocation(defenseType.Value, defBuildLocation, 20, false);
        }

        if (defTargetTile != null && defTargetTile.IsValid(Game))
        {
            defBuilder.Build(defenseType.Value, defTargetTile);
            _defensiveBuildingsBuilt++;
            Log($"Building {defenseType.Value} (Defense {_defensiveBuildingsBuilt}/{defenseTarget}, Strategy: {CurrentStrategy})");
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

        // IMPROVED: Better unit composition - mix basic and advanced units
        if (buildingType == UnitType.Protoss_Gateway)
        {
            // Mix Zealots and Dragoons if we have Cybernetics Core
            var hasCyberCore = _self.GetUnits()
                .Any(u => u.GetUnitType() == UnitType.Protoss_Cybernetics_Core && u.IsCompleted());

            if (hasCyberCore && Gas >= 50)
            {
                // Build 2 Zealots for every 1 Dragoon (balanced composition)
                if (MilitaryCount % 3 != 2)
                    return UnitType.Protoss_Dragoon;
            }
            return UnitType.Protoss_Zealot;
        }
        else if (buildingType == UnitType.Protoss_Cybernetics_Core)
        {
            return UnitType.Protoss_Dragoon;
        }
        else if (buildingType == UnitType.Terran_Barracks)
        {
            return UnitType.Terran_Marine;
        }
        else if (buildingType == UnitType.Zerg_Spawning_Pool)
        {
            return UnitType.Zerg_Zergling;
        }
        // Advanced production buildings: build advanced units
        else if (buildingType == UnitType.Terran_Factory)
        {
            // Mix Vultures and Tanks if we have gas
            if (Gas >= 100 && MilitaryCount % 4 == 0)
                return UnitType.Terran_Siege_Tank_Tank_Mode;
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
    /// IMPROVED: Assign workers to gas harvesting for advanced units
    /// </summary>
    private void AssignWorkersToGas()
    {
        if (Game == null || _self == null) return;

        // Get gas refineries
        var gasRefineries = _self.GetUnits()
            .Where(u => u.GetUnitType().IsRefinery() && u.IsCompleted())
            .ToList();

        // Build gas refinery if we have 12+ workers and no refinery yet
        if (gasRefineries.Count == 0 && WorkerCount >= 12 && Minerals >= 100)
        {
            BuildGasRefinery();
            return;
        }

        // Assign 3 workers to each gas refinery
        foreach (var refinery in gasRefineries)
        {
            var workersOnGas = _self.GetUnits()
                .Count(u => u.GetUnitType().IsWorker() && 
                           u.IsGatheringGas() && 
                           u.GetOrderTarget() == refinery);

            if (workersOnGas < 3)
            {
                // Find idle workers or mineral gatherers
                var worker = _self.GetUnits()
                    .Where(u => u.GetUnitType().IsWorker() && 
                               (u.IsIdle() || u.IsGatheringMinerals()))
                    .OrderBy(w => w.GetDistance(refinery))
                    .FirstOrDefault();

                if (worker != null)
                {
                    worker.Gather(refinery);
                    if (_frameCount % 240 == 0)
                    {
                        Log($"Assigning worker to gas refinery ({workersOnGas + 1}/3)");
                    }
                }
            }
        }

        // Build second gas refinery if we have expansion or 18+ workers
        if (gasRefineries.Count == 1 && (_hasExpanded || WorkerCount >= 18) && Minerals >= 100)
        {
            BuildGasRefinery();
        }
    }

    /// <summary>
    /// Build gas refinery for gas harvesting
    /// </summary>
    private void BuildGasRefinery()
    {
        if (Game == null || _self == null) return;

        var refineryType = _race switch
        {
            Race.Protoss => UnitType.Protoss_Assimilator,
            Race.Terran => UnitType.Terran_Refinery,
            Race.Zerg => UnitType.Zerg_Extractor,
            _ => (UnitType?)null
        };

        if (refineryType == null || !CanAfford(refineryType.Value)) return;

        // Find geysers near our bases
        var baseLocation = _self.GetStartLocation();
        var basePosition = new Position(baseLocation.X * 32, baseLocation.Y * 32);

        var geyser = Game.GetGeysers()
            .Where(g => g.GetPosition().GetDistance(basePosition) < 15 * 32 &&
                       !_self.GetUnits().Any(u => u.GetUnitType().IsRefinery() && 
                                                 u.GetTilePosition() == g.GetTilePosition()))
            .OrderBy(g => g.GetPosition().GetDistance(basePosition))
            .FirstOrDefault();

        if (geyser == null)
        {
            Log("No available geysers found for refinery");
            return;
        }

        var builder = _self.GetUnits()
            .Where(u => u.GetUnitType().IsWorker() && (u.IsIdle() || u.IsGatheringMinerals()))
            .OrderBy(w => w.GetDistance(geyser))
            .FirstOrDefault();

        if (builder != null)
        {
            builder.Build(refineryType.Value, geyser.GetTilePosition());
            Log($"Building {refineryType.Value} for gas harvesting");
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
                BuildSupply();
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
        Log($"EVENT: {description}");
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
}
