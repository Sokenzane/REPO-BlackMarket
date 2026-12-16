# Offline preview

Renders the vendor without the game: `Program.cs` compiles the pure `src/Model` code, poses the rig and writes
`scene.json` + textures; `render.py` builds the scene in Blender (pip package `bpy`) and renders it with Cycles.

```
dotnet run -c Release -- out 1 0.6 99 3.3      # out dir, picked slot (-1 none), tray progress (-1 idle), snicker age, time
python render.py -- out vendor.png "1.25,1.65,3.4" "-0.1,0.75,0.85" 1600x1000   # camera pos, look-at (vendor frame, metres)
```

Env: `SAMPLES` (default 64), `FILL=150` adds a soft light near the camera to inspect shapes.
Goods are the stand-in models here; in game the real item models are shown.
