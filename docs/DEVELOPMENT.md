# Development notes

## Layout

```
BlackMarket/
├── src/                    C# sources (BepInEx 5 plugin, netstandard2.1)
│   ├── Plugin.cs           Entry point, creates the persistent runtime object
│   ├── ModConfig.cs        All BepInEx config entries
│   ├── Stock.cs            Goods categories, stock entries, money format, vendor lines
│   ├── MarketManager.cs    Host rules (setup, stock, prices, deals, traps), client view, visual lifecycle
│   ├── VendorPlacement.cs  Finds a corner far from the truck with room for the trunk and tray
│   ├── VendorVisual.cs     Turns the model into GameObjects, real item models, aim/pick detection, per-frame apply
│   ├── Model/              Pure C# (no UnityEngine call): also compiled by the offline preview renderer
│   │   ├── Geo.cs          Math (V3, M3, noise) and mesh builders (lathe, tube, box, arc, extrude)
│   │   ├── Node.cs         Node tree: transform, mesh, material name, light, text, glow, visibility
│   │   ├── Textures.cs     Procedural tileable textures (cloth, wood, leather, brass, velvet, paper, skin)
│   │   ├── VendorModel.cs  The vendor, trunk, lantern and tray; materials; Layout (shared with the rules)
│   │   └── VendorRig.cs    Animation: breathing, head look, 2-bone arm IK, fingers, snicker, countdown lamps, gauge
│   ├── SnickerClip.cs      Procedural "heh-heh-heh" (formant synth, no audio file)
│   ├── Sfx.cs              Procedural tick, cash bell and knock
│   ├── MarketHud.cs        Stock panel and vendor lines near him
│   ├── Net.cs              Photon custom event (host -> clients vendor state)
│   └── DevMenu.cs          Keyboard-driven dev / test menu (host only, off by default)
├── scripts/                build.ps1 (build + install to r2modman), package.ps1 (Thunderstore zip)
├── assets/icon.png         256x256 Thunderstore icon (copy also at the root for packaging)
├── manifest.json           Thunderstore manifest
├── README.md               Thunderstore page
└── CHANGELOG.md
```

## Building

Requires the .NET SDK (6.0 or newer). From PowerShell, in the project folder:

```powershell
.\scripts\build.ps1                 # builds and copies the DLL into the "Taxman Dev" r2modman profile
.\scripts\package.ps1               # builds and writes dist\BlackMarket-<version>.zip
```

The project references the game DLLs in `H:\Games\Steam\steamapps\common\REPO\REPO_Data\Managed` (including
`Unity.Localization.dll`, for localized item names) and BepInEx from the `Taxman Dev` r2modman profile. Override with
`-p:REPOManagedDir=...` and `-p:BepInExCoreDir=...`. `Krafs.Publicizer` gives compile-time access to internal members.

When installing by hand into an r2modman profile, also add an entry to the profile's `mods.yml`
(`installMode: managed`, `onlineSource: false`), otherwise r2modman does not list the mod (it still loads).

## How it works

- **Host only decides.** `MarketManager` runs on the host (or in solo). 3 s after a level starts it rolls the spawn chance,
  the stock and the spot. Only in real levels (`SemiFunc.RunIsLevel`), never in the shop, lobby or arena.
- **Layout.** `Model/Layout`: vendor at the origin facing +Z, trunk centre z 0.7 (top 0.62 m), tray z 1.5 (radius 0.46),
  lantern hook on a pole at the trunk's front-left corner. Slots = goods categories: four in a row on the trunk (the weapon lies flat along the depth), "Other" flat inside the lid (`Layout.LidSlot`).
- **Spot.** `SemiFunc.LevelPointsGetAll()` minus truck/extraction rooms and points within 8 m of an extraction point, sorted by
  distance to `LevelGenerator.LevelPathTruck`. From every point, 16 rays (1.2 m high, 7 m) find the walls; along each wall, a ray
  both ways finds the side wall, which gives a corner candidate. Each candidate needs a solid wall behind his whole width and room
  for his body, the trunk and the tray. Tiers: 0 and 1 = corner (wall at his side too), away from the routes (segments between
  connected level points), the open module passages, hinged doors and props, and reachable on the NavMesh; 2 = plain wall away
  from the routes; 3 = plain wall, last resort. Never in the open. Order: far corners, any corner, then walls. Within a group, a
  random pick among the better half by score (how enclosed, how far from the routes). The log says which tier was used.
