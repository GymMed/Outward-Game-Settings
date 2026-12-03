<h1 align="center">
    Outward Game Settings
</h1>
<br/>
<div align="center">
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/main/preview/images/0.png" alt="Outward game setting to require enchantment recipe when enchanting."/>
</div>

<div align="center">
	<a href="https://thunderstore.io/c/outward/p/GymMed/Game_Settings/">
		<img src="https://img.shields.io/thunderstore/dt/GymMed/Game_Settings" alt="Thunderstore Downloads">
	</a>
	<a href="https://github.com/GymMed/Outward-Game-Settings/releases/latest">
		<img src="https://img.shields.io/thunderstore/v/GymMed/Game_Settings" alt="Thunderstore Version">
	</a>
	<a href="https://github.com/GymMed/Outward-Mods-Communicator/releases/latest">
		<img src="https://img.shields.io/badge/Mods_Communicator-v1.2.0-D4BD00" alt="Min Mods Communicator Version">
	</a>
</div>

This Outward mod allows you to change the way game works.

## Available Settings

<details>
    <summary>Enchanting</summary>

<details>
    <summary>Require Enchantment Recipe To Enchant</summary>

_Attempting to enchant an item without the required enchantment recipe in your inventory (pocket or backpack) will display an error and cancel the process. Config setting: `RequireRecipeToAllowEnchant`._<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/1.png)

</details>

<details>
    <summary>Consume Enchantment on Use</summary>

_Successfully enchanting an item consumes the enchantment recipe from your inventory. Recommended to use together with `Enchanting Requires Enchantment` setting. Config setting: `UseRecipeOnEnchanting`_<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/2.png)

</details>

<details>
    <summary>Enchanting Success Chance</summary>

_Enchanting an item can fail based on a configurable success rate. Config setting: `EnchantingSuccessChance`_<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/3.png)

</details>

<details>
    <summary>Play Audio on Enchanting Completion</summary>

_Plays custom sound effects when the EnchantmentTable.DoneEnchanting event occurs. Success and failure each trigger different audio clips. Enabled with config setting: `PlayAudioOnEnchantingDone`_<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/4.png)

</details>
</details>

<details>
    <summary>Skills</summary>

<details>
    <summary>Chance to learn skills on enemy kill</summary>

When you kill an enemy, you have a chance to learn a weapon-type skill.<br>
Once all weapon-type skills are learned, you can start learning skills from other weapon types.<br>
After all weapon-based skills are learned, you will be able to learn certain monster skills, which may be overpowered or may not function correctly.<br>
The chance is set in percent and supports decimals, for example `0.5` for 0.5%. Config setting: `LearnSkillOnKillChance`<br>

<div align="center">
	<img src="https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/gifs/SkillReceived.gif" width="640"/>
</div>

</details>

</details>

<details>
    <summary>Enemy Scenarios</summary>
In game there are new events that happen randomly on world time change.<br><br>

Enemies can drop loot through custom drop tables and configurable weapon-drop rules. You can also combine this mod with <a href="https://thunderstore.io/c/outward/p/GymMed/Loot_Manager/">Loot Manager</a> for additional loot customization.
Enemies can cast spells, so early encounters can still be dangerous.

<details>
    <summary>War Scenario</summary>

Spawns random faction groups that start fighting. Only appears in open world.<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/war.png)

</details>

<details>
    <summary>Ambush Scenario</summary>

Spawns a random faction group. This is the only combat scenario that can happen in towns, and town ambush checks roll between 04:00 and 20:00.<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/ambush.png)

</details>

<details>
    <summary>Wanderer Encounter Scenario</summary>

Spawns random faction enemy.<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/wanderer.png)

</details>

<details>
    <summary>Enemy Factions</summary>

There are total of 4 factions that can spawn and fight. Troglodytes, Bandits,
Ghosts and Skeletons. They can use skills.

</details>

</details>

<details>
    <summary>Enemy Loot &amp; Persistence</summary>

<details>
    <summary>Custom Enemy Drop Tables</summary>

_Controls whether spawned scenario enemies use custom drop tables._<br>

- `IncludeEnemyDropTables` (default: `true`) - Enable custom drop tables for supported enemy types.
- `ExcludeSilverFromDropTables` (default: `false`) - Remove silver drops from custom drop tables when enabled.

</details>

<details>
    <summary>Weapon Drop Rules</summary>

_Controls when equipped weapons can drop on death._<br>

- `WeaponDropMaxValueDivisor` (default: `3`) - An equipped weapon can drop only if its value is less than or equal to your party total inventory value divided by this number. Set to `0` or less to disable this value limit.
- `AllowLegacyWeaponDropsBandits` (default: `false`) - Allow Bandits to drop legacy weapons.
- `AllowLegacyWeaponDropsTroglodytes` (default: `false`) - Allow Troglodytes to drop legacy weapons.
- `AllowLegacyWeaponDropsSkeletons` (default: `false`) - Allow Skeletons to drop legacy weapons.
- `AllowLegacyWeaponDropsGhosts` (default: `false`) - Allow Ghosts to drop legacy weapons.

