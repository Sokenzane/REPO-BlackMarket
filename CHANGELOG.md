# Changelog

All notable changes to this mod are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the mod uses [Semantic Versioning](https://semver.org/).

## [1.7.6] - 2026-12-25

### Fixed
- The vendor and his trunk no longer stand where a door swings, on either side of it.

### Changed
- With [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0, the test commands are lines of its **F9** menu. Without it, the mod's own test menu works as before.

## [1.7.5] - 2026-12-25

### Changed
- New first line and introduction on the mod page. The mod itself is the same as 1.7.4.

## [1.7.4] - 2026-12-24

### Changed
- New on-screen texts: the game's own font, no more boxes, and your real key in yellow.
- The stock list sits on the right without a background. The item you picked is yellow and your credit pops when it changes.
- Aiming at an item says what the key does, the price, and how much credit is missing.
- The tray countdown is a thin bar near the crosshair.

## [1.7.3] - 2026-12-23

### Fixed
- The vendor no longer takes valuables that are in a C.A.R.T. parked at his tray, or that fall out of it. Only a valuable placed on the tray by hand counts.

### Changed
- The vendor now looks for corners and recesses, with a wall behind him and one at his side, away from the usual routes, passages between rooms and doors. If a level has no such corner, he stands against a wall, never in the open.

## [1.7.2] - 2026-12-22

### Fixed
- Test menu: when you are dead, the vendor now moves in front of your ghost or camera instead of next to your body.

## [1.7.1] - 2026-12-22

### Added
- The test menu lists the last commands used, across all the Sokenzane test menus.

### Changed
- The test menu has the same look as the other Sokenzane mods: same place, same layout, only the accent colour changes. Values and ON / OFF states line up on the right, and the panel scales with the screen height.

## [1.7.0] - 2026-12-21

### Added
- French translation. New `Language` setting (Auto, English, French) in "1. General": Auto follows the game's language. Local to each player and applied right away.
- In French, the option names in REPOConfig and the option descriptions in the config file are translated too.
- The host still sends the vendor's lines in English and each player's mod translates them, so mixed languages and players still on 1.6.0 work together.


## [1.6.0] - 2026-12-18

### Changed
- **New look for the vendor, "The Lock Keeper".** A crooked petrol-blue hood with a rolled, stitched edge over a black face where only his eyes show. Rust scarf, long split coat with patches and a torn hem, brass arms and legs with hazard-striped cuffs. His leather pack carries a bedroll, two exhaust pipes, a pressure gauge and a big keyhole lock, and the same keyhole shows up on his belt buckle and on the tray. The lantern hangs from a pinned handle under a wider rain cap. About 59,600 triangles, one 1024 texture.
- He no longer puts his arm through the lid. To point at the item you picked, and when he hands over a deal, he reaches over the top of the lid and points down at it. His resting hands sit a little higher on the lid edge.
- **The weapon moved from the lid to the trunk.** The four goods now stand in one row: weapon, drone, health pack, grenade (from your left). The weapon lies flat, pointing at you, whatever way the item's model stands. On the lid it used to stick out and look like it was sitting on top of the other goods.
- "Other" goods (`SellOther`, off by default) now hang flat inside the lid, where the weapon used to be.

### Notes
- The new model was made by GPT-6.3 Astra (OpenAI) through Codex. The AI disclosure in this README and the assembly metadata say so.
- No gameplay or network change: 1.6.0 plays fine with players still on 1.5.x.

## [1.5.1] - 2026-12-16

### Changed
- New icon, in the shared look of the Sokenzane mods (3D render on a hazard-striped plinth, with the (S) stamp).
- The README links to the [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/), now released (it was called Dev Hub).

No gameplay change.

## [1.5.0] - 2026-12-16

### Notes

- AI disclosure added to the README and to the assembly metadata, as Thunderstore asks. The README no longer links to Dev Hub, which is not released yet.

### Changed
- **Buying works with credit now.** Valuables left on his tray (3 s countdown, pick it up to cancel) become team credit for the level. Several valuables add up. Then look at an item, press E to pick it, and E again to buy it. Leftover credit is lost when the level ends.
- The panel shows the team credit, and prices you cannot afford are dimmed. The prompt under the crosshair says Pick or Buy, the credit, and how much is missing.
- Players without the mod can still pay into the credit, but only players with the mod can buy.
- Network protocol 3: players with the mod need 1.5.0 on both sides.
- Dev menu: "Turn the valuable I hold into credit", "Give the team $10K credit", "Buy my picked item now".

## [1.4.1] - 2026-12-16

### Changed
- He waits in the dark: his lantern only lights up when you come within 6 m (`LanternWakeDistance`). It sputters alight, then dies out slowly when you walk away. From afar you only see his eyes.
- Darker hood and coat, and a weaker, shorter lantern light (`LanternBrightness` 1.3, `LanternReach` 6 m; these replace `LanternIntensity` and `LanternRange`), so his face stays a mass of shadow.
- The item you picked now gets a spinning teal ring and a small diamond floating above it. The amber ring only shows what you are looking at.

## [1.4.0] - 2026-12-16

### Changed
- **New vendor, remade from reference sheets.** A tall, hunched drifter in R.E.P.O. style: a long patched coat with a torn hem and back vent over a green tunic, wrapped waist and two belts with pouches and keys, a thick knitted scarf with fringed ends, a pointed hood with round glowing eyes, brass mechanical arms with hazard-striped cuffs and riveted shoulder plates, brass mechanical legs, and a leather rucksack with a bedroll, copper pipes with a valve wheel, a pressure gauge, a canteen, a cable coil and keys.
- He stands taller and has longer arms, so he rises above his trunk instead of hiding behind the lid.
- His trunk looks like an old metal case with a red lining.
- About 70k triangles, one 1024 texture.

## [1.3.1] - 2026-12-16

### Fixed
- The sculpted model's texture failed to load in game (the vendor showed up grey and half built, with errors in the log every frame).

### Changed
- His pack now carries a birdcage, a clock, an umbrella and a string of bottles above his head.

## [1.3.0] - 2026-12-15

### Changed
- **New sculpted vendor model**, made in Blender and baked to one painted texture (about 99k triangles, embedded in the DLL): a deep pointed cowl with a heavy brow that keeps his face in shadow and a long floppy tip with a little bell, a thick robe with real folds and a tattered hem, a ragged mantle, a mustard scarf, a belt with pouches, a bottle and a bell, a peddler's pack (frame, fat sack, rolled rug, pot and pan), bell sleeves with bandaged wrists, big knuckled hands with dark nails.
- His trunk, lid, folding legs, gauge, lantern and pole and the brass tray are remodelled the same way (bevelled planks, brass corners, studs, straps and buckles, tufted velvet).
- Eyes and grin sit on the black void inside the new hood. All animations are unchanged.

### Added
- Setting `SculptedModel` (on by default, personal): off brings back the 1.2.0 look.

## [1.2.0] - 2026-12-15

### Added
- **Pick what you buy.** Look at an item on his trunk and press Interact (E): a brass ring lights under it and he points at it. Press again to unpick. Without a pick he still gives the best item your valuable pays for. Players without the mod cannot pick.
- **Drop tray with a countdown.** Put a valuable on the round brass tray in front of him: the tray lamps light one by one, the gauge on his trunk ticks, and after 3 seconds (`ConfirmSeconds`) the deal is done. Pick the valuable up to cancel. Bought items appear on the tray.
- On-screen pick prompt and "DEAL IN 2.4" countdown, picked item marked in the stock panel.
- Sounds: gauge ticks, a cash bell on a deal, a knock when he refuses.
- Settings `ConfirmSeconds`, `SettleSeconds` (replaces `RestSeconds`), `ShowRealItems`, `PickReach`.

### Changed
- **The vendor is completely redone.** Custom procedural meshes instead of plain primitives: a hunched figure in a patched, ragged robe with deep folds, a mantle, a sack and bedroll on his back, a deep pointed hood over a black void with almond amber eyes and a grin that shows when he snickers, long bony fingers, belt with pouches and keys. Procedural cloth, wood, leather and brass textures.
- His goods are on an open display trunk on folding legs, with **the real item models** on red velvet, paper price tags, a "NO REFUNDS" lid and a gauge. The weapon hangs inside the lid.
- The lantern now swings from a crooked pole clamped to his trunk (still his only light), with dust motes drifting in its glow.
- Animation: breathing, sway, head and eyes following you, hands rubbing or fingers drumming on the lid, pointing at your pick, shoulders shaking when he snickers, a snatch when he takes your loot, a head shake when he refuses.
- He needs a bit more room (trunk and tray in front of him), so he picks his corner with that in mind.
- Sync message (event 160) is now version 2: everyone with the mod needs 1.2.0.

## [1.1.0] - 2026-12-15

### Added
- Dev menu listed in the optional Sokenzane Dev Hub (public `DevHubEntry` class).

### Changed
- Dev menu key is now **F7** by default: F8 already shows or hides the Taxman Contracts board. `DevMenuKey` is picked from a list, shown as a selector in REPOConfig.

## [1.0.0] - 2026-12-15

### Added
- A shady vendor hides in a dark corner of each level, far from the truck, and moves every level.
- He is a hooded figure with glowing amber eyes, a flickering lantern on the floor (his only light) and an open suitcase showing his goods. He follows you with his gaze and snickers when you come close.
- Up to four items for sale (grenade, potion, drone, weapon), picked from the game's shop, at random prices from 50% to 180% of the shop price.
- Drop a valuable on his suitcase: he takes it and hands over the most expensive item it pays for. No change. If it pays for nothing, he refuses it.
- One deal in ten comes with a surprise: a lit explosive grenade next to your goods.
- Bought items are added to your purchases and come back in the truck next level (can be turned off).
- Stock panel with prices and his lines on screen when you stand near him.
- Host-only rules: players without the mod still get their items (they just don't see the vendor).
- Developer / test menu (off by default, host only, F8): bring the vendor to you, move him, restock, force a deal or a trap, beacon, live stock with real shop prices.
