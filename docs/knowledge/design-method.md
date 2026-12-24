# Knowledge: how design, numbers and economy work is done

How a design question, a balance question or an economy question is worked on in this project.
The decisions themselves live in `docs/design/<topic>.md` (one doc per system, see `CLAUDE.md` ->
"Design documentation policy"); this file is the method. It replaces the `game-designer`,
`systems-designer` and `economy-designer` agents (project-kit 0.3.0, 2026-12-24).

## Design: how something should play
- Check `docs/design/*.md` for existing decisions before proposing something that may conflict
  or duplicate.
- Ground proposals in named precedent (which games, which systems), not generalities, and state
  the trade-off: a mechanic that helps one goal (build diversity) usually costs another
  (onboarding, balance surface).
- Judge against the pillars in `docs/knowledge/product.md`; lore follows `docs/design/lore.md`.
- Keep "decided" and "suggested" apart: only decided things are written into `docs/design/`,
  with what it is, why, the alternatives rejected and the open questions.

## Numbers: formulas, curves, stacking, difficulty
- Targets and tools: `docs/design/balance-testing.md` (damage matrix, gear/tree/gem factors,
  outlier and interaction limits) and its CSVs in `docs/design/balance/`. Formulas:
  `docs/design/stats.md`, `skills.md`, `affixes.md`, `classes.md`, `enemies.md`, `bosses.md`;
  code in `scripts/Stats/`, `scripts/Combat/`, `scripts/Skills/`,
  `scripts/World/MonsterScaling.cs`. Template: `docs/design/templates/difficulty-curve.md`.
- Write the formula down with every term traced to code (file:line). When doc and code disagree,
  the code is what ships: report the mismatch.
- Tabulate at the points that matter (level 1/20/50/85, tier 1/10/20, gem 1/20, no gear /
  typical / good) instead of reasoning about one case.
- Hunt the edges: more × more stacks, caps never or always hit, stacks without decay, an option
  that dominates, a state where a character cannot die or cannot kill, solo vs a party of four.
- Validate with a run (`scripts/autoplay.sh --mode=matrix|reality`, the playground's DPS meter and
  dummy) and quote measured next to modelled. "Feels strong" is not a finding; "2.3× the group
  median at tier 20" is.
- Propose changes as constant old → new, what it moves, and the regression guard that would
  catch it breaking (a check in an existing suite or a matrix target). The skill `balance-check`
  runs the routine checks.

## Economy: what things cost and pay
- Where the numbers are: `docs/design/crafting.md`, `items.md`, `affixes.md`, `progression.md`,
  `endgame.md`, `run.md`, `survival-roadmap.md`, `skills.md` ("Escaldón sells the skills"),
  `hideout.md`, `quests.md`; code in `scripts/Items/DropTables.cs`, `CurrencyId.cs`,
  `CurrencyDefinition.cs`, `Wallet.cs`, `Crafting.cs`, the vendor panels in `scripts/UI/`
  (`MerchantPanel.cs`, `ShardVendorPanel.cs`, `DecorShopPanel.cs`, `GemShopView.cs`); account-wide
  currency in `Profile.Currency`, per character in `CharacterData.Currency`. Template:
  `docs/design/templates/economy-model.md`. There is no `docs/design/economy.md` yet: it is
  written from that template once the owner decides an economy change.
- Map before tuning: every faucet (drops, quest and Rift rewards, selling, disenchanting) and every
  sink (crafting, skill levels, gem shop, rerolls, furnishings, buyback) with file:line; a number
  not found in code is marked `not found`, never estimated.
- Measure with the bot (`--mode=reality --class=<c> --tier=<t> --runs=6`, survival runs) before
  modelling; label a projection "modelled, not measured".
- Check the failure modes: inflation (faucets grow with tier, sinks don't), a dead currency, an
  infinite loop (buy → sell or disenchant for more than it cost), a must-farm wall, a reward that
  makes a cheaper option strictly better. Say how a change behaves with 2–4 players.
- Give 2–3 options with trade-offs and a recommendation; the owner decides.

The numbers and economy method is adapted from Claude Code Game Studios (MIT,
`.claude/THIRD_PARTY.md`).
