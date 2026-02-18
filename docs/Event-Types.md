# Event Types Logged

## Overview

The StarCraft bot automatically logs significant in-game events to the database for **timeline tracking**, **analytics**, and **post-game analysis**. Each event is timestamped and associated with a specific match.

Events are displayed in the mobile app's **Event Timeline** page with color-coding for easy identification.

---

## Event Schema

### Database Model (`Web/Models/GameEvent.cs`)

```csharp
public class GameEvent
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; }
    public string Description { get; set; }
    public Match? Match { get; set; }
}
```

### API Endpoint

**GET** `/api/events/matches/{matchId}`

Returns all events for a specific match, ordered by timestamp.

---

## Event Types

### 1. 🟢 Expansion (`expansion`)

**When Logged:** Base expansion is initiated

**Description:** Records when the bot builds a new base (Command Center, Nexus, or Hatchery) at a natural expansion location.

**Example Events:**
```
"Started expansion to natural base at (128, 96)"
"New base established - Total bases: 2"
"Expansion completed successfully"
```

**Color Code:** `#00ff41` (Bright Green)

**Significance:**
- Indicates economic growth
- Critical for late-game success
- Shows macro capabilities

**Trigger Code:**
```csharp
private void OnExpansionStarted()
{
    _hasExpanded = true;
    var description = $"Started expansion to natural base at location ({x}, {y})";
    _ = Task.Run(() => LogGameEventAsync("expansion", description));
}
```

---

### 2. 🟣 Upgrade (`upgrade`)

**When Logged:** Research or upgrade completed

**Description:** Tracks technology upgrades such as weapon/armor improvements, abilities, or unit upgrades.

**Example Events:**
```
"Completed Infantry Weapons Level 1 upgrade"
"Researched Stim Pack technology"
"Upgrade: +1 Ground Armor completed"
"Advanced research completed: Psionic Storm"
```

**Color Code:** `#b5179e` (Magenta)

**Significance:**
- Shows tech progression
- Critical for unit effectiveness
- Indicates strategic choices

**Trigger Code:**
```csharp
private void OnUpgradeCompleted(UpgradeType upgrade)
{
    _upgradesResearched++;
    var description = $"Completed {upgrade.ToString()} upgrade";
    _ = Task.Run(() => LogGameEventAsync("upgrade", description));
}
```

---

### 3. 🔵 Scout (`scout`)

**When Logged:** Enemy base location discovered

**Description:** Records when a scout unit successfully finds the enemy's starting location.

**Example Events:**
```
"Enemy base discovered at position (230, 45)!"
"Scouting mission successful - Enemy located"
"Scout reached enemy base"
```

**Color Code:** `#3d5af1` (Blue)

**Significance:**
- Critical for strategy adaptation
- Enables targeted attacks
- Provides map awareness

**Trigger Code:**
```csharp
private void OnEnemyDiscovered(TilePosition location)
{
    EnemyLocationDiscovered = true;
    EnemyBaseLocation = location;
    var description = $"Enemy base discovered at position ({location.X}, {location.Y})!";
    _ = Task.Run(() => LogGameEventAsync("scout", description));
}
```

---

### 4. 🔴 Attack (`attack`)

**When Logged:** Major attack initiated

**Description:** Logs when the bot launches a coordinated attack with military forces.

**Example Events:**
```
"All-out attack initiated with 15 military units"
"Attacking enemy base with marine force"
"Counter-attack launched after defense"
"Strategic strike underway"
```

**Color Code:** `#ff3838` (Bright Red)

**Significance:**
- Marks aggressive plays
- Shows combat engagement
- Indicates timing attacks

**Trigger Code:**
```csharp
private void OnAttackInitiated(int unitCount)
{
    HasSentAttack = true;
    var description = $"All-out attack initiated with {unitCount} military units";
    _ = Task.Run(() => LogGameEventAsync("attack", description));
}
```

---

### 5. 🟠 Supply Blocked (`supply_blocked`)

**When Logged:** Bot becomes supply blocked for significant duration

**Description:** Tracks when the bot hits maximum supply capacity and cannot produce units.

**Example Events:**
```
"Supply blocked for 5 seconds - Building supply depot"
"WARNING: Supply blocked for 10 seconds"
"CRITICAL: Supply blocked for 15 seconds - major issue!"
```

**Color Code:** `#ff6b6b` (Light Red)

**Significance:**
- Indicates macro mistakes
- Shows production inefficiency
- Critical performance metric

**Logging Logic:**
```csharp
private void CheckSupplyBlocking()
{
    bool isSupplyBlocked = (SupplyUsed >= SupplyTotal) && (SupplyTotal < 200);
    
    if (isSupplyBlocked)
    {
        SupplyBlockedFrames++;
        
        // Log every 5 seconds
        if (SupplyBlockedFrames % 120 == 0)
        {
            int seconds = SupplyBlockedFrames / 24;
            var description = $"Supply blocked for {seconds} seconds";
            _ = Task.Run(() => LogGameEventAsync("supply_blocked", description));
            
            // Critical warning at 15+ seconds
            if (seconds >= 15)
            {
                Log($"CRITICAL: Supply blocked for 15+ seconds!");
            }
        }
    }
}
```

