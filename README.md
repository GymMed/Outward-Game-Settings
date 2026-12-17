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

<details>
    <summary><strong>What's new in 1.3.0 (highlights)</strong></summary>

- **Foggy Spirits atmosphere overhaul:** living fog that thickens/clears over in-game time, with denser distance mist, optional depth blur, and optional region-tinted fog colors.
- **Smoother season flow:** smoother transitions between custom seasons (including into/out of Foggy Spirits) and configurable season timers.
- **More encounter variety:** custom SL character waves (from OGS/SL packs), wave weights, and a DEBUG key to cycle/spawn custom waves.
- **More loot variety:** new custom Bandit and Ghost loot tables.
- **Quality-of-life/config:** live fog config apply, apply-now action, and global reset-to-defaults maintenance option.

<details>
    <summary>Foggy Spirits fog details (regions, colors, blending)</summary>

**How it works**
- Fog density changes over in-game time (not instant pop-in), including after sleep/time jumps.
- Foggy Spirits uses distance fog + sky occlusion so far terrain/sky can fade into mist while nearby play space stays readable.
- Optional depth blur softens distant fog more than near/player space (camera-distance aware).
- When seasons change (including abrupt time/season changes), fog/blur/sky visuals blend smoothly over in-game minutes instead of snapping.

**Area tint colors (optional)**
- Config: `Fog Quality - Custom Seasons > EnableFoggySpiritsAreaFogColors` (default: `true`).
- Tints apply only during **Foggy Spirits**. The game picks a palette based on the **current region** and blends mist color smoothly during fog transitions.
- Blending detail: when a new fog tint target is chosen, color transitions from the *currently displayed* fog color to the new target (no sudden snap). The **Default** mist palette is always included, so regional tints blend with normal fog instead of fully replacing it.

**Current region palettes**
| Region / Area | Possible Foggy Spirits tint palettes |
|---|---|
| Hallowed Marsh, Monsoon | Default mist, Marsh Green |
| Chersonese (Cierzo Village/Cierzo Outside), Harmattan, Antique Plateau | Default mist, Purple-Blue, Dark Red |
| Abrassar, Levant, Abrassar dungeons | Default mist, Sand Orange, Sand Yellow |
| Enmerkar Forest (Berg/Emercar) | Default mist, Cyan-Sky, Soft Pink |
| Caldera, New Sirocco | Default mist, Caldera Red, Ash Black |
| Other areas | Default mist (no extra regional tint yet) |

**Fog settings**
- BepInEx config sections: `Fog Quality - Core`, `Fog Quality - Custom Seasons`, `Fog Quality - Blur`, `Fog Quality - Debug`.
- Use `Fog Quality - Core > ApplyFogSettingsNow` to apply edits immediately.
- Use `Maintenance > ResetAllConfigsToDefaults` if you want to return all mod configs to defaults.

<div align="center">
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/main/preview/images/dense-fog.png" alt="Foggy Spirits dense fog" width="49%"/>
  <img src="https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/main/preview/images/fog-clears-up.png" alt="Foggy Spirits fog clearing" width="49%"/>
</div>

</details>
</details>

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

Spawns a random faction group. This is the only combat scenario that can happen in towns, and town ambush checks roll at night (20:00-04:00).<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/ambush.png)

</details>

<details>
    <summary>Wanderer Encounter Scenario</summary>

Spawns random faction enemy.<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/wanderer.png)

</details>

<details>
    <summary>Enemy Factions</summary>

There are 4 built-in factions that can spawn and fight: Troglodytes, Bandits,
Ghosts and Skeletons. They can use skills.

You can also add your own custom SL_Character waves (see "Custom SL Character Waves" below).

</details>

<details>
    <summary>Wave Chances (Weights)</summary>

You can change how often each built-in wave type appears.

Config section: `EnemyWaves` in `BepInEx\config\gymmed.outward_game_settings.cfg`

- `UseWeightedWaveSelection` - Use weights instead of equal chances.
- `BanditsWaveWeight` (default: `12.5`)
- `TroglodytesWaveWeight` (default: `25`)
- `SkeletonsWaveWeight` (default: `25`)
- `GhostsWaveWeight` (default: `25`)

The numbers do not need to add up to 100. Bigger number = more common. `0` disables that wave.

Custom waves you create have their own `Weight` in `CustomWaveCharacters.xml` (see "Custom SL Character Waves" below).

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

