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

## Settings

| Setting | Default | What it does |
|---|---|---|
| `General / Enabled` | on | Off = the game's single list. At once. |
| `Sections / Order` | `WEAPONS, TOOLS, LIGHTS, UTILITY, FUN, OTHER` | The sections, top to bottom. OTHER is always last. At once. |
| `Sections / Overrides` | empty | Put an item where you want it: `Zap gun = TOOLS, Boombox = UTILITY`. A new section name makes a new section. At once. |

| `Terminal / WheelLines` | 3 | Lines per notch of the mouse wheel, on every terminal page. 0 = the game's own scrolling. At once. |
| `Terminal / SmoothScroll` | on | The page glides to its new place. Off = it moves at once. At once. |
| `Terminal / FitLongStoreLines` | on | A store line too long for the screen is shortened so it doesn't wrap. Only the screen changes. |

PageUp and PageDown move a screen; Shift, Ctrl, Alt and the F-keys no longer throw the page to the bottom.

All settings show in [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) if you have it.
