# HUD: canvas, texts and motion

**Source and confidence.** Read from the IL of the installed game **0.5.0** (`Assembly-CSharp.dll`), 2026-12-23, for the Caroler (CustomEnemies)
prototype. In our own words. Layout values that live in scenes or prefabs (canvas size, fonts, anchors) were not read.

- `HUDCanvas.instance` holds the HUD's `RectTransform`. It is drawn by an overlay camera (`CameraOverlay.overlayCamera`) into a render
  texture (`RenderTextureMain.overlayRawImage`), not straight to the screen. So give mod objects the layer of their parent, and size
  them from the canvas rect instead of from `Screen`. Very small text may come out blurry.
- `HUD.instance.Hide()` / `Show()` switch `hideParent` off and on; `hidden` tells which.
- Most HUD parts derive from `SemiUI` (`HealthUI`, `EnergyUI`, `GoalUI`, `HaulUI`, `MissionUI`, `BigMessageUI`, ...), each with a static
  `instance` and a public `uiText` (`TextMeshProUGUI`).
- **Motion** of a `SemiUI`: slides between `showPosition` and `hidePosition` in 1/4 s, using the public curves
  `AssetManager.instance.animationCurveWooshIn` / `animationCurveWooshAway`. A change typically triggers a spring shake
  (`SemiUISpringShakeY(20, 10, 0.3)`), a spring scale (`SemiUISpringScale(0.4, 5, 0.2)`) and a colour flash of 0.2 s.
- **Colours**: messages are white, warnings red; gains flash green and losses red. The slash in the health text is `#008b20`, in the
  energy text `orange`, in the haul text `#616161`; the dollar sign is `#558B2F`.
- **Recolouring a text** takes three steps, as `MissionUI.MissionText` and `BigMessageUI.BigMessage` do: the text's `color`, and
  `ShaderUtilities.ID_FaceColor` and `ID_GlowColor` on its material. Use a copy of the material for your own text, otherwise the game's
  texts change too.
- `SemiFunc.UIFocusText(message, colour, flashColour, time)` and `SemiFunc.UIBigMessage(message, emoji, size, colour, flashColour)` show the
  game's own messages; `UIBigMessage` lasts 0.2 s and has to be called every frame.