_Custom drop tables apply to Troglodytes, Skeletons, Bandits, and Ghosts when `IncludeEnemyDropTables` is enabled. Weapons are handled by weapon-drop rules/policy, not by guaranteed weapon entries in these tables. `ExcludeSilverFromDropTables` removes silver entries from these tables._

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

| Enemy Type | Guaranteed Drops | Random Drops / Notes |
|---|---|---|
| Bandit (Lieutenant-style table) | - | 2-3 rolls (no no-drop): Bandages 5.43%, Linen Cloth (1-3) 16.3%, Travel Ration 10.87%, Waterskin 1.09%, Jerky 8.15%, Dry Mushroom Bar 8.15%, Bread 8.15%, Salt 8.15%, Antidote 4.35%, Scavenger Mask 1.63%, Scavenger Coat 1.63%, Scavenger Boots 1.63%, Padded Armor 1.63%, Padded Helm 1.63%, Padded Boots 1.63%, Tripwire Trap 4.35%, Spikes – Iron 4.35%, Silver (4-6) 10.87%. Equipped weapon drops are handled by weapon-drop rules/policy. |

</details>

<details>
    <summary>Ghosts</summary>

| Variant (one random per spawn) | Guaranteed Drops | Random Drops / Notes |
|---|---|---|
| Purple Ghost | - | 1 roll: Ghost's Eye 40%, Mana Stone 40%, Blue Sand 8%, Small Sapphire 12%. |
| Red Ghost (mana/relics, no Ghost Eyes) | - | 1 roll: Mana Stone 47.62%, Blue Sand 14.29%, Medium Ruby 14.29%, Occult Remains 23.81%. |
| Red Ghost (varnishes, no Ghost Eyes) | - | 1 roll, 42.86% no-drop: Dark Varnish 14.29%, Bolt Varnish 14.29%, Fire Varnish 14.29%, Ice Varnish 14.29%. |

Ghosts do not drop their original hardcoded weapons. Legacy-weapon drop settings can still control legacy weapon drops by faction policy.

</details>

</details>

</details>

<details>
    <summary>Custom SL Character Waves (Your Own Waves)</summary>

You can create your own wave types with your own `SL_Character` enemies.

This works with:
- normal SideLoader `SL_Character` XML files
- characters from other SL packs/mods (by UID)
- `SL_Character` derived classes from SideLoader Expansion Pack (SEP) *(SEP is optional, not required)*

You can create **multiple waves** (for example: "Mage Wave", "Warrior Wave").

### Easy setup (recommended)

1. Start the game once with Outward Game Settings installed.
2. Open this file:
   `BepInEx\config\OutwardGameSettings\CustomWaveCharacters.xml`
   (OGS creates an example file automatically if it does not exist.)
3. Add your own wave. Example:

```xml
<CustomWaveManifest>
  <Waves>
    <CustomWaveDefinition Id="MyMagesWave"
                          Enabled="true"
                          Weight="12.5"
                          MinEnemies="2"
                          MaxEnemies="2"
                          MinRadiusSpawn="20"
                          MaxRadiusSpawn="40"
                          NotificationMessage="Mages are ambushing!"
                          EnemyNamePrefix="Mage Ambusher">
      <Characters>
        <CustomWaveCharacterDefinition Id="mage_1"
                                       Enabled="true"
                                       Weight="1"
                                       SourceType="RegisteredUid">
          <SourceUid>PUT_SL_CHARACTER_UID_HERE</SourceUid>
          <Name>Mage</Name>
        </CustomWaveCharacterDefinition>
      </Characters>
    </CustomWaveDefinition>
  </Waves>
</CustomWaveManifest>
```

4. Save the file and restart the game.

### What the settings mean (simple)

- `Weight` (on wave) = how often this wave appears.
- `MinEnemies` / `MaxEnemies` = how many enemies spawn in this wave.
  - same number = predictable count (example: `2` and `2`)
  - different numbers = random count in that range
- `MinRadiusSpawn` / `MaxRadiusSpawn` = how far from you enemies can spawn.
- `Weight` (on character) = if a wave has multiple characters, this controls which one is picked more often.

### Where to get characters from

#### Option A: Use UID from another SL pack/mod (easy with SEP packs)

- Set `SourceType="RegisteredUid"`
- Put the SL_Character UID in `<SourceUid>...</SourceUid>`

