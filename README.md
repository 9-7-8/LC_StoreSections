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

Since 0.2.1, items known by name (`Sections.Known`: Jailbird, Pincers WEAPONS; Handlamp LIGHTS; Night Vision Goggles, Medical Kit,
Bandages, Productivity Autoinjector, Amnestics, SCP Container (0.2.2) UTILITY; Blowtorch, Shift Controller TOOLS; Duck, Gentle Duck, Garfield Phone, Pickle On
A Stick, Emergency Die FUN) come right after Overrides and the API, before step 2; and the word lists are longer. Store lines another mod
writes itself are sorted by Overrides, the API, the known names and then their words. Since 0.2.2, "cutter(s)" means TOOLS ahead of the weapon words. Since 0.2.3, armor words (armor, vest, helmet, plate, boots,
harness, gorget ...) mean ARMOR if another mod added that section (Company R&D does), else UTILITY; and `tele`, `portable`, `peeper`
are UTILITY (Lategame Upgrades' Portable Tele, Advanced Portable Tele, Peeper).

Empty sections: the page is regrouped every time it's drawn (`Terminal.TextPostProcess`), and a heading is only written when its
section has a line, so an empty section (built-in or added) never shows, and one appears the next time the page is opened after
something in it becomes buyable (research, upgrades), without a restart.

Since 0.3.0, WEAPONS is shown as MELEE (order 100), GUNS (110) and EXPLOSIVES (120, heading "EXPLOSIVES & TRAPS"); `Api.Melee`,
`Api.Guns`, `Api.Explosives` are new, and `Api.Weapons` (from another mod, the Overrides setting, ReservedItemSlotCore's weapon slots,
the game's weapon parts or the words) is sorted into the three: explosive/trap words (grenade, mine, trap, stasis, scare, stun,
bomb ...) EXPLOSIVES, gun words (gun, shotgun, shell, ammo, rifle, ray, smg, turret ...) GUNS, then the game's parts (StunGrenadeItem
EXPLOSIVES; ShotgunItem, GunAmmo, PatcherTool GUNS), then modded parts' class-name words, else MELEE. `Api.AllSections()` no longer
lists WEAPONS; an Order setting with WEAPONS gets the three in its place, and any of the three left out goes where WEAPONS was.
The game's vehicle lines (`[buyableVehiclesList]`, the Cruiser) are marked too and moved after the item sections under `VEHICLES:`
(with no vehicles, "[No items in stock!]" stays as the game writes it). The end-game test also lists them.

