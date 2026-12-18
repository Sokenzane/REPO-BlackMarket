# Astra | The lock keeper

[Design](#design) | [Renders](#renders) | [Budget and fit](#budget-and-fit) | [Bake](#bake)

## Design

He looks like he sleeps on his stock. A crooked petrol-blue hood leans out over the lid, with a bedroll and two unequal exhausts behind it. The lock on his pack, the belt buckle and the tray coin repeat the same keyhole. He brings the safe with him.

The brow projects past the eyes. A rolled edge, heavy stitches and a recessed black lining frame the moving eyes and leave room for the snicker. A rust scarf separates the head from the shoulders. The split coat exposes the brass shins, and patches follow the folds. Bent piston arms lift the striped cuffs over the lid. The lantern hangs from a pinned bail under a wider rain hood. Its existing 6 m wake setting stays in charge.

## Renders

[Lantern lit](lit.png) | [Lantern off](off.png) | [Turnaround](turnaround.png) | [Snicker](snicker.png) | [10 m](distance.png)

The near pair uses the same camera, 1.60 m high and 3.69 m from the vendor. The off view forces darkness at that distance for comparison. Only the eyes emit there. Cold ambient spill outlines the corridor. The lit view adds the lantern. These are Cycles studies of the C# preview poses with fallback stock. The preview suppresses incidental stock emission and uses its own exposure and glow. Unity lighting and the real shop items will differ.

## Budget and fit

The BMV1 export has **59,600 triangles across 39 nodes**, including the stall. The posed preview totals 65,098 mesh triangles with fallback goods and dynamic parts. All sculpted parts share one 1024 x 1024 BMA1 sRGB colour and AO atlas.

The stock loader attached all 39 groups. Forearms cleared the lid and torso in sampled drumming, rubbing and snickering poses. Cloth layers overlap at the neck and waist. The palms cleared each other in those samples, but the fingers can overlap as the rig rubs the hands. **Pointing needs a rig pass before release.** At 3.3 s the forearm crosses the lid when pointing at slot 1 and when counting down on slot 2. Both the elbow and wrist targets sit below the lid edge on opposite sides. Raise the pointing path over the lid and test all slots in Unity. This variant leaves those targets unchanged.

## Bake

Run from the BlackMarket root in PowerShell with .NET 8 and Python 3.13 with bpy 5.3.1, NumPy and Pillow. Use a fresh scratch directory.

```powershell
$work = "$PWD\_tmp\astra"
$variant = "$PWD\tools\blender\variants\astra"
dotnet build tools/preview/Preview.csproj -c Release --artifacts-path "$work\build"
$preview = "$work\build\bin\Preview\release\Preview.dll"
dotnet $preview $work rest
$env:BK_REST = "$work\rest.json"
$env:VARIANT = "astra"
$env:DECIMATE = "0.25"
python tools/blender/model.py -- $work
python tools/blender/bake_astra.py -- "$work\figure.blend" $work 1024
New-Item -ItemType Directory -Force $variant
Copy-Item "$work\vendor_*.bin.gz" $variant
$env:BK_SCULPT = $variant
dotnet $preview "$work\idle" -1 -1 99 5.5
dotnet $preview "$work\laugh" -1 -1 0.64 3.2
$env:SAMPLES = "20"
foreach ($mode in "lit","off","turnaround","distance") {
    python tools/blender/render_astra.py "$work\idle" "$work\$mode.png" $mode
}
python tools/blender/render_astra.py "$work\laugh" "$work\snicker.png" snicker
```

The wrapper adds the palette and batches parts after decimation. It uses the shared `bake.py` UV, Cycles and export stages and `combine.py` for the atlas. If Pillow and NumPy are in another Python environment, set `BK_COMBINE_PYTHON` to that interpreter. For a future approved integration, copy both compressed files together into `assets/` under their existing names before building the mod. No rig changes are required.
