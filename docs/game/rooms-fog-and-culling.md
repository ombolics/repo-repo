# Room volumes, fog and "culling" in the game code

**Source and confidence.** Read with a decompiler on `REPO_Data/Managed/Assembly-CSharp.dll` of game **0.5.0** (Unity 6000.3.28),
2026-12-22. Only names, fields and short readings of what the code does; no decompiled code is kept here. Anything marked
*unverified* is a guess. Motivation: a custom model spawned by a mod looked partly covered by a dark, sharp-edged
rectangle near a doorway, and the first suspicion was a game-wide occlusion/culling system hiding it.

## Verified

- **The "culling" members are not a global system.** The many `...Culling...` fields and methods (`cullingWakeBlendTime`,
  `fogCullingActive`, `LogicCullingTick`, ...) live only inside a few specific components: the spring-pose animator of
  some bots and its walk variant, two enemy visual/eye components (the tentacle and snatcher enemies), the mine cart,
  the semi-tentacle, a laser logic and the mirror reflection. Each switches off *its own* simulation or renderers when far
  from the camera. Nothing there looks at arbitrary objects, so a custom model is not touched by it.
- **`RoomVolume` / `RoomVolumeCheck` are not occluders.** A room volume lives on the physics layer `RoomVolume`; a
  `RoomVolumeCheck` on a player (or object) overlaps those volumes to know which room(s) it is in. The rooms are used
  for exploration tracking and for the per-room fog setting below; the code does not enable or disable renderers.
- **Fog is Unity's standard linear fog, set per level and per room.** `EnvironmentDirector` holds the current fog colour
  and start/end distances and blends between old and new values; `Level` and the `RoomFog` asset (colour, start, end;
  default colour black, default end 15 m) supply the values, and a room volume can carry a `RoomFog`. Because it is the
  engine's fog, it is applied by each material's shader: a shader without fog support ignores it, a shader with fog support
  fades to the fog colour (black in most rooms) with distance.
- **Post processing** (`PostProcessing`) is a manager with override timers for bloom, contrast, grain and similar; nothing
  in the names points to a depth-based screen effect.
- The mirror reflection renders its own depth texture and applies fog in a custom blit; ordinary objects do not.

## Consequence for mods

A model that is spawned into the level is **not** hidden by the game's culling or room code. If it looks covered or
see-through, look at the model's own rendering instead.

**Observed in game (2026-12-22, game 0.5.0).** A model imported from a `.glb` with glTFast's default materials (shader
`glTF/Unlit`, a shader graph) was partly covered by a dark, sharp-edged shape near a doorway and looked slightly
see-through. Replacing its materials at runtime with the engine's built-in `Standard` shader (same texture) made it render
correctly. The game's own world mostly uses `Standard`: it was the most common shader among the renderers near the
camera. So for imported models: use `Standard` (or another shader the game itself uses), not the importer's shader graph.
*Unverified*: the exact mechanism (likely a missing fog, depth or shadow pass in the shader graph); the fix was only
confirmed by the visual result. Switching off `allowOcclusionWhenDynamic` was tried as well; the tester named the shader
swap as the fix. Moving the model to other layers was not tried.

## Not yet read

- Whether the level modules ship baked Unity occlusion data (dynamic objects can be culled by it). That cannot be read
  from the code assembly; it needs the scene data of a level.
- Which shader the game's own enemies use and on which layer they live (`Enemy`, `EnemyParent` are the entry points).
