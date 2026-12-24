# Death screening in the shop  (mod: DeathReplay, working name; game version: 0.5.4; status: prototype, step 3)

*No GitHub issue, at the owner's request (2026-12-23). Code facts were read from the decompiled game; the prototype
compiles against v0.5.4 but was not tried in a running game yet. Sizes are estimates.*

## Baseline (step 0)
- The game has no kill cam. A dead player spectates; what killed them is seen only by whoever stood there.
- After a completed level everybody goes to the shop. **After a full wipe there is no shop**: the Disposal Arena follows
  ([run-and-levels.md](../game/run-and-levels.md)).
- Existing mods (Thunderstore list, 2026-12-23; descriptions read, not tried):
  [Farlock's Replay](https://thunderstore.io/c/repo/p/Farlock/Farlocks_Replay/) (whole runs with voice, watched from the main
  menu), [Empress Replay System](https://thunderstore.io/c/repo/p/Omniscye/Empress_Replay_System/) (deprecated),
  [HeadcamReplay](https://thunderstore.io/c/repo/p/geminidagoat/HeadcamReplay/) (own screen to MP4, needs FFmpeg),
  [SteamDeathCapture](https://thunderstore.io/c/repo/p/smrkn/SteamDeathCapture/) (Steam recording).
  None was found that shows everyone's deaths together in the shop.

## Intent (step 1)
- **Pitch:** a screen in the shop plays every death of the last level, in third person and with the voices, for the whole squad.
- **Target aesthetic:** fellowship and comedy. It might hurt pacing if the squad has to wait for it.
- **Problem:** the funniest moments are seen by one or two players and then lost.
- **Pillars:** squad first; plays nicely with vanilla.
- **Non-goals (v1):** whole-run replay, free camera, editing, MP4 export, uploading anywhere, clips kept between sessions.
- **Success criteria:**
  1. Viewers can tell who died and to what in at least 8 of 10 clips.
  2. The victim's last words are understandable and in sync (within about 0.2 s).
  3. All clips are ready when the squad starts the screening, without a disconnect or visible lag.
  4. Recording costs less than 5% of frame rate on the owner's machine.
  5. In a playtest the squad starts the screening again on the next shop visit without being asked.

**Owner's picture of it (2026-12-23):** a monitor is already there when you enter the shop, with a simple menu to pick whose and
which death to watch.

## How it would work
1. **Record:** nobody knows who dies next, so each client films **only its own player**: one extra low-resolution camera behind
   the player, writing into a ring buffer in memory.
2. **Cut:** on death keep the last 8 s, record 2 s more, then freeze the clip. The camera stays where it was.
3. **Share:** send the clip to the others in small, throttled pieces during the rest of the level.
4. **Screen:** in the shop a player picks a death on the monitor; the host sends one start signal and every client plays its own copy.

| Setting (first guess) | Value |
|---|---|
| Picture | 960x540 (was 480x270: too pixelated), 15 fps, JPEG frames (Unity has no runtime video encoder; MP4 would need a bundled encoder) |
| Length | 8 s before + 2 s after = 150 frames |
| Size | to be measured with the brighter 540p picture (the dark 270p clips were 0.6-0.8 MB); sound about 0.5 MB more |
| Transfer | at 100 KB/s about 10 s per MB; a smaller copy may be needed for sending |

## Fit and risk (step 2)
- **Who needs it:** everyone who wants to be filmed or to watch. Vanilla players are not filmed and see no screen.
- **Hooks:** `PlayerAvatar.PlayerDeathRPC` (death; the body goes away 0.5 s later in `PlayerDeathDone`), end of level
  generation in the shop. REPOLib is not needed for the prototype.
- **Own body:** the local player's meshes are shadows-only. Switch them on just for our camera (before it renders, back after).
  Do not use `ShowSelfOverride`: it also changes the player's normal view and sounds.
- **Picture readback:** asynchronous (`AsyncGPUReadback`, which the game itself uses for icons), JPEG encoding off the main thread
  if possible.
- **Sound is two sources:** what the player hears (other voices, monsters) from the audio listener, and the player's own voice
  from the microphone stream ([voice-chat.md](../game/voice-chat.md)), because you do not hear yourself. A muted player or an
  unpressed push-to-talk gives no samples, so mix by clock time.
- **After death** the game mutes the victim for a second, so the 2 s tail may have no last scream. Decide by ear.
- **Privacy:** voices are recorded. Memory only, deleted after the shop, a visible first-run notice, and an own "do not
  record me" switch. Someone without the mod can still be heard in another player's clip: tell the squad.
- **Conflicts:** Farlock's Replay and other mods with extra cameras or microphone taps; third-person mods.
- **Removal:** nothing is saved, safe to uninstall.
- **Testable Core logic:** ring buffer and cut points, chunking and reassembly, send throttle, screening order, sound mixing by time.

## Prototype (step 3)
Timebox: 2 evenings, stop at the first "no".
1. **Singleplayer, no network:** film, die, play the clip on a plain quad. Does it look good, is the own body visible, what
   does it cost in fps? (Dying alone leads to the arena, so the greybox plays it on a debug key.)
2. **Sound:** own voice plus surroundings, in sync?
3. **Two players:** does the transfer survive the Photon limits without lag or a disconnect?

**Built (2026-12-23):** questions 1 and 2, in `mods/DeathReplay`. F3 saves a test clip without dying, F4 hangs up the screen
and plays the clips; both work in singleplayer. The log line "Clip of ..." gives the size and the game time per picture (not the
graphics card's time: compare the frame rate with `Enabled` on and off). Not built: sharing, own-recording notice.

**First try by the owner (2026-12-23, singleplayer):** recording and playback work, 1.3 ms of game time per picture. Too dark,
camera too low, pixelated. Changed: fill light, wider fog and a brightness curve for our camera only; camera higher and farther;
540p; the game's own low resolution is raised while looking at the monitor (`RenderTextureMain.ChangeResolution`). Also built: the
monitor on a free wall in the shop with the menu. Not tried in the game yet.

Learned: the game sets `RunManager.levelCurrent` to the next level while the old scene is still there, so decide once per
`LevelGenerator` instance, after `Generated`; otherwise leaving the arena counted as a death.

**Second try (2026-12-23):** light and camera are good. The monitor hung in the doorway of the truck, because the closed truck door
was taken for a wall, and looked like a window. Now a standing **replay station** left of the truck's exit
([shop layout](../game/items-and-shop.md#shop-layout)): the truck's own monitor model, the HUD font and the menu's colours and
sounds, and a flickering neon sign ("WATCH YOUR END", whose Y fails now and then). No UI library: MenuLib builds menus on the
player's screen, not on an object in the world. The owner approved the station, the sign and the menu in singleplayer (2026-12-24); the
first menu was empty because its lines were higher than their boxes.

Was to be watched for in the first playtest: is the picture upright and bright enough (it lacks the game's post-processing), is the own
body complete, does the scene stay long enough after a singleplayer death for the 2 s tail, is the voice in sync.

Decision: go (2026-12-24), released as 0.1.0 with own deaths only. Open: questions 3 (transfer between players), and the reviews
D (multiplayer, frame rate) and E (playtest with a squad).

## Open questions for the owner
1. After a full wipe: skip, or play the clips in the lobby? (Proposal: skip in v1.)
2. ~~Who starts the screening?~~ Decided: the menu on the monitor.