Debug test `--ss-endgame-test` (`SelfTest/EndgameTest.cs`, host, in the ship): unlocks every Company R&D project that sells
something (Api.SetLevel, put back afterwards; the game isn't saved), opens STORE, prints `SSE page = ...` for the page and
`SSE item = name -> section (mod)` per line, and fails on an empty heading, an OTHER item the tables know, or a section over 25
items. Last line `SSE RESULT PASSED|FAILED: ...`.
7. OTHER.

### The terminal's wheel (`TerminalScroll.cs`, 0.4.0)

The game's terminal (`Canvas/MainContainer/Scroll View`: a `ScrollRect`, Clamped, no inertia, `scrollSensitivity` 0.3,
holding `InputField (TMP)` with a ContentSizeFitter; read from the ship scene) scrolls through the UI. The pointer is over
the text (`raycastTarget` on), so the wheel event bubbles to the `TMP_InputField` first; for a multi-line field that has
its own `OnScroll`: `pos += (1 / lineCount) * delta * 1`, a share of the whole page per notch (further the longer the page),
computed inside a text area exactly as tall as the text (height − 13, the field is the text's height + 13), and the
`ScrollRect` behind it may not get the event. `Terminal.Update` also sets `scrollBarVertical.value = 0` (the bottom)
for five frames on any key press. No mod in the pack touches `scrollBarVertical` or the terminal's ScrollRect;
LethalScrollFix sets every `ScrollRect.scrollSensitivity` to 0.3 (the terminal's own value), so it changes nothing here.

While the terminal is in use (and `Terminal/WheelLines` > 0), a `Terminal.Update` postfix reads `Mouse.current.scroll`
(a notch is 120 or 1; both are taken as one), moves the page `WheelLines` lines per notch (line height = the text's
preferred height / line count) through `ScrollRect.verticalNormalizedPosition`, eased (`1 - exp(-18 dt)`), and PageUp /
PageDown a screen; prefixes skip `TMP_InputField.OnScroll` and `ScrollRect.OnScroll` for the terminal's own. An ease
stops as soon as anything else moves the page (the game's jump to the top on a new page or the bottom when typing, the
scrollbar). When the only keys pressed this frame type nothing (modifiers, F-keys, PageUp/Down, Insert, locks), the
game's jump to the bottom is undone (its `forceScrollbarCoroutine` stopped, the scrollbar value put back).

### Lines that fit (`LineFit.cs`, 0.4.0)

The screen's text is IBM 3270 (advance 48.6 at 90 pt) at 15.6 in a 433.9-unit box: 51 characters a line. A
`TextPostProcess` postfix (priority Last − 1), only while `Terminal.LoadNewNode` is drawing a page, shortens each
`* ...//  Price: $` line longer than that (width from the font and box at run time, 50 if unknown): separators to " // "
and "   (" to " (", then "Price: $" to "$", then the price on an indented line. A direct `TextPostProcess` call (other
mods' tests, Company R&D, No Locked Doors) gets the exact lines.

## Public API (for other mods)

`StoreSectionsMod.Api` (`Api.cs`). Use it as a soft dependency (`[BepInDependency("nine78.storesections", SoftDependency)]`)
and call it by reflection, so your mod works without Store Sections. Names and parameters won't change.

| Member | Since | What it does |
|---|---|---|
| `const string Weapons, Tools, Lights, Utility, Fun, Other` | 0.2.0 | The built-in section ids. |
| `void AddSection(string id, string heading, int order)` | 0.2.0 | Adds a section, or updates its heading and place (calling it again is fine). `heading` null = the id. `order`: WEAPONS 100, TOOLS 200, LIGHTS 300, UTILITY 400, FUN 500; OTHER is always last; `DefaultOrder` = 600 (after FUN). Built-in sections can't be changed. |
| `void AddSection(string id)` | 0.2.0 | `AddSection(id, id, 600)`. |
| `void SetSection(string itemName, string section)` | 0.1.1 | Puts an item (by its store name, case ignored) in a built-in or added section. |
| `string SectionOf(string itemName)` | 0.2.0 | The section the item would go in now; a name the game doesn't know is sorted by its words. Lets you put your item where it naturally fits. |
| `string[] AllSections()` | 0.2.0 | The section ids top to bottom, empty ones too. |
| `string HeadingOf(string section)` | 0.2.0 | The heading shown for a section. |

```csharp
var api = AccessTools.TypeByName("StoreSectionsMod.Api");
AccessTools.Method(api, "AddSection", new[] { typeof(string), typeof(string), typeof(int) })?.Invoke(null, new object[] { "PEGASUS", "PEGASUS", 600 });
AccessTools.Method(api, "SetSection")?.Invoke(null, new object[] { "Saddlebag", "PEGASUS" });
```

Rules: the player's `Sections/Overrides` win over the API; a section the player lists in `Sections/Order` is placed there;
added sections not listed go before the first listed section with a higher order number; sections only named by
`Overrides` or `SetSection` without `AddSection` go after those, above OTHER. Empty sections are hidden.

Lines another mod writes onto the page itself (not items in `Terminal.buyableItemsList`) are sorted too since 0.2.0, if
the mod adds them in a `TextPostProcess` prefix straight after `[buyableItemsList]` (`\n* name  //  Price: $n`, with
at most one blank line before each mod's lines). Such a line goes where `SetSection` put its name, else OTHER.

Used by: Silver Bars (SILVER BARS), Pegasus (PEGASUS), Company R&D (its gear into the built-in sections; COMPANY R&D and
ARMOR for the rest), Company Armor (without Company R&D: ARMOR, Web cutters in TOOLS; 0.3.2).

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

Built and checked in code; not run in the game yet. 0.4.0 in game: open STORE, scroll with the wheel top to bottom (3
lines a notch, smooth, every line readable), PageUp/PageDown, press Shift (the page stays), type (it goes to the bottom).
