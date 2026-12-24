---
paths:
  - "**/*.cs"
  - "**/*.tscn"
  - "project.godot"
  - "ArpgGame.csproj"
---

# Godot 4 C# code and scenes

The engine rules, the toolchain and its traps are in `CLAUDE.md` ("Engine rules", "Toolchain");
read them before building or running anything.

- Godot 4.1.1 mono and C# only: never Godot 3 APIs or GDScript, and don't fall back to
  "compatible" patterns for safety. Version-sensitive APIs are checked with Context7
  (`resolve-library-id` → `query-docs`) or the engine source, not from memory: the C# API has
  gaps that shift between 4.x versions.
- Signals are delegates (`[Signal] public delegate void FooEventHandler(...)`); connect and emit
  with `SignalName.X`, never string literals.
- Composition (scenes + partial classes/components) over inheritance; keep scripts typed and node
  trees shallow. Don't reach for `RenderingServer`/`PhysicsServer` or threads unless a
  measurement calls for it (`docs/design/performance.md`).
- Structured scene edits go through the `mcp__godot__*` tools when available; hand-edit `.tscn`
  only for a small, precise diff. A scene re-saved by a non-mono Godot loses its
  `script = ExtResource(...)` lines (`docs/knowledge/toolchain.md`).
- Verify by running: build with `dotnet build ArpgGame.csproj`, then the suite or scene headless,
  judged by its `RESULT:` line. Bug fixes carry a regression check seen failing first
  (`CLAUDE.md` -> "Working rules").
- An implementation choice that is really a design decision (what the game does, a number a player
  feels) goes to the owner and, once decided, into `docs/design/<topic>.md`.
