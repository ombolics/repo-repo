# Events

Player-triggered events for R.E.P.O. Each event is a short, shared moment on top of a normal level. The first one is the
**item geyser**.

## The item geyser

A fountain throws small valuables up over a wide area, one after another for the whole countdown. They drift down slowly,
and **an item that touches the ground breaks and is destroyed**. Catch it in the air with the grab beam, or run a cart underneath it.
Get enough value into the carts before the timer at the top of the screen runs out and the event is won; fail and monsters
spawn around the squad.

- Loot that is caught and carried to a cart is real and stays in the world afterwards.
- Only the geyser's own loot counts, so carrying other valuables into a cart does not help.
- Items land all around, further than one cart or one person can cover: spread out, position carts, call out items.
- One geyser per level. Never in the lobby, the shop or the arena.

**Prototype status (0.1.0):** the geyser starts with a host key (default `F9`) at the host's position instead of a fountain,
the counter is plain text, and there is no barrier or sound yet.

## Configuration

Created on first launch in `BepInEx/config/ombolics.Events.cfg`. Main settings (see the file for all):

| Setting | Default | Description |
|---|---|---|
| `General.Enabled` | `true` | Master switch. |
| `Geyser.TriggerKey` | `F9` | Host only. Starts the geyser. |
| `Geyser.DurationSeconds` | `45` | Time to catch the loot. |
| `Geyser.CatchRatio` | `0.4` | Share of the thrown value that must reach the carts. |
| `Geyser.SupplyShareOfLevel` | `0.2` | Value of the thrown loot as a share of the level's total valuables. |
| `Geyser.MaxItems` / `Geyser.ItemValue` | `80` / `100` | Items thrown and the value of each. |
| `Geyser.MinRadius` / `Geyser.MaxRadius` | `4` / `20` | Landing ring around the geyser, metres. |
| `Geyser.FallGravityScale` | `0.3` | Gravity on the thrown items (1 = normal). Lower is a slower, easier fall. |
| `Geyser.LaunchSpeedUp` | `5` | How high the items fly, m/s. |
| `Geyser.ThrowWindowShare` | `0.8` | Share of the countdown during which new items are thrown. |
| `Geyser.PunishmentMonsters` | `3` | Monsters on failure (`0` = no punishment), plus `PunishmentPerLevel` per completed level. |

## Multiplayer

Host-only for now: the host spawns the loot (ordinary game valuables) and the monsters, so players without the mod see and
can catch the loot and meet the monsters, but only the host sees the counter. Showing the counter to everyone will need the
mod on every client.

## Removing the mod

Nothing is saved. The geyser's valuables are ordinary valuables, so money already earned from them stays normal run money.

## Installation

Install with a mod manager (Gale / r2modman). Manual install: extract into `BepInEx/plugins/`.

## Compatibility

Tested against: nothing yet (compiled against `R.E.P.O.GameLibs.Steam`, not play-tested).
