# The campaign book **[DRAFT 2026-12-27]**

What happens in *Beyond the Afterglass*, from the first scene to the postgame. The tone, the
premise, the cast and the vocabulary are in `docs/design/lore.md` and are not repeated here.
Nothing in this doc is built yet.

Each part is marked **[DECIDED]** (the owner's answer) or **[PROPOSED]** (written to fill the gaps,
waiting for the owner's yes).

## The idea in one paragraph

The Mirror needed a traveller from outside, and you are not the first. The one before you was
an ordinary person too. They fell between the realities and nobody came back for them. They are
what is waking. They are your enemy, and also the only one who knows exactly what you are going
through, so they help you.

## What the owner decided on 2026-12-27 **[DECIDED]**

1. **What is waking is the soul before you:** someone the goddess brought earlier and who failed.
2. **They can also give you improvements** that help you progress.
3. **They are still alive at the end.** That is why there are tiers above 20.
4. **The campaign is a prologue, three acts and a finale**, one act per piece of the Mirror.
5. **The nymphs knew.** They went between the realities to keep this soul asleep, and it wakes
   because few of them are left. The elves erased that part from the frame; Escaldón remembers
   that something is missing, but not what.

## The one before **[PROPOSED]**

Working name in text: **the One Before**. The real name is what the elves erased from the frame,
and learning it is the reveal of Act 3.

- **Who they were.** An ordinary person from our world, like you. The world's own people cannot
  cross the cracks (`lore.md` section 5), so the builders needed an outside soul from the first
  day. This was the first one.
- **What happened.** They were good at it, and everybody kept asking for one more reality. On
  their last crack the reality collapsed, as yours do, but the early Mirror did not know how to
  throw a traveller out. They fell in between.
- **Why nobody helped.** The builders were ashamed. The elves removed the name, the dwarves said
  the glass had never failed, and the nymphs, who disagreed, went in to look after them. All they
  could do was sing them to sleep.
- **Why they are "something old".** Time does not run between the realities as it does outside.
  In town it was generations ago. To them it was a very long night.
- **What they want.** Out. Each push against the glass makes realities unstable. They are not
  evil and do not want to hurt the town; they do not know, or stop caring, that people live on
  the other side of what they push.
- **The mirror of the protagonist.** You never got anywhere in your old life for lack of will.
  They had the will, gave everything, and were forgotten. This keeps the wound personal, as the
  tone asks.

**How it fits what was already decided**

| Already in `lore.md` | Now |
|---|---|
| Something old between the realities wakes and pushes | It is the One Before |
| The Deep Dream is a nightmare tied to the antagonist | It is *their* nightmare: the last reality, repeating without end |
| The dark goddess looks guilty and is not | She brought Arehucaz to get the One Before out. It did not work, and she never explained herself |
| Arehucaz is an outside soul who sells shortcuts | He went in once, came back alone and never crossed again. He sells shards so that others do not have to walk as far |
| The goddess is warm and absent-minded | She does not mention that there was someone before you. It is not absent-mindedness, and it is the one thing she is ashamed of |
| Cracks in the glass are your lives | The same rule that took them. The Mirror throws you out *because* of what happened to them |

## The gifts **[idea DECIDED, shape PROPOSED]**

From Act 1 on, a second reflection sometimes looks back at you from the Mirror. At the end of each
act it offers **three gifts and you keep one**, per character. They come from what the One Before
learned and never got to use.

| Gift | When | Touches | Examples (to design and balance) |
|---|---|---|---|
| First | End of Act 1 | Skills | an extra point in one skill's tree · a skill keeps a node it normally excludes |
| Second | End of Act 2 | The passive tree | one notable without a path to it · a small extra radius around one node |
| Third | End of Act 3 | Gear | one item's modifier counts for more · one slot accepts an extra modifier |

- **Rules, not raw numbers.** A choice that changes the build serves pillar 1; "+10% damage" does not.
- **Always useful, never a trap.** The player must not regret a build choice for story reasons.
- **The doubt is in the story.** Each gift makes the One Before a little more awake. Escaldón
  dislikes them, Arehucaz recognises them, and nobody says it plainly until Act 3.
- **The payoff.** In the final fight the One Before uses the three gifts you turned down.

## Structure

Acts follow the highest tier cleared. The cuts land on two existing milestones: tier 5 grants the
first ascendancy points and tier 12 the second (`AscendancyCatalog.Tier1Unlock`, `Tier2Unlock`).

| Part | Tiers | Piece | Question the player has | Answer at the end |
|---|---|---|---|---|
| Prologue | The Threshold | — | Where am I? | You have a second life and a job |
| Act 1, **The Glass** | 1–5 | Dwarves | Why is the glass breaking? | Something is hitting it from inside |
| Act 2, **The Frame** | 6–12 | Elves | Who is it? | Somebody whose name was erased |
| Act 3, **The Reflection** | 13–20 | Nymphs | What do I do about them? | They were you, once |
| Finale | after 20 | All | — | They get a place, not a death |

**Constraint:** a reality's biome is random at every tier (`RealityLaunch.LayoutFor`), so no act can
depend on meeting one biome or boss. A beat that needs one uses a **fixed story reality**.

### Prologue **[PROPOSED]**

1. A short scene: an ordinary evening, a truck, dark.
2. The goddess of the threshold, kind and slightly lost in her notes. You choose name and class.
   One slip: *"You're the first who's asked me that. ...The first in a while."*
3. The Threshold. You wake at a camp somebody left: cold embers, a bedroll, tally marks on a
   stone. It answers "why am I here?" and is a safe place to learn to move. The Ember Colossus
   guards the seal; free of the instability, it bows its head and goes out.
4. The town at golden hour. Odran is the first to speak, and it is about the price of bread.

### Act 1, The Glass (1–5) **[PROPOSED]**

- **Leads:** the Artificer and Odran.
- The six existing station quests live here, rewritten in these voices. They teach the town.
- The Artificer insists dwarven glass does not break. He asks for samples from the realities,
  jokes about each one, and jokes less each time.
- Odran's thread: he keeps a room always made up, as his family always has. He does not know for whom.
- **Turn:** the cracks run outwards. The blows come from inside the Mirror.
- **Close (tier 5):** the second reflection appears. First gift. The altar wakes.

### Act 2, The Frame (6–12) **[PROPOSED]**

- **Leads:** Ysolde, Escaldón and Arehucaz.
- Ysolde restores the frame's engraving and finds a line filed smooth: a name.
- Escaldón, who remembers everything, does not remember this, and it frightens him.
- The signs point to the dark goddess and to Arehucaz: an outside soul, brought by her, who
  sells the way in. The town turns cold towards him.
- **The Deep Dream opens** through him, about halfway through the act: *"You want an answer? It
  doesn't have a floor. Bring gold."*
- **Turn:** he was sent to bring somebody out, and came back alone.
- **Close (tier 12):** he gives you the tally stone he has kept. The marks are the same as those at
  the first camp. Second gift.

### Act 3, The Reflection (13–20) **[PROPOSED]**

- **Leads:** the last nymph and Nereth.
- At tier 15 the Mirror has one crack to give instead of three: its existing rule, now a story beat.
- A fixed story reality: the Drowned Mirror with a nymph in it. The nymphs were keeping company, not
  standing guard. She is tired, and there is nobody after her.
- Nereth, the Drowned Reflection, is what remains of a nymph who listened for too long.
- **Turn:** each reality you settle makes the walls firmer, and the place between them smaller. You
  have been closing the room they are in.
- The Artificer, Escaldón and Ysolde each admit their people's share. The name goes back on the frame.
- **Close (tier 20):** the way in between opens. Third gift, offered with a goodbye.

### Finale **[ending DECIDED, scenes PROPOSED]**

- The fight takes place in a mix of every biome, with the first camp in the middle.
- The One Before is not killed. When the fight ends you call them by their name.
- They cannot leave: too much of them is spread between the realities. But they stop pushing
  against the glass, and the door is no longer closed. Odran's room has an owner who cannot use it yet.
- **After 20:** there is always more of them further in, still dreaming. Each tier above 20 goes
  deeper to bring a piece back. They are alive, it never quite ends, and now you go for someone.
  The number design is issue [#41](https://github.com/AlvaroFalcon/arpg_game/issues/41).

## Character arcs **[PROPOSED]**

| Character | Starts | Learns | Ends |
|---|---|---|---|
| The Artificer | "Dwarven glass doesn't break" | His people knew it had failed once | Makes the first honest pane: one with a flaw, signed |
| Escaldón | Knows everything | He was made to forget | Teaches you the name first |
| Ysolde | Carves what sells | Her own family filed the line | Carves it again |
| Odran | Bread and prices | Who the room was for | Leaves the lamp lit |
| Arehucaz | "Take one more. You'll be back." | He was not the only one who came back alone | Walks one reality with his own feet |
| The goddess | Forgets things | That she remembers perfectly | Apologises, perhaps in the ending scene |

## Names to choose **[PROPOSED]**

A quick web search on 2026-12-27 found no game character called Ismere, Vesperine or, in a game,
Bodrin (it is an NPC on a tabletop fan site). It is not a full check. The others were not searched.

| Who | Recommended | Others |
|---|---|---|
| The antagonist, before the reveal | the One Before | the First Guest |
| Their real name | **Ellis**: ordinary and from our world, which is the point | Robin, Martin |
| Goddess of the threshold | Ismere | Halda |
| Dark goddess | Vesperine | Orsa |
| The Artificer | Bodrin | Tolk |

Recommended for the two goddesses: **sisters**. A family quarrel suits the tone better than a rivalry.

## Why it is designed this way

- **It explains the game that exists.** Lives, the tier-15 rule, the Deep Dream, the shard dealer
  and the station quests all get a reason, with no change to their numbers.
- **The helper and the enemy are the same person,** so the antagonist is present from Act 1 instead
  of appearing in the last room, and the story arrives through a build choice.
- **Little text.** Each act needs one question, one turn and one close. The rest is in a line, an
  item or a place, as `lore.md` section 7 asks.

## Alternatives considered and rejected

- **Everything that could have been and was not**, piling up between realities and wanting to
  exist. It was the agent's recommendation; the owner preferred a person. The idea that settling
  realities squeezes them survives in Act 3.
- **An ancient being whose home the Mirror was built through.** Simpler, with no tie to the player.
- **A clean victory over the antagonist.** It would leave the tiers above 20 without a reason.

## What the game would need

Listed only; each item goes through `project-kit:feature`.

- Story quests by highest tier cleared, on top of the six station quests (`scripts/Quests/`).
- The gift choice at the Mirror, its saved state and its balance.
- The scenes: death, goddess, second reflection, finale.
- Fixed story realities (Act 3's nymph, the finale) and rare lore objects (camps, tally marks).
- The Deep Dream locked until Act 2. It is open today, so existing characters need a rule.
- Co-op: whose act counts in a party, and who sees each scene.

## Open questions

1. After the finale, is the One Before an **ally who still speaks from the Mirror** (recommended) or
   a rival who keeps testing you?
2. Are the gifts **one of three per act** (recommended), or all of them given in order?
3. The names above, and whether the goddesses are sisters.
4. The Deep Dream's boss. Proposal: the One Before's fear of being forgotten, a figure with no face.