- **Stock.** From `StatsManager.itemDictionary`: not disabled, physical, valid prefab, no secret-shop item, `minPlayerCount` met.
  `itemType` -> slot: grenade; healthPack; drone; melee/gun/launcher; orb/tracker/mine/tool (optional "Other"). Upgrades, crystals,
  carts and vehicles are never sold. Shop price = the game's formula (`ItemAttributes.GetValue`: random in the item's value range x
  `ShopManager.itemValueMultiplier`, rounded up to $1K, health pack adjustment), then x 50-180%, rounded to $100.
- **Pick.** Every machine with the mod: camera ray vs each slot's aim point (distance to the ray < 0.12 m, 0.15 m for the
  weapon, within `PickReach`, no `Default` wall in between). `InputKey.Interact` while not grabbing toggles the pick.
  Host: `_picks[actor]`; client: event 160 `"BKS"` (level id, slot) to the master client.
- **Offer.** Every 0.2 s the host looks at `ValuableDirector.valuableList`. Anything in a cart is skipped (`inCart` /
  `currentCart`, plus the basket's own box because the game's flag drops when the load falls asleep), and stays skipped until a player grabs it again. Holders are tracked per valuable
  (`playerGrabbing` -> PhotonView owner actor; `lastPlayerGrabbing` clears itself after 3 s so it is not used).
  A valuable on the tray (centre of mass within radius + 0.1 m), not held, still for `SettleSeconds`, touched by a player:
  the target is resolved (holder's pick if it pays for it, else refused; no pick: most expensive it pays for) and a
  `ConfirmSeconds` countdown starts. Held again / off the tray / gone -> cancelled. A pick change retargets it. At the end the
  value is read again (`dollarValueCurrent`) and the deal resolves. One countdown at a time. Refused valuables are ignored
  until picked up again.
- **Deal.** `PhysGrabObject.DestroyPhysGrabObject()` on the valuable (what extraction uses), then the item prefab is spawned on the
  tray with `PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, ...)` (or `Instantiate` in solo), like the game's
  `/spawn item` debug command. The item registers itself (`ItemAttributes.LateStart` -> `StatsManager.ItemFetchName`).
  With `KeepGoodsAfterLevel`, `StatsManager.itemsPurchased` / `itemsPurchasedTotal` are incremented (what `ItemPurchase` does,
  minus the `ItemAdd` the item already did), so it is spawned in the truck next level and removed normally when used up.
- **Trap.** Spawns the explosive grenade from the item list, then, like `ItemGrenadeHuman`, sets `isSpawnedGrenade` and
  `blockExtraction`, waits for `PhysGrabObject.spawned`, sets `tickTime` and calls `ItemToggle.ToggleItem(true)`: the grenade's own
  host logic starts the fuse and the explosion is fully synced. Its item-instance entry is removed from `StatsManager.item` once it is gone.
- **Sync.** Photon event 160, payload tagged `"BKM"` + protocol version 2: level id, active, position + yaw, stock (names, item
  keys, slots, prices, sold), last line, snicker/deal/refuse counters, tray (phase, slot, value, duration, remaining). Sent on
  every change and every 3 s (late joiners). Only accepted from the master client. Clients run the countdown on their own clock.
- **Visual.** `VendorModel.Build()` makes a Node tree (pure data); `VendorVisual` turns it into GameObjects with the default
  material's shader (Standard), procedural textures, no colliders, destroyed when leaving the level. Unity meshes are cached
  once per session. Dynamic emission (eyes, grin, lamps, glass, rings) goes through a MaterialPropertyBlock. Price tags and the
  lid sign are TextMeshPro with the game's default TMP font (blank if none is found). Real goods = copies of the item prefab's
  MeshRenderers only (no scripts), scaled to the slot; stand-ins if that fails or `ShowRealItems` is off.
  Lantern = pixel point light with hard shadows and flicker. Audio uses `AudioManager.SoundMasterGroup`.

### Offline preview

The `Model/` folder has no UnityEngine call, so a small .NET console app can include it, pose the rig and export the posed
meshes to JSON; a Blender (bpy) script renders them. That is how the README/preview images were made without the game.
- **Safety.** No Harmony patch. Every loop is wrapped in try/catch with a rate-limited log.

### Event codes

Seen in Sokenzane's profiles: REPOLib allocates from 3 upward; hardcoded 156 (Taxman Contracts), 158 (Cursed Valuables),
171/202 (LateJoinNow), 177 (EmberWords), 190 (NajRoles). 160 is free.

## Dev menu

`DevMenuEnabled = true` (section `5. Developer`); it is enabled in the `Taxman Dev` r2modman profile. **F7** opens it
(F6 = Taxman Contracts, F10 = Cursed Valuables, F9 = Dev Hub). See the README for the actions.

## Testing checklist

Solo:
1. Enter a level. After ~3 s the BepInEx log shows `Vendor set up at (...) with N item(s): ...` with prices and shop prices.
2. Dev menu > Beacon: a purple light marks him. Walk there: lantern light, hooded figure, eyes, open suitcase with the goods.
3. Come close: he snickers, a line shows at the bottom, the stock panel shows on the right. His head follows you.
4. Drop a cheap valuable on the suitcase: refused ("Pfft..."). Drop an expensive one: it vanishes, the item appears, the mini model is gone, the panel says SOLD.
5. Dev menu > Next deal is a trap, then trade: a lit grenade lands next to the item and explodes after 3.5 s.
6. Finish the level: the bought item is in the truck next level.

Multiplayer (host with the mod, one friend with it, one without):
1. The modded friend sees the vendor at the same spot, with the same prices; the panel updates when something sells.
2. The unmodded friend drops a valuable at the spot: it vanishes and they get the item.

## Dev Hub

`src/DevHubEntry.cs` is the public static class the optional Sokenzane Dev Hub looks for (by name, through reflection). Keep its property names (`Title`, `Key`, `Enabled`, `Open`). `DevMenu.Instance` / `DevMenu.IsOpen` back it. Keys come from `src/KeyChoices.cs` (`AcceptableValueList<string>`, a selector in REPOConfig).

### Sculpted model (1.3.0)

The vendor's static look comes from `assets/vendor_mesh.bin.gz` + `assets/vendor_atlas.bin.gz`, made by the scripts
in `tools/blender/` (Blender 5.3 as a Python module: `uv pip install bpy==5.3.1` on Python 3.13):

1. `dotnet Preview.dll <dir> rest` writes `rest.json` (each rig node's rest matrix). `model.py` reads it.
2. `python model.py -- out` builds every part in Blender (game coordinates go through `U(x, y, z)` = Blender `(x, z, y)`),
   tags each object with its rig node (`node`) and a material key (`mat`) and saves `out/figure.blend`.
3. `python bake.py -- out/figure.blend out 1024` applies modifiers, gives each key a procedural material, packs one UV
   atlas, bakes colour and AO, then `combine.py` writes `vendor_atlas.bin.gz` ("BMA1", sRGB bytes, bottom row first)
   and the script exports one mesh per node in node-local space to `vendor_mesh.bin.gz` ("BMV1", see `BakedModel.cs`).
4. `check.py` (flat colours) and `view.py` (baked result) render quick checks.

At run time `BakedModel.ApplyTo` drops the procedural meshes that don't glow or move on their own (keeps eyes, grin,
lantern glass and flame, tray lamps, slot rings, the gauge needle and the goods) and adds the sculpted mesh of each
node as a child `<Node>_Sculpt` with the shared "atlas" material, so every animation of 1.2.0 still drives it.
Parts that must follow his breathing (mantle, scarf, pack) are tagged with the `Chest` node, not `Body`.

### The Lock Keeper (1.6.0)

The shipped model comes from `tools/blender/variant_astra.py` (made by GPT-6.3 Astra through Codex), baked with
`tools/blender/bake_astra.py` and rendered with `tools/blender/render_astra.py`. Steps and design notes:
`docs/preview/astra/DESIGN.md`. Its baked output is in `tools/blender/variants/astra/` and copied as is into `assets/`.

**Arm vs lid check.** `dotnet Preview.dll <dir> clip` (with `BK_SCULPT` pointing at the baked model) runs every rig
state (no pick, each slot, countdown, deal) for 12 s and reports any arm vertex inside the lid or the trunk case.
It must print `ALL CLEAR`. The pointing pose goes over the lid edge: `VendorRig.PointLift`, `PointReach`, `PoleUp`
and `RestLift` are the knobs (env `BK_LIFT`, `BK_REACH`, `BK_POLE`, `BK_REST_LIFT` override them in the check).
