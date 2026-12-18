---
description: Start a new feature or mechanic - baseline research and one-page brief, no production code
argument-hint: <ModName> <idea>
---

Start the design process for: `$ARGUMENTS` (mod name first, then the idea).

Read `docs/mod-development-process.md` and follow steps 0-2 only:

1. **Baseline**: find the current game version and recent updates, and the relevant gameplay/economy facts. Use the
   wiki's MediaWiki API (see AGENTS.md, section 2), existing mods on Thunderstore, and the repo. Cite sources.
2. **Intent**: draft the one-page brief at `docs/features/<mod>-<feature>.md` from the template: target aesthetic (MDA),
   problem, max 3 pillars, non-goals, falsifiable success criteria.
3. **Fit and risk**: host-only vs all clients, patch targets / REPOLib, mod conflicts, removal behaviour, biggest unknowns
   turned into prototype questions.

Do **not** write production code. End by showing the brief to the user, listing open questions, and proposing the
prototype question + timebox. Wait for the user's go / change / kill decision.
