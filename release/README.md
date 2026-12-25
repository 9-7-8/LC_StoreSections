# Store Sections

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_StoreSections/blob/HEAD/LICENSE)

**Scrolling through forty modded items to find a shovel?** Store Sections puts the terminal store in order: the weapons
come first, then everything else under clear headings, in pages that fit the screen.

```
MELEE:
* Shovel  //  Price: $30

GUNS:
* Zap gun  //  Price: $400

EXPLOSIVES & TRAPS:
* Stun grenade  //  Price: $30   (20% OFF!)

TOOLS:
* Extension ladder  //  Price: $60
...
```

## What you get

- **Headed sections:** MELEE, GUNS, EXPLOSIVES & TRAPS, TOOLS, LIGHTS, UTILITY, FUN, and OTHER last, then VEHICLES.
  Empty sections aren't shown.
- **Modded items too.** It looks at what an item is (a shovel, a gun, a flashlight, a ladder...), at the item slots of
  ReservedItemSlotCore if you have it, and at its name.
- **Pages that fit the screen.** A big modded store comes in pages short enough to read without scrolling. Page 1
  lists the sections and the page each one is on. A section is only cut across pages when it's too long for one.
- **Easy to turn.** `next`, `prev`, `store 3`, `store guns`, or **Ctrl+Right** and **Ctrl+Left**. `store all` gives
  the whole store as one long page.
- **Better scrolling on every terminal page.** The mouse wheel moves 3 lines a notch, PageUp and PageDown move a
  screen, and Shift, Ctrl, Alt and the F-keys don't throw the page to the bottom.
- **Nothing else changes.** Buy words, prices and sales work as before from any page, and the store's own item order
  is untouched, so saves and other mods aren't affected.

## What it needs

- Lethal Company v81 and [BepInEx 5](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/).
- **Client-side.** It changes only your own terminal. Nobody else in the lobby needs it.
- Works with ReservedItemSlotCore and [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/)
  (settings in game). Other mods can add their own sections: Company R&D, Company Armor, Pegasus, Silver Bars, Swimming
  Lessons, Trail Lines and No Deadly Jumps do.

## Settings

In the BepInEx config (`nine78.storesections.cfg`) or LethalConfig's menu.

| Setting | Default | What it does |
|---|---|---|
| `General / Enabled` | on | Off = the game's single list. |
| `Sections / Order` | `MELEE, GUNS, EXPLOSIVES, TOOLS, LIGHTS, UTILITY, FUN, OTHER` | The sections, top to bottom. OTHER is always last. |
| `Sections / Overrides` | empty | Put an item where you want it: `Zap gun = TOOLS, Boombox = UTILITY`. A new section name makes a new section. |
| `Terminal / StorePages` | on | The store in pages that fit the screen. Off = one long page. |
| `Terminal / PageKeys` | on | Ctrl+Right / Ctrl+Left turn the store's pages. |
| `Terminal / PageRows` | 0 | Rows the screen shows at once. 0 = worked out from the screen. Lower it if a page's bottom is cut off. |
| `Terminal / WheelLines` | 3 | Lines per notch of the mouse wheel. 0 = the game's own scrolling. |
| `Terminal / SmoothScroll` | on | The page glides to its new place. |
| `Terminal / FitLongStoreLines` | on | A store line too long for the screen is shortened so it doesn't wrap. |

## Install

Download the zip from the [releases page](https://github.com/9-7-8/LC_StoreSections/releases) and import it in your mod
manager (r2modman or Gale: import local mod), or copy the zip's `BepInEx` folder into the game folder.

## Known limits

- Ship upgrades and decor are separate lists on the store page. They are paged with the rest but not sorted.
- TerminalFormatter draws its own store page, so the sections are not expected to show with it (not tested).
- An item it can't place goes in OTHER. Use `Sections / Overrides` to move it.

## Testing

The sorting has run in automated game tests in a modpack. The page cutting passes its offline test on a 72-item store.
The pages, the Ctrl keys and the wheel scrolling have been checked in code but not yet in a recorded game run. Not yet
played with a second player.

## Licence

[GPL-3.0](https://github.com/9-7-8/LC_StoreSections/blob/HEAD/LICENSE).

Mod authors: the public API for adding your own section is in
[DEVELOPERS.md](https://github.com/9-7-8/LC_StoreSections/blob/HEAD/DEVELOPERS.md).
