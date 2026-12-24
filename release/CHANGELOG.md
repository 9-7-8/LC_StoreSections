# Changelog

## 0.4.0
- **Smooth terminal scrolling.** The mouse wheel moves the terminal 3 lines per notch on every page, long or short, and the page glides there instead of jumping. Before, the wheel went to the screen's text box, which moves a share of the whole page per notch, so the longer the store got, the further each notch threw it. PageUp and PageDown move a screen. Settings: `Terminal / WheelLines` (0 = the game's own scrolling) and `Terminal / SmoothScroll`.
- **Keys that type nothing don't throw the page to the bottom.** The game jumps to the bottom on any key press (to show the line being typed); Shift, Ctrl, Alt, the F-keys and PageUp/PageDown no longer do. Typing still does.
- **Long store lines fit the screen.** The screen holds about 51 characters a line; a longer item line (a long name, or one on sale) wrapped, and its end sat at the start of the next line. Now such a line is shortened until it fits ("Price: $" becomes "$" if needed, or the price goes on an indented line below). Lines that fit are unchanged, and other mods still see the game's exact lines. Setting: `Terminal / FitLongStoreLines`.

## 0.3.0
- **WEAPONS is now three sections**, in the same place: MELEE (shovels, knives, the Jailbird, hammers, crowbars, axes ...), GUNS (shotguns and shells, the zap gun, rifles, rays ...) and EXPLOSIVES & TRAPS (grenades, mines, the stun grenade, scare horns, stasis mines ...). An end-game store had 30 weapons in one list. Mods and settings that name WEAPONS still work: those items are sorted into the three by their names (MELEE if nothing else fits). An Order setting that lists WEAPONS shows the three in its place.
- **The Cruiser gets a VEHICLES heading** after the item sections. Before, it could look like part of another mod's block (such as LCGoldScrapMod's gold store).

## 0.2.3
- Armor bought straight from the store (helmets, vests, plates, boots, harnesses ...) goes in the ARMOR section when another mod has made one (Company R&D does with Company Armor), otherwise in UTILITY.
- Lategame Upgrades' portable teleporters and Peeper are UTILITY.
- Sections with nothing in them stay hidden, for the usual sections and other mods' alike, and a section shows up as soon as something in it can be bought (research or an upgrade unlocking it), without a restart: the page is sorted afresh each time it's opened.

## 0.2.2
- Cutters (such as web cutters) are TOOLS, not WEAPONS, and the SCP Container is UTILITY. Cat food, the SCP-999 jar and the gold store's items stay in OTHER.

## 0.2.1
- Fewer items in OTHER: more modded items are recognised. By name: Jailbird and Pincers are WEAPONS; the Handlamp is LIGHTS; Night Vision Goggles, Medical Kit, Bandages, Productivity Autoinjector and Amnestics are UTILITY; the Blowtorch and Shift Controller are TOOLS; the Duck, Gentle Duck, Garfield Phone, Pickle On A Stick and Emergency Die are FUN. By words in their names too (pipe, pickaxe; med, bandage, heal, kit, injector, goggles; blowtorch, controller; phone, duck, dice ...), so similar items from other mods sort the same way.
- The log's summary line shows another mod's store line by its name only.

## 0.2.0
- A public API for other mods: `AddSection(id, heading, order)` for their own sections (placed among the built-in ones by
  order number), `SetSection` for the built-in sections too, `SectionOf(itemName)`, `AllSections()`, `HeadingOf(section)`,
  and the built-in ids as constants. Your own Sections/Overrides still win, and empty sections stay hidden.
- Store lines other mods add straight after the game's list (Company R&D's gear, Pegasus's hay) are now sorted into
  sections as well, instead of hanging below them.

## 0.1.1
- For other mods: `StoreSectionsMod.Api.SetSection(itemName, section)` puts a store item in a section of their choice (Silver Bars uses it for SILVER BARS). Your own Sections/Overrides still win; such a section comes after the ones in Sections/Order, above OTHER.

## 0.1.0
- First version: the terminal store's item list comes in headed sections, WEAPONS first, then TOOLS, LIGHTS, UTILITY and
  FUN, with OTHER last. Modded items are sorted too. Buy words, prices and sales work as before.
- Settings: `Sections / Order` (the sections, top to bottom) and `Sections / Overrides` ("Item name = SECTION").