#### Option B: Put SL_Character XML file in OGS SideLoader folder

1. Put your `.xml` file into:
   `BepInEx\plugins\OutwardGameSettings\SideLoader\Characters\`
   (create the `Characters` folder if it does not exist)
2. Use it in manifest like this:

```xml
<CustomWaveCharacterDefinition Id="warrior_1" Enabled="true" Weight="1" SourceType="File">
  <SourceFile>MyWarrior.xml</SourceFile>
  <Name>Warrior</Name>
</CustomWaveCharacterDefinition>
```

You can use both UID and file sources in the same wave or in different waves.

### Important notes

- OGS gives each spawned copy a new unique ID, so copies do not collide.
- OGS keeps the original SL_Character behavior (AI/stats/items/visuals) as much as possible. This helps custom/SEP characters work.
- If you use file source, editing the file changes future spawns.
- If you use UID source from another mod, that mod owns the character template.
- DEBUG builds include a `Spawn Custom SL Wave` keybinding to cycle/spawn configured custom SL waves for testing.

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

Cloudy mist season that makes navigation harder. Fog density changes over in-game time (smooth thickening/clearing), can tint by region, and can use optional depth blur for distant mist. Season/fog visuals transition smoothly (including when weather/season changes).

<details>
    <summary>Foggy Spirits details</summary>

- Fog thickens and clears gradually during the season (hourly/game-time driven), including after sleep/time jumps.
- Distance fog and sky occlusion can hide far terrain/sky for immersion, while nearby space stays readable.
- Optional regional fog tints (Foggy Spirits only): Marsh/Monsoon green; Chersonese/Harmattan/Antique Plateau purple-blue + dark red; Abrassar/Levant sand orange + sand yellow; Enmerkar Forest (Berg/Emercar) cyan-sky + soft pink; Caldera/New Sirocco caldera red + ash black. Default mist is always included so tints blend naturally.
- Optional depth blur adds atmosphere to distant fog (configurable in `Fog Quality - Blur`).
- Configs: `Fog Quality - Core/Custom Seasons/Blur/Debug`, `ApplyFogSettingsNow`, and `Maintenance.ResetAllConfigsToDefaults`.

</details>
<br>
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/foggy-spirits.png)
![Picture](https://raw.githubusercontent.com/GymMed/Outward-Game-Settings/refs/heads/complex/preview/images/default-color-fog.png)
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
- Location matters: wars happen in open world, ambushes can happen in towns (at night, 20:00-04:00), and wanderers can appear in eligible areas.
- You can disable enemy scenario spawns in towns/cities in config (enabled by default).

</details>

<details>
    <summary>Advanced</summary>

- **Event types:** War, Ambush, Wanderer. Each event has its own independent chance accumulator and can be enabled/disabled in config.
- **Cycle chance:** Config values are expressed as a chance to get at least one event within a cycle window (War: 7 days / 168 hourly checks, Ambush: 3 days / 72 checks, Wanderer: 2 days / 48 checks).
- **Per-check chance conversion:** The configured cycle chance is converted into a base hourly chance so that repeated hourly checks produce the intended probability over the full cycle.
- **Pity accumulator:** Every hourly check adds the base hourly chance to that event’s accumulator (clamped so it never exceeds certainty). A random roll is compared against the accumulator. On success, the event fires and the accumulator resets; on failure, the accumulator remains and increases future odds.
- **Skipped-time simulation:** If game time jumps or hours are missed (sleep/travel/time changes), the system simulates passed hours by increasing accumulators without spawning events for those missed checks. This keeps event probability fair over time.
- **Location/time rules:** Town/city areas do not trigger wars. In towns/cities, ambush checks are only rolled at night (20:00–04:00); during 04:00–20:00 the ambush chance is only accumulated. Open-world areas can roll War, Ambush, and Wanderer. Other non-town areas roll Ambush and Wanderer. Town/city scenario spawns can be disabled with `AllowEnemyScenariosInTowns` (Enemies config, enabled by default).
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
- **Config control:** `ScaleScenarioEnemiesPower` in the `Enemies` config section enables/disables party-wealth-based gear scaling for scenario enemies (gear/power, not size).
- **Enemy size scaling:** Separate config options (`HasScalingEnemies`, `MinimumScaleEnemy`, `MaximumScaleEnemy`) control random enemy size scaling (size only). This is different from party-wealth gear scaling.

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