Ghosts do not drop their original hardcoded weapons.

</details>

<details>
    <summary>Enemy Spawn Persistence</summary>

_Controls how spawned enemies are restored and how dead enemy lootables are kept._<br>

- Restored enemies keep their worn equipment out of their pouch and loot, and old saves with already-duplicated gear are cleaned up automatically.
- `RestoreStoredSkills` (default: `true`) - Re-apply stored enemy skills when restoring spawned enemies. Some third-party setups may disable this if they handle skill restore themselves.
- `PersistDeadEnemyState` (default: `false`) - Keep dead enemy lootables in saves and restore them when you re-enter the scene.
- `MaxDeadEnemyRecords` (default: `50`, min `0`, max `500`) - Maximum dead enemy records kept per character save. `0` disables the limit. When the limit is reached, the oldest dead record is removed when a new dead enemy is recorded.

</details>

<details>
    <summary>Faction Loot Tables</summary>

_Custom drop tables currently apply to Troglodytes and Skeletons when `IncludeEnemyDropTables` is enabled. Weapons are handled by weapon-drop rules/policy, not by guaranteed weapon entries in these tables._

<details>
    <summary>Troglodytes</summary>

| Enemy Type | Guaranteed Drops | Random Drops / Notes |
|---|---|---|
| Simple | - | 1 roll: Common Mushroom 28.57%, Blood Mushroom 7.14%, Star Mushroom 7.14%, Thick Oil 23.81%, Linen Cloth 11.9%, Wood 11.9%, Silver (3-5) 9.52% |
| Mana | Mana Stone | 1 roll, 46.15% no-drop: Common Mushroom 15.38%, Blood Mushroom 7.69%, Star Mushroom 7.69%, Thick Oil 15.38%, Wood (3) 7.69% |
| Armored | - | Same random table as Simple |
| Knight | Iron Scrap (2-3) | 2 rolls: Common Mushroom 26.67%, Blood Mushroom 6.67%, Star Mushroom 6.67%, Thick Oil 22.22%, Linen Cloth 11.11%, Wood 11.11%, Silver (3-5) 8.89%, Palladium Scrap 6.67%. Location-specific vanilla key drop is not included. |
| Grenadier | Thick Oil | Base random table + 1 roll: Poison Rag 40%, Poison Varnish 20%, no drop 40% |
| Annoying | Insect Husk | 1 roll: Scholar Boots 30.3%, Master Trader Boots 30.3%, no drop 39.39%. Also 2-4 rolls from common boots/sandals/leggings pool. |
| Archmage | Dark Varnish, Mana Stone | Mana random table |

</details>

<details>
    <summary>Skeletons</summary>

| Enemy Type | Guaranteed Drops | Random Drops / Notes |
|---|---|---|
| Simple (Animated Skeleton) | Arrow (5-10) | 2 rolls from supply/junk table (bandages, linen, food, traps, ash armor pieces, silver, etc.). Equipped weapon drops are handled by weapon-drop rules. |
| Ancient Blue (Ancestral General style rare drops) | - | Independent 5% chances: Spiritual Varnish (2), Mist Potion, Shimmer Potion, Elemental Particle - Ether |

</details>

<details>
    <summary>Bandits</summary>

Bandits do not currently have a custom faction drop table. Their loot follows normal game/template behavior, while equipped weapon drops follow the weapon-drop rules above.

</details>

<details>
    <summary>Ghosts</summary>

Ghosts do not currently have a custom faction drop table. Their loot follows normal game/template behavior. Ghosts do not drop their original hardcoded weapons, and legacy-weapon drop settings can still control legacy weapon drops by faction policy.

</details>

</details>

</details>

<details>
    <summary>Seasons</summary>

Additionally 3 seasons are added.

<details>
    <summary>Winter</summary>
    
Adds winter to other regions.
<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/winter-hallowed-marsh.png)
</details>

<details>
    <summary>Foggy spirits</summary>

Cloudy mist season that makes very hard to navigate and each hour changes
the fog density.
<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/foggy-spirits.png)
</details>

<details>
    <summary>Great war</summary>

Each hour there is a chance you will encounter additional war/ambush/wanderer scenario or nothing.
<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/great-war.png)
</details>

</details>

<details>
    <summary>Sideloader</summary>

I did add additional character AI classes. They work more as an example.
</details>

## Gameplay Systems

<details>
    <summary>Enemy Event System</summary>

Enemy scenarios (War, Ambush, Wanderer) are checked as in-game time passes. Events are meant to feel random, but also avoid long dry streaks.

<details>
    <summary>Simple</summary>

- The game checks for events every in-game hour.
- Each event type has its own chance and timing window.
- If an event does not happen, its chance builds up for the next check.
- When an event triggers, its buildup resets.
- Location matters: wars happen in open world, ambushes can happen in towns (outside the late-night window), and wanderers can appear in eligible areas.
- You can disable enemy scenario spawns in towns/cities in config (enabled by default).

</details>

<details>
    <summary>Advanced</summary>

