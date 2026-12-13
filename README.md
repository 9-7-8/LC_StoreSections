# Store Sections (developer notes)

Lethal Company v81 mod. GUID `nine78.storesections`. The player page is [release/README.md](release/README.md).

## How it works

### The store page (`StorePage.cs`)

v81's `Terminal.TextPostProcess(string, TerminalNode)` replaces `[buyableItemsList]` with one line per entry of
`buyableItemsList`: `"\n* " + itemName + "  //  Price: $" + (int)(creditsWorth * sale / 100f)`, plus
`"   (" + (100 - sale) + "% OFF!)"` when `itemSalesPercentages[k] != 100`.

- `TextPostProcess` prefix (`Priority.Last`): when the text has `[buyableItemsList]`, puts a start and end mark
  (`\u0002[storesections]`, `\u0003[/storesections]`) round it. The token itself stays, so the game and other prefixes
  still see it.
- `TextPostProcess` postfix (`Priority.First`): takes the game's lines between the marks, matches each to its item
  (`"* " + itemName + "  //  Price: $"`, first unused, longest name), puts them under `SECTION:` headings in
  `Sections/Order` order, and removes the marks (always, even when nothing was found between them).

Grouping the game's finished lines (rather than writing new ones) means:
- `buyableItemsList` is never touched, so buy indexes, `buyItemIndex` nodes, `itemSalesPercentages`, orders and mods
  that refer to items by index are unaffected;
- LethalLib 1.2.0's `On.Terminal.TextPostProcess` hook, which swaps in a list without removed shop items while the
  method runs, still works whichever side of it the Harmony patch ends up on;
- each line is the game's own text, so the price and the sale look as in vanilla, and mods that look for an item's line
  in the result (No Locked Doors' lockpicker hiding) still find it.

A list that isn't all `* ` lines (`[No items in stock!]`) is left alone. A line that matches no item goes in OTHER.
Errors fall back to the game's list. The sections are logged (`Store sections (N items): WEAPONS: ... | TOOLS: ...`)
whenever they change.

### The sections (`Sections.cs`)

First match wins:
1. `Sections/Overrides`: `Item name = SECTION`, comma- or semicolon-separated, case-insensitive on the name.
2. WEAPONS: the prefab (`GetComponentsInChildren<MonoBehaviour>(true)`) has `Shovel`, `KnifeItem`, `ShotgunItem`,
   `GunAmmo`, `StunGrenadeItem` or `PatcherTool` (or a subclass), or `Item.isDefensiveWeapon`.
3. ReservedItemSlotCore (soft, by reflection): `SyncManager.unlockableReservedItemSlots`, each slot's `slotName` and
   `reservedItemData` keys. `weapon`/`ammo` slots → WEAPONS (ReservedWeaponSlot's `weapons`, `ranged_weapons`, ammo),
   `light` → LIGHTS, `walkie`/`utility` → UTILITY. Read each time the page is drawn (the list fills on joining).
4. Other game parts: `FlashlightItem` LIGHTS; `ExtensionLadderItem`, `LockPicker`, `JetpackItem`, `SprayPaintItem`,
   `TetraChemicalItem`, `KeyItem` TOOLS; `WalkieTalkie`, `RadarBoosterItem`, `BeltBagItem` UTILITY; `BoomboxItem`,
   `WhoopieCushionItem`, `NoisemakerProp`, `SoccerBallProp` FUN.
5. Words in the class names of the prefab's modded parts and their base classes (split at capitals: `MeleeWeapon`,
   `ZapGun`), weapon words first. Unity and TMPro classes are skipped.
6. Words in the item's name.
7. OTHER.

Other mods (0.1.1): `StoreSectionsMod.Api.SetSection(string itemName, string section)` (`Api.cs`) is checked right after
`Sections/Overrides`; sections only named there go after `Sections/Order`'s, above OTHER. Silver Bars calls it by reflection
for its five bars (SILVER BARS).

Vehicles (`[buyableVehiclesList]`), ship upgrades and decor are separate lists on the page and aren't changed.

## Compatibility checked (in code)

- **Lategame Upgrades 3.14.3, Interactive Terminal API 1.3.3, TerminalApi 1.5.6, TerminalConflictFix 1.2.2:** none of
  them touch `TextPostProcess`, `buyableItemsList` or `itemSalesPercentages` (searched in their DLLs). LGU's upgrades
  are in its own `lgu` store (Interactive Terminal API), not on this page.
- **LethalLib 1.2.0:** see above. **DawnLib 0.9.27, LethalLevelLoader 1.7.13:** their `TextPostProcess` hooks are for
  the moons page.
- **TerminalFormatter** (not in the pack): it draws its own store page, so this mod's marks never reach it; any left
  over are removed.

## Building

`python -I tools/package_release.py` builds in Release and makes `release/Store_Sections-<version>.zip`. The csproj
expects the game's `Managed` folder and a profile with BepInEx; override `GameManaged`, `Profile` and `LethalConfigDll`
if yours are elsewhere. `tools/check_private.py` checks files for private names and paths.

## Testing

Built and checked in code; not run in the game yet.
