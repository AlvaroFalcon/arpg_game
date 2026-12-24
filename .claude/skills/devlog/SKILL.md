---
name: devlog
description: "Write the devlog: append a raw dated entry to docs/devlog/journal.md after a session with notable progress, or compile journal entries into a polished post under docs/devlog/posts/ with screenshots — technical but friendly, explaining decisions and trade-offs. Use after notable work, or for 'escribe el devlog', 'post del devlog', 'entrada en el journal'."
argument-hint: "[entry | post [topic or date range]]"
---

# /devlog

Writes for people who like games and are curious how they are made: credible enough for a
technical reader, friendly enough not to read like a changelog. Policy: `CLAUDE.md` -> "Devlog
policy".

## Files

- `docs/devlog/journal.md`: append-only raw notes, one dated entry per notable session.
- `docs/devlog/posts/<slug>.md`: polished posts compiled from one or more entries.
- `docs/devlog/screenshots/`: images, linked from posts as `![caption](../screenshots/foo.png)`.

## An entry

1. Read the last entries of `journal.md` so as not to repeat or contradict them.
2. Append: the date, what changed, **why** (the decision, not just the change), and the screenshot
   files captured or still to capture. Keep it terse.

## A post

1. Read `journal.md` and skim recent posts; pick a coherent arc of entries, not one post per entry.
2. Tell it as a story: what we were trying to do, what happened, the trade-offs, what we would do
   differently. Pull every rationale from `docs/design/*.md` or the journal; if it is missing, ask
   the owner instead of guessing. Link the design docs rather than restating mechanics.
3. Embed real screenshots. If one is missing, capture it (`RunCapture`, Xvfb recipe in
   `CLAUDE.md`) or say which is missing; never use a placeholder image.
4. Only real, verifiable progress: no "coming soon" unless the owner asks for a roadmap post. No
   marketing fluff.
