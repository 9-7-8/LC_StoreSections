# Changelog

## 0.1.1
- For other mods: `StoreSectionsMod.Api.SetSection(itemName, section)` puts a store item in a section of their choice (Silver Bars uses it for SILVER BARS). Your own Sections/Overrides still win; such a section comes after the ones in Sections/Order, above OTHER.

## 0.1.0
- First version: the terminal store's item list comes in headed sections, WEAPONS first, then TOOLS, LIGHTS, UTILITY and
  FUN, with OTHER last. Modded items are sorted too. Buy words, prices and sales work as before.
- Settings: `Sections / Order` (the sections, top to bottom) and `Sections / Overrides` ("Item name = SECTION").
