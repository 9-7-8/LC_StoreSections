# Changelog

## 0.5.4
- Code clean-up; no change in behaviour. (If the terminal's scrolling or page keys ever fail, the log now says so once instead of every frame.)

## 0.5.3
- Opening and paging through the store is lighter in big packs: what each item's model says about it (weapon, light, tool ...) is read once per lobby instead of every time the page is drawn. The sections come out the same.
- For mod makers: the example for using the API no longer finds it with `AccessTools.TypeByName`, which made every mod that copied it start about 0.4 s slower in a big pack. The README shows the fast way.

## 0.5.2
- No change in the game: the store is drawn exactly as in 0.5.1. The game test (Debug builds only) read only page 1 after typing STORE, which since 0.5.0 is the index of the sections, so it found no headings and no items. It now pages through with NEXT to the last page and checks the headings and items there, that page 1's index starts with MELEE, that NEXT reaches the last page, that no section heading appears twice, and that STORE ALL lists every vanilla item once too. Test only.

## 0.5.1
- **Ctrl+Right and Ctrl+Left turn the store's pages** while a store page is on the screen. Every page's footer says so ("Page 3/11. CTRL+LEFT/RIGHT: flip. STORE: sections."). Arrow keys alone do what they did, typing isn't touched, and a half-typed word stays after the page turns. NEXT, PREV, STORE 3 and STORE GUNS work as before. Setting: `Terminal / PageKeys`.
- **A section is never cut across two pages** unless it's too long for a page by itself: a section that doesn't fit on the rest of a page starts the next one. A section that is too long starts a fresh page and carries on with its heading and "(cont.)" (was "(more)"). Lines that wrap are still counted as the rows they take.

## 0.5.0
- **The store comes in pages that fit the screen.** A big modded store (72 items in one pack) is about 120 rows; the terminal shows 23, and typing a letter throws the page to the bottom, so the top half could only be read by scrolling back up. Now each page fits without scrolling, sections are kept whole where they fit, and lines are counted as the screen shows them (a long line that wraps counts twice).
- **New commands:** `store` shows page 1 (the header and the sections with their page numbers); `store 3`, `page 3` (or `3` alone on a store page); `next` and `prev`; `store guns`, `store silver`, `store upgrades`, `store decor` ... go to the page a section starts on (`store weapons` goes to MELEE); `store all` shows the whole list as one page, as before. Buy words, `info`, amounts and sales work from every page, and other mods' store lines are paged with the rest.
- Settings: `Terminal / StorePages` (off = one long page) and `Terminal / PageRows` (0 = worked out from the screen; lower it if a page's bottom is ever cut off).
- The wheel scrolling of 0.4.0 stays for every other long page (and `store all`).
- Fixed: the settings table in the README.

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
