---
paths:
  - "scripts/Net/**"
  - "scripts/tests/Coop*"
  - "scenes/tests/Coop*"
  - "scenes/tests/HideoutCoopTest.tscn"
  - "scenes/tests/SecuritySmokeTest.tscn"
---

# Online co-op

Before changing these files, read `docs/design/multiplayer.md` (the owner's decisions,
architecture, party rules, security, testing) and the co-op tests and bench in `docs/knowledge/tools.md`.

- Host-authoritative: the host simulates everything (director, monsters, damage, deaths, drops,
  experience). Clients send inputs and receive state and events; nothing simulated on a client
  deals damage. Cosmetic effects are replayed from events and seeds, not synced node by node.
- Offline play must not change: without a session no net node exists and every single-player
  rule applies. Code that reads "the player" must handle up to four (`Player.IsLocal` for camera,
  HUD and input).
- Keep the transport swappable: one place creates the `MultiplayerPeer` (relays come later).
- Party numbers (scaling, loot, deaths and revives) live in one table, `scripts/Net/PartyRules.cs`,
  and host limits in `NetLimits` (`scripts/Net/NetGuard.cs`). Change them there and in the doc's
  table, never inline; a change to a number is the owner's call.
- Data from the network is hostile until validated: sizes, counts, ranges, NaN/Infinity, ids.
  Malformed data from a peer or a hostile host must never crash, hang or corrupt a save. Changes
  to an entry point get a check in `SecuritySmokeTest`; a security review goes to the
  `security-expert` agent.
- Keep every RPC on channel 0: Godot 4.1.1 sends RPCs on channels above 0 unreliably whatever
  their mode.
- Test with real processes (`CoopSmokeTest`, `CoopRealityTest`, `HideoutCoopTest`, judged by their
  `RESULT:` line) and measure bandwidth and CPU with `scenes/tools/CoopBench.tscn`. Say what was
  tested automatically and what still needs friends over the internet.