**Prevention:**
- Bot automatically builds supply structures when within 2 supply of max
- Monitors supply usage every frame
- Priority override for supply construction when blocked

---

## Additional Event Types (Extensible)

While not currently implemented, the system supports these event types:

### 🟡 Defense (`defense`)
**Color:** `#ff8c42` (Orange)
**Purpose:** Log defensive actions and base defense

### 💰 Economy (`economy`)
**Color:** `#ffd700` (Gold)
**Purpose:** Economic milestones (e.g., "Reached 1000 minerals")

### 🟣 Tech (`tech`)
**Color:** `#9d4edd` (Purple)
**Purpose:** Technology buildings completed

### 🔷 Milestone (`milestone`)
**Color:** `#00d4ff` (Cyan)
**Purpose:** Game milestones (e.g., "Built 50 units")

---

## Event Timeline Display

### Mobile App Visualization

Events are displayed in the **Event Timeline** page with:

1. **Color-coded indicator bar** (left side)
2. **Event type badge** (with background color)
3. **Event description** (detailed text)
4. **Timestamp** (formatted as HH:mm:ss)

### UI Color Mapping

```csharp
public Color EventColor => EventType.ToLower() switch
{
    "expansion" => Color.FromArgb("#00ff41"),      // Bright green
    "attack" => Color.FromArgb("#ff3838"),         // Bright red
    "defense" => Color.FromArgb("#ff8c42"),        // Orange
    "scout" => Color.FromArgb("#3d5af1"),          // Blue
    "economy" => Color.FromArgb("#ffd700"),        // Gold
    "tech" => Color.FromArgb("#9d4edd"),           // Purple
    "upgrade" => Color.FromArgb("#b5179e"),        // Magenta
    "supply_blocked" => Color.FromArgb("#ff6b6b"), // Light red
    "milestone" => Color.FromArgb("#00d4ff"),      // Cyan
    _ => Color.FromArgb("#6c757d")                 // Gray (default)
};
```

---

## Event Storage and Retrieval

### Database Table

Events are stored in the `GameEvents` table:

```sql
CREATE TABLE GameEvents (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MatchId INTEGER NOT NULL,
    Timestamp DATETIME NOT NULL,
    EventType TEXT NOT NULL,
    Description TEXT NOT NULL,
    FOREIGN KEY (MatchId) REFERENCES Matches(Id)
);
```

### API Endpoints

#### Get Events by Match
```http
GET /api/events/matches/{matchId}
```

**Response:**
```json
[
  {
    "id": 1,
    "matchId": 5,
    "timestamp": "2026-02-18T14:23:45Z",
    "eventType": "expansion",
    "description": "Started expansion to natural base"
  },
  {
    "id": 2,
    "matchId": 5,
    "timestamp": "2026-02-18T14:24:10Z",
    "eventType": "scout",
    "description": "Enemy base discovered at position (230, 45)!"
  }
]
```

#### Create Event
```http
POST /api/events
```

**Request Body:**
```json
{
  "matchId": 5,
  "eventType": "attack",
  "description": "All-out attack initiated with 15 military units",
  "timestamp": "2026-02-18T14:25:30Z"
}
```

---

## Auto-Refresh in Mobile App

The Event Timeline page automatically refreshes events:

- **Polling Interval:** Every 2 seconds
- **Pull-to-Refresh:** Manual refresh available
- **Current Match Filter:** Shows only events from active match
- **Past Matches:** Shows events from last 3 completed matches

```csharp
public class EventTimelineViewModel
{
    private System.Timers.Timer? _refreshTimer;
    
    private void StartTimer()
    {
        _refreshTimer = new System.Timers.Timer(2000); // 2 seconds
        _refreshTimer.Elapsed += OnTimerElapsed;
        _refreshTimer.Start();
    }
}
```

---

## Analytics Use Cases

Event logging enables:

### 📊 Performance Analysis
- Track supply block frequency and duration
- Measure expansion timing across matches
- Analyze upgrade progression patterns

### 📈 Strategy Effectiveness
- Correlate attack timing with win rate
- Analyze economic vs military balance
- Track scout success rates

### 🎯 Improvement Tracking
- Identify recurring mistakes (e.g., frequent supply blocks)
- Compare strategies across multiple games
- Benchmark performance over time

---

## Testing

Event logging is tested in:
- Unit tests for event creation
- Integration tests for API endpoints
- ViewModel tests for event display

---

## Conclusion

The event logging system provides comprehensive match tracking with **5 core event types** (expansion, upgrade, scout, attack, supply_blocked) that are:

- ✅ Automatically logged during gameplay
- ✅ Stored in database with timestamps
- ✅ Color-coded in mobile UI
- ✅ Refreshed in real-time
- ✅ Available via REST API
- ✅ Extensible for additional event types

This enables detailed post-game analysis and real-time match monitoring.
