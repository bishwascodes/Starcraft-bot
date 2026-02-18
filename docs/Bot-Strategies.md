# Bot Strategies

## Overview

The StarCraft bot supports **four configurable strategies** that fundamentally change how the bot plays the game. Each strategy has different unit production priorities, expansion timings, and military aggression levels.

Strategies can be changed **dynamically during gameplay** via the mobile app or API endpoint.

---

## Strategy Modes

### 1. 🔴 Aggressive Strategy

**Focus:** Early military pressure and constant harassment

#### Targets
- **Workers**: 20 (minimal economy)
- **Military Units**: 25+ (heavy military focus)
- **Expansion**: Delayed until military superiority

#### Behavior
```csharp
WorkerTarget = 20
MilitaryTarget = 25
WorkerPriority = 30%
MilitaryPriority = 70%
```

#### Playstyle
- Builds minimal workers to support military production
- Prioritizes military unit creation from the start
- Attacks enemy as soon as viable army is assembled
- Focuses on applying early pressure
- Expands only after establishing military dominance
- Ideal for **rush strategies** and **timing attacks**

#### When to Use
- ✅ Against slower, economic-focused opponents
- ✅ On small maps with short rush distances
- ✅ When you want to end the game quickly
- ❌ Against strong early defensive setups
- ❌ On large maps where rushing is difficult

#### Code Implementation
```csharp
case BotStrategy.Aggressive:
    WorkerTarget = 20;
    MilitaryTarget = 25;
    // Build mostly military
    break;
```

---

### 2. 💰 Economic Strategy

**Focus:** Strong economy and late-game dominance

#### Targets
- **Workers**: 40 (strong economy)
- **Military Units**: 15 (defensive force only)
- **Expansion**: Early and multiple bases

#### Behavior
```csharp
WorkerTarget = 40
MilitaryTarget = 15
WorkerPriority = 70%
MilitaryPriority = 30%
```

#### Playstyle
- Maximizes worker production early
- Builds just enough military for defense
- Expands aggressively to multiple bases
- Focuses on upgrades and technology
- Transitions to strong mid/late game
- Ideal for **macro-oriented play** and **late-game armies**

#### When to Use
- ✅ On large maps with defensive positions
- ✅ When you have a safe spawn location
- ✅ Against passive opponents
- ✅ When planning for late-game compositions
- ❌ Against early rush strategies
- ❌ On small, aggressive maps

#### Code Implementation
```csharp
case BotStrategy.Economic:
    WorkerTarget = 40;
    MilitaryTarget = 15;
    // Prioritize expansion and workers
    break;
```

---

### 3. 🛡️ Defensive Strategy

**Focus:** Balanced economy with strong defensive structures

#### Targets
- **Workers**: 30 (balanced economy)
- **Military Units**: 20 (standing army)
- **Defensive Structures**: 5+ (turrets/bunkers/cannons)
- **Expansion**: Cautious, secured expansions

#### Behavior
```csharp
WorkerTarget = 30
MilitaryTarget = 20
DefensiveStructures = 5+
WorkerPriority = 50%
MilitaryPriority = 50%
```

#### Playstyle
- Balances worker and military production
- Invests heavily in defensive structures at key locations
- Expands only to easily defendable positions
- Techs up while maintaining strong defense
- Counter-attacks after defending successfully
- Ideal for **turtle strategies** and **defensive play**

#### When to Use
- ✅ When facing aggressive opponents
- ✅ On maps with choke points
- ✅ When you need time to tech up
- ✅ Against harassment-heavy play styles
- ❌ Against slow, passive opponents (wasted defensive investment)
- ❌ When you need map control

#### Code Implementation
```csharp
case BotStrategy.Defensive:
    WorkerTarget = 30;
    MilitaryTarget = 20;
    // Build defensive structures at key locations
    BuildDefensiveStructures();
    break;
```

---

### 4. ⚖️ Balanced Strategy (Default)

**Focus:** Adaptable, well-rounded gameplay

#### Targets
- **Workers**: 30 (solid economy)
- **Military Units**: 20 (respectable army)
- **Expansion**: Moderate timing

