<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-BlackMarket/main/icon.png" alt="" width="160">
</p>

# Black Market

**Adds a hooded merchant hiding in every level. Pay him in stolen loot, leave with a shop item, and hope he didn't rip you off.**

Look in the dark corners far from the truck. He is hunched under a patched, pointed hood, with a sack on his back and two amber eyes where a face should be. A lantern swings from a crooked pole over his open trunk, full of things that "fell off a truck". He rubs his long fingers together when you come close.

You buy right there, in the middle of the level, no need to wait for the shop. His prices are his own: sometimes a real bargain, sometimes a scam. And now and then, he slips you a little extra you did not ask for.

Works in solo and multiplayer. **Only the host needs the mod** to run him: deals go through the game's own networking. Players who also install it can see the vendor, his prices and the team's credit, and **choose and buy items**.

## How it works

1. **Find him.** He hides in a different spot every level, in the far half of the map. Look for two amber eyes in the dark.
2. **Pay first.** Leave a valuable on his round **brass tray** for 3 seconds. Its value becomes **team credit** for this level. What sits in a C.A.R.T. is safe.
3. **Buy.** Look at an item on his trunk and press **Interact** (E by default) to pick it, then **Interact** again to buy it.
4. **Watch out.** About one purchase in ten comes with a lit grenade. Run.

Prices go from **50% to 180%** of the shop price. Leftover credit is lost when the level ends.

<details>
<summary>The full guide: stock, credit, prices and traps</summary>

1. **Find him.** He sets up in a different spot every level, usually in the far half of the map, in a corner or a recess away from the main routes. Look for two amber eyes in the dark. His lantern only sputters alight when you come within a few metres, and he snickers.
2. **Check his stock.** His trunk shows the real items in a row on red velvet, each with a paper price tag. Stand near him and a list on the right shows them too. One item per category, picked from the game's shop:

   | Slot | Examples |
   |---|---|
   | Grenade | any grenade from the shop |
   | Potion | a health pack |
   | Drone | any drone |
   | Weapon | a melee weapon, a gun or a launcher |

3. **Pay first.** Put one or more valuables down on the round **brass tray** in front of his trunk and let go. The tray lamps light up one by one and the gauge on his trunk ticks: **3 seconds**, then he takes it and its value goes to the **team credit** for this level. Changed your mind? Pick the valuable up before the end. He never takes what is in a C.A.R.T., even parked right on his tray: valuables have to be placed by hand. Anyone can add to the credit, and everyone can spend it.
4. **Buy.** Look at an item on his trunk and press **Interact** (E by default) to pick it: a teal ring spins under it and his bony finger points at it. Press **Interact** again to buy it. If the credit covers the price, the item appears on his tray and the price comes off the credit. If not, he tells you how much you have and sneers. Leftover credit is lost when the level ends, so spend it.
5. **Watch out.** About one purchase in ten comes with a **surprise**: a lit explosive grenade lands next to your goods. You have a few seconds. Run.

Each item can only be bought once per level. Bought items count as purchases: they come back in the truck on the next level, like anything you buy in the shop.

Prices go from **50% to 180%** of the normal shop price, rolled again every level. There is no way to know if it is a good deal except knowing the shop prices yourself... or listening to what he says when you buy.

</details>

## Multiplayer

Only the host's mod decides anything. Players without the mod can pay but do not see the vendor and cannot buy.

<details>
<summary>Who sees and does what</summary>

- Only the host's mod decides anything: where he stands, his stock, his prices, the credit, the purchases and the traps.
- A player **without** the mod does not see the vendor (he is drawn by the mod), but can still pay: their valuable vanishes after a few seconds and adds to the team credit. They cannot buy: a teammate with the mod (the host at least) spends the credit for the team. The vendor has no collision, so nothing behaves differently for them.
- A player **with** the mod sees the vendor, his stock, the credit, the countdown and his lines, hears him, and can pick and buy items (the purchase is checked by the host). This needs version 1.5.0 or later on both sides.
- Everyone with the mod should use the same version: 1.2.0 changed the sync message, older versions do not see the 1.2.0 vendor.

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx. By hand, copy `BlackMarket.dll` into `BepInEx/plugins/`.

## Configuration

All settings live in `BepInEx/config/Sokenzane.BlackMarket.cfg`. With [REPOConfig](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/) installed you can change them from the in-game menu.

Rules are read **from the host**. Vendor look and sound settings are personal.