- **Event types:** War, Ambush, Wanderer. Each event has its own independent chance accumulator and can be enabled/disabled in config.
- **Cycle chance:** Config values are expressed as a chance to get at least one event within a cycle window (War: 7 days / 168 hourly checks, Ambush: 3 days / 72 checks, Wanderer: 2 days / 48 checks).
- **Per-check chance conversion:** The configured cycle chance is converted into a base hourly chance so that repeated hourly checks produce the intended probability over the full cycle.
- **Pity accumulator:** Every hourly check adds the base hourly chance to that event’s accumulator (clamped so it never exceeds certainty). A random roll is compared against the accumulator. On success, the event fires and the accumulator resets; on failure, the accumulator remains and increases future odds.
- **Skipped-time simulation:** If game time jumps or hours are missed (sleep/travel/time changes), the system simulates passed hours by increasing accumulators without spawning events for those missed checks. This keeps event probability fair over time.
- **Location/time rules:** Town/city areas do not trigger wars. In towns/cities, ambush checks are only rolled during 04:00–20:00; during 20:00–04:00 the ambush chance is only accumulated. Open-world areas can roll War, Ambush, and Wanderer. Other non-town areas roll Ambush and Wanderer. Town/city scenario spawns can be disabled with `AllowEnemyScenariosInTowns` (Enemies config, enabled by default).
- **Event effects:** War spawns multiple random enemy waves and broadcasts a global notification. Ambush spawns a random faction wave (bandits in town ambushes) with optional notification. Wanderer spawns a single random wanderer enemy.

</details>

</details>

<details>
    <summary>Party Wealth & Enemy Gear Scaling</summary>

Scenario enemies can be equipped based on your party’s wealth, making early encounters less unfair while keeping progression meaningful.

<details>
    <summary>Simple</summary>

- When enabled, spawned scenario enemies can receive gear based on your party’s total wealth.
- The mod calculates party wealth from players in the lobby and their inventory total value (silver/value).
- Poorer parties tend to face less expensive enemy loadouts.
- Richer parties can face better-equipped enemies.

</details>

<details>
    <summary>Advanced</summary>

- **Gold/silver wealth calculation:** The party budget is calculated by summing `Inventory.TotalValue` for every player currently in the lobby. This gives a single party wealth number used as the equipment budget reference.
- **Equipment budgeting:** When spawning scenario enemies, the mod uses that party wealth budget to pick gear. Weapons, armor, and bags are selected from available equipment pools within price constraints, aiming to fit the budget while avoiding over-equipping poor parties.
- **Fairness goal:** The system is designed to smooth early-game difficulty spikes from random scenarios by aligning enemy gear quality with party progression/resources.
- **Config control:** `ScaleScenarioEnemiesPower` in the `Enemies` config section enables/disables party-wealth-based gear scaling for scenario enemies.
- **World enemy scaling:** Separate config options (`HasScalingEnemies`, `MinimumScaleEnemy`, `MaximumScaleEnemy`) control default world enemy scaling behavior. This is distinct from scenario enemy party-wealth gear budgeting.

</details>

</details>

<details>
    <summary>Skills, Enchanting & Mod Integration</summary>

The mod also changes progression and enchanting risk/reward, and exposes events for other mods.

<details>
    <summary>Simple</summary>

- **Enchanting:** You can require recipes, consume recipes, add success chance, and play success/failure audio.
- **Skills:** Killing enemies can grant weapon-type skills, expanding into other weapon/monster skills depending on progress.
- **Mod integration:** Other mods can react to enchanting, skill learning, and scenario events through Mods Communicator.

</details>

<details>
    <summary>Advanced</summary>

- **Enchanting rules:** Recipe requirement blocks enchanting when the recipe is missing. Recipe consumption removes the used recipe on success. Success chance can cause failure, and audio feedback can distinguish success/failure.
- **Skill learning:** On qualifying enemy kills, the mod can grant skills based on configured chance. It prioritizes weapon-related progression and can extend to other learnable skills after weapon skills are exhausted, including some monster skills that may be unbalanced or not fully intended for normal play.
- **Mods Communicator events:** The mod registers/publishes events for enchanting (before enchant, success, failure), skill learning, ambush, war, and wanderer spawning. This allows other mods to add custom behavior, loot, or balancing around these systems.

</details>

</details>

## How to change settings?

Currently all settings can be changed in `BepInEx\config\gymmed.outward_game_settings.cfg`. If you are mod pack creator you can use [outward mods communicator](https://github.com/GymMed/Outward-Mods-Communicator) to change values and rebalance gameplay.

## How to set up

To manually set up, do the following

1. Create the directory: `Outward\BepInEx\plugins\OutwardGameSettings\`.
2. Extract the archive into any directory(recommend empty).
3. Move the contents of the plugins\ directory from the archive into the `BepInEx\plugins\OutwardGameSettings\` directory you created.
4. It should look like `Outward\BepInEx\plugins\OutwardGameSettings\OutwardGameSettings.dll`
   Launch the game.

### If you liked the mod leave a star on [GitHub](https://github.com/GymMed/Outward-Game-Settings) it's free
