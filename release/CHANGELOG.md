# Changelog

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