#### Behavior
```csharp
WorkerTarget = 30
MilitaryTarget = 20
WorkerPriority = 50%
MilitaryPriority = 50%
```

#### Playstyle
- Equal focus on economy and military
- Standard expansion timing
- Responds to opponent's strategy
- Doesn't over-commit to any one approach
- Ideal for **standard play** and **learning**

#### When to Use
- ✅ Default strategy when opponent's style is unknown
- ✅ Versatile on any map
- ✅ Good for learning and experimentation
- ✅ When you want safe, standard play

#### Code Implementation
```csharp
case BotStrategy.Balanced:
    WorkerTarget = 30;
    MilitaryTarget = 20;
    // Balanced production
    break;
```

---

## Strategy Switching

### Via Mobile App

1. Navigate to **Dashboard** page
2. Select strategy from dropdown (Aggressive, Economic, Defensive, Balanced)
3. Tap **"Apply Strategy"** button
4. Confirmation message appears
5. Bot updates strategy within 1 frame (~42ms)

### Via API

**Endpoint:** `POST /api/bot/strategy`

**Request Body:**
```json
{
  "Strategy": "Aggressive"
}
```

**Response:**
```json
{
  "newStrategy": "Aggressive",
  "message": "Strategy changed to Aggressive",
  "timestamp": "2026-02-18T10:30:00Z"
}
```

**Valid Values:**
- `"Aggressive"`
- `"Economic"`
- `"Defensive"`
- `"Balanced"`

---

## Strategy Impact on Gameplay

### Worker Production
```csharp
private int GetWorkerTarget() => CurrentStrategy switch
{
    BotStrategy.Aggressive => 20,
    BotStrategy.Economic => 40,
    BotStrategy.Defensive => 30,
    BotStrategy.Balanced => 30,
    _ => 30
};
```

### Military Production
```csharp
private int GetMilitaryTarget() => CurrentStrategy switch
{
    BotStrategy.Aggressive => 25,
    BotStrategy.Economic => 15,
    BotStrategy.Defensive => 20,
    BotStrategy.Balanced => 20,
    _ => 20
};
```

### Expansion Behavior
- **Aggressive**: Delays expansion until military advantage
- **Economic**: Expands early and often (2+ bases goal)
- **Defensive**: Expands cautiously to defendable locations only
- **Balanced**: Standard expansion timing (1 expansion by mid-game)

---

## Real-Time Updates

Strategy changes are reflected in:
1. **Bot behavior** - Immediately changes unit production priorities
2. **API responses** - `GET /api/bot/status` shows current strategy
3. **SignalR broadcasts** - Live dashboard shows strategy mode in real-time
4. **Game events** - Strategy changes can be logged as events

---

## Performance Comparison

| Strategy | Early Game | Mid Game | Late Game | APM Required |
|----------|-----------|----------|-----------|--------------|
| Aggressive | ⭐⭐⭐⭐⭐ | ⭐⭐⭐ | ⭐⭐ | High |
| Economic | ⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ | Medium |
| Defensive | ⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐⭐ | Low |
| Balanced | ⭐⭐⭐ | ⭐⭐⭐ | ⭐⭐⭐ | Medium |

---

## Strategy Recommendations by Map Type

### Small Maps (2-player)
1. **Aggressive** (Best)
2. Balanced
3. Defensive
4. Economic (Worst - not enough time to macro)

### Medium Maps (4-player)
1. **Balanced** (Best)
2. Defensive
3. Aggressive
4. Economic

### Large Maps (8-player)
1. **Economic** (Best)
2. Defensive
3. Balanced
4. Aggressive (Worst - too far to rush)

---

## Testing

All strategies are tested in `Test/Integration/StrategyChangeEndpointTests.cs`:

- ✅ Strategy change via API
- ✅ Strategy persistence
- ✅ All four strategies functional
- ✅ Invalid strategy rejection
- ✅ Real-time strategy updates

---

## Conclusion

The four-strategy system provides flexible, adaptable gameplay that can be adjusted mid-game via mobile app or API, allowing dynamic responses to opponent behavior and map conditions.
