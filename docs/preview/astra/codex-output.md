## Astra — The Lock Keeper

A new vendor variant with a crooked, stitched hood, recessed shadow face, patched petrol-blue coat, rust-red scarf, articulated brass limbs and a mechanical backpack.

![Astra vendor](docs/preview/astra/lit.png)

### Renders

| View | File |
|---|---|
| Lantern lit | [lit.png](docs/preview/astra/lit.png) |
| Lantern off | [off.png](docs/preview/astra/off.png) |
| Front, side and back | [turnaround.png](docs/preview/astra/turnaround.png) |
| Snicker close-up | [snicker.png](docs/preview/astra/snicker.png) |
| Visibility at 10 m | [distance.png](docs/preview/astra/distance.png) |

### Technical results

- **59,600 triangles** for the complete sculpt, including the stall.
- **65,098 triangles** with preview goods and dynamic parts.
- One 1024 × 1024 colour and AO atlas.
- All 39 exported rig nodes loaded successfully through the existing C# preview.

**Remaining issue:** the pointing animation can push a forearm through the lid. This needs a rig adjustment before release. Unity testing remains outstanding.

### Other files created

- [Design notes and baking instructions](docs/preview/astra/DESIGN.md)
- [variant_astra.py](tools/blender/variant_astra.py)
- [bake_astra.py](tools/blender/bake_astra.py)
- [render_astra.py](tools/blender/render_astra.py)
- [vendor_mesh.bin.gz](tools/blender/variants/astra/vendor_mesh.bin.gz)
- [vendor_atlas.bin.gz](tools/blender/variants/astra/vendor_atlas.bin.gz)

The original variant and production assets remain untouched. No mod rebuild, installation, Git operation or publication occurred.

**Environment status:** 11 deliverables retained. Temporary files remain in `_tmp/` because the sandbox rejected cleanup approval.