<details>
<summary>All settings</summary>

| Section | Setting | Default | What it does |
|---|---|---|---|
| General | `Enabled` | `true` | Turns the vendor on or off. |
| General | `SpawnChancePercent` | `100` | Chance that he shows up on a level. |
| Stock | `SellGrenades`, `SellHealth`, `SellDrones`, `SellWeapons` | `true` | Which slots his trunk can hold. |
| Stock | `SellOther` | `false` | Adds a slot for other gadgets (mines, trackers, tools, orbs). |
| Stock | `PriceMinPercent` / `PriceMaxPercent` | `50` / `180` | Price range, as a percentage of the shop price. |
| Trade | `TrapChancePercent` | `10` | Chance that a purchase comes with a lit grenade. |
| Trade | `TrapFuseSeconds` | `3.5` | Fuse of that grenade. |
| Trade | `SettleSeconds` | `0.5` | How long a valuable must lie still on the tray before the countdown starts. |
| Trade | `ConfirmSeconds` | `3` | Countdown before a valuable on the tray becomes credit. Pick it up before the end to cancel. |
| Trade | `KeepGoodsAfterLevel` | `true` | Bought items come back in the truck next level. Off: they only last for this level. |
| Vendor | `LanternReach`, `LanternBrightness` | `6`, `1.3` | His lantern. |
| Vendor | `LanternWakeDistance` | `6` | His lantern lights up only when you are this close (metres). From farther away, only his eyes glow. |
| Vendor | `SnickerEnabled`, `SnickerVolume`, `SnickerDistance` | `true`, `0.8`, `7` | His snicker. |
| Vendor | `ShowStockPanel` | `true` | The stock list on the right of the screen near him. |
| Vendor | `ShowRealItems` | `true` | Real item models on his trunk. Off: simple stand-ins. |
| Vendor | `SculptedModel` | `true` | Detailed sculpted vendor. Off: the older, simpler model. |
| Vendor | `PickReach` | `3` | How far you can be from an item to pick it. |
| Developer | `DevMenuEnabled`, `DevMenuKey` | `false`, `F7` | Test menu, see below. |

Keys are picked from a list (F1-F12, Insert, Home, numpad...), so REPOConfig shows them as a selector.

</details>

<details>
<summary>Language: English and French</summary>

The mod's texts come in English and French. Set `Language` in the "1. General" section of the config (or in REPOConfig): `Auto`, the default, follows the game's own language setting; `English` and `French` force one. It only changes your screen, so each player can pick their own, and it applies right away. In French, the option names in REPOConfig and the descriptions in the config file (what r2modman shows) are translated too; the keys in the file stay the same, so your settings carry over. The vendor's lines are translated on each player's screen, so a French player and an English player can share a lobby.

</details>

<details>
<summary>Developer menu (off by default)</summary>

Set `DevMenuEnabled = true`, then press **F7** in a level (host only; key configurable with `DevMenuKey`). With the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) 1.8.0 or later, the same commands are in its **F9** menu, next to those of the other Sokenzane mods.

Up/Down to pick, Enter to run:

- Bring the vendor in front of me
- Move the vendor to another corner
- Restock (new items and prices)
- Turn the valuable I hold into credit
- Next purchase is a trap
- Beacon over the vendor (purple light visible from afar)
- Snicker now
- Give the team $10K credit
- Buy my picked item now

It also lists his stock with the real shop price of each item.

</details>

## Compatibility

<details>
<summary>Other mods and network event</summary>

- Works alongside **Taxman Contracts** and **Cursed Valuables** (a cursed valuable is worth more, so it buys more). No Harmony patch, so it does not conflict with other mods' patches.
- Items added to the shop by other mods (through REPOLib) can show up on his trunk if their type fits a slot.
- Uses Photon event code 160 to show the vendor to modded clients.

</details>

## AI disclosure

This mod was made with the help of generative AI. The code, the icon and this README were made with **Claude**, Anthropic's AI model. Since 1.6.0, the vendor's 3D model and textures (made with Blender scripts) come from **GPT-6.3 Astra**, OpenAI's model, run through Codex. Both followed Sokenzane's ideas and direction. Sokenzane designed the mod and decides what goes into each release.

## Source and license

Download on Thunderstore: https://thunderstore.io/c/repo/p/Sokenzane/BlackMarket/

Source code: https://github.com/Sokenzane/REPO-BlackMarket

Released under the MIT License (see LICENSE).
