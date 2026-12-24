# Store Sections

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_StoreSections/blob/HEAD/LICENSE)

**Scrolling through forty modded items to find a shovel?** Store Sections puts the terminal store in order: the weapons
come first, then everything else under clear headings.

```
WEAPONS:
* Shovel  //  Price: $30
* Stun grenade  //  Price: $30   (20% OFF!)
* Zap gun  //  Price: $400

TOOLS:
* Extension ladder  //  Price: $60
...
```

## What it does

- **Headed sections:** WEAPONS, TOOLS, LIGHTS, UTILITY, FUN, and OTHER last. Empty sections aren't shown.
- **Modded items too.** It looks at what an item is (a shovel, a knife, a gun, a flashlight, a ladder...), at the item
  slots of ReservedItemSlotCore if you have it, and at its name.
- **Nothing else changes.** Buy words, prices and sales work exactly as before, and the store's own item order is
  untouched, so saves and other mods aren't affected.
- **Only your own terminal.** Nobody else in the lobby needs it.
- **Other mods can add their own sections** (Silver Bars, Pegasus, Company R&D do), and put their items in the usual ones.
- **Pages that fit the screen** (0.5.0). A big modded store doesn't fit on the terminal, so it comes in pages, each
  short enough to read without scrolling. Page 1 lists the sections and the page each one is on. A section is never
  cut across two pages unless it's too long for a page by itself (then it carries on as "NAME (cont.)"). 0.5.1:
  **Ctrl+Right and Ctrl+Left** turn the pages, and each page's footer says so.

## Store commands

| Type | What you get |
|---|---|
| `store` | Page 1: the store's header and the sections, with the page each starts on. |
| `store 3` (or `page 3`) | Page 3. While a store page is up, `3` alone works too. |
| **Ctrl+Right** / **Ctrl+Left** | The next or the previous page (0.5.1). What you've half typed stays. |
| `next` / `prev` | The next or the previous page (also `store next`, `store more`, `store prev`, `store back`). |
| `store guns`, `store silver`, `store upgrades`, `store decor` ... | The page that section starts on: any section's name as page 1 shows it, or a word of it. `store weapons` goes to MELEE. |
| `store all` | The whole store as one long page, as before (scroll with the wheel). |

Buying works as always from any page: `shovel`, `buy shovel`, `shovel 4`, `info shovel`. Each page ends with a line
that says which page it is and which keys turn it, for example `Page 3/11. CTRL+LEFT/RIGHT: flip. STORE: sections.`

```
SECTIONS (type STORE and a name or a page):
MELEE..........2 GUNS...........2 EXPLOSIVES.....2
ARMOR..........3 TOOLS..........3 LIGHTS.........4
UTILITY........5 FUN............6 SILVER.........7
VEHICLES.......8 UPGRADES.......9 DECOR.........10

Page 1/10. CTRL+RIGHT or NEXT: page 2.
```

## Settings

| Setting | Default | What it does |
|---|---|---|
| `General / Enabled` | on | Off = the game's single list. At once. |
| `Sections / Order` | `MELEE, GUNS, EXPLOSIVES, TOOLS, LIGHTS, UTILITY, FUN, OTHER` | The sections, top to bottom. OTHER is always last. At once. |
| `Sections / Overrides` | empty | Put an item where you want it: `Zap gun = TOOLS, Boombox = UTILITY`. A new section name makes a new section. At once. |
| `Terminal / StorePages` | on | The store in pages that fit the screen (see above). Off = one long page. From the next time the store is opened. |
| `Terminal / PageKeys` | on | Ctrl+Right / Ctrl+Left turn the store's pages, and the footer says so. Arrow keys alone are unchanged. At once. |
| `Terminal / PageRows` | 0 | Rows the screen shows at once, for the pages. 0 = worked out from the screen (23 on the game's terminal). Lower it if a page's bottom is cut off. |
| `Terminal / WheelLines` | 3 | Lines per notch of the mouse wheel, on every terminal page. 0 = the game's own scrolling. At once. |
| `Terminal / SmoothScroll` | on | The page glides to its new place. Off = it moves at once. At once. |
| `Terminal / FitLongStoreLines` | on | A store line too long for the screen is shortened so it doesn't wrap. Only the screen changes. |

PageUp and PageDown move a screen; Shift, Ctrl, Alt and the F-keys no longer throw the page to the bottom.

All settings show in [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) if you have it.
