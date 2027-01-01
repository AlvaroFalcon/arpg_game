# The campaign book **[DRAFT 2026-12-27]**

What happens in *Beyond the Afterglass*, from the first scene to the postgame. The tone, the
premise, the cast and the vocabulary are in `docs/design/lore.md` and are not repeated here.
Nothing in this doc is built yet.

Each part is marked **[DECIDED]** (the owner's answer) or **[PROPOSED]** (written to fill the gaps,
waiting for the owner's yes).

## The idea in one paragraph

The Mirror needed a traveller from outside, and you are not the first. The one before you was an
ordinary person too. They fell between the realities, and they are what is waking. You climb
towards them believing they are the enemy. They are not: someone found them long ago and left
them there because it paid. It is the man who has been selling you the way in, Arehucaz.

## What the owner decided on 2026-12-27 **[DECIDED]**

1. **What is waking is the soul before you:** someone the goddess brought earlier and who failed.
2. **They can also give you improvements** that help you progress.
3. **They are still alive at the end.** That is why there are tiers above 20.
4. **The campaign is a prologue, three acts and a finale**, one act per piece of the Mirror.
5. **The nymphs knew.** They went between the realities to keep this soul asleep, and it wakes
   because few of them are left. The elves erased that part from the frame; Escaldón remembers
   that something is missing, but not what.
6. **The One Before ends as an ally.**
7. **The true enemy is Arehucaz**, revealed at the end.
8. **You choose one gift per act, and gifts are permanent.** What they give is still to be thought out.
9. **The Deep Dream's boss** is the One Before's fear of being forgotten, a figure with no face.
10. **The names should draw on a mythology.** Which one is open; see "Names".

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
| The Deep Dream is a nightmare tied to what is waking | It is *their* nightmare: the last reality, repeating without end |
| The dark goddess looks guilty and is not | She brought Arehucaz to get the One Before out. She knows he betrayed them both, and keeps quiet because she is the one who brought him |
| Arehucaz is an outside soul who sells shortcuts | He was sent to rescue the One Before, and shut the way out instead (next section) |
| The goddess is warm and absent-minded | She does not mention that there was someone before you. It is not absent-mindedness, and it is the one thing she is ashamed of |
| Cracks in the glass are your lives | The same rule that took them. The Mirror throws you out *because* of what happened to them |

## Arehucaz, the true enemy **[DECIDED that he is; the how is PROPOSED]**

- **What he did.** He reached the One Before and could have brought them out. He saw that while a
  soul is held in between, the realities stay unstable and keep shedding shards, and that time
  taken from in there keeps a man from ageing. He shut the way and came back alone.
- **What he is.** The shortcut seller, taken seriously: *every shortcut is paid for by somebody
  else*. His jokes were always true. He charges gold, but the price is another person's life.
- **What he wants now.** The One Before is waking and will not hold much longer. He needs another
  outside soul to put in their place. It is you, and he has been leading you there one shard at a time.
- **Why nobody accuses him.** He tells half of it himself in Act 2, and it moves people. The dark
  goddess would have to admit her part. The nymph only knows that "somebody closed the door".
- **Tone.** Never a monster, never shouting. He stays polite, dry and pleasant to the last line.

**The double bluff.** In Act 2 he is the obvious suspect, he is cleared, and the town apologises to
him. The player crosses him off the list. For that to be fair, the clues have to be there:

| Clue | Where | Looks like | Is |
|---|---|---|---|
| "Take one more. You'll be back." | From tier 2 (exists today) | A sales line | He needs you to go on |
| "First shard's on me. The second… isn't." | Act 1 | A joke | How he hooks each new soul |
| He never sells a tier you have not cleared | Exists today | A shop rule | He sees how far in you can go |
| He has not aged; Odran's grandfather bought from him | Act 1, one line | A long-lived oddity | Stolen time |
| The tally stone has marks *after* the last crack | Act 2 | Damage | He was there at the end |
| Your second reflection vanishes when he is near | Acts 1–3 | Coincidence | They are afraid of him |

## The gifts **[choice and permanence DECIDED, contents OPEN]**

From Act 1 on, a second reflection sometimes looks back at you from the Mirror. At the end of each
act it offers three gifts and you keep **one, for good**, on that character. They come from what
the One Before learned and never got to use.

What each gift does is not decided. Limits proposed for when it is:

- **Rules, not raw numbers.** A choice that changes the build serves pillar 1; "+10% damage" does not.
- **One theme per act**, so the three offers can be compared: skills, the passive tree, gear.
- **Never a trap, and never dead later.** The choice is permanent, so each gift must still be worth
  having at tier 20 and must not punish a respec.
- **The doubt is in the story, not in the numbers.** Escaldón distrusts the gifts and Arehucaz
  advises you to refuse them, which sounds like good advice until the end.
- **The payoff.** In the final fight the One Before stands with you and lends you the gifts you did
  not choose.

## Structure

Acts follow the highest tier cleared. The cuts land on two existing milestones: tier 5 grants the
first ascendancy points and tier 12 the second (`AscendancyCatalog.Tier1Unlock`, `Tier2Unlock`).

| Part | Tiers | Piece | Question the player has | Answer at the end |
|---|---|---|---|---|
| Prologue | The Threshold | — | Where am I? | You have a second life and a job |
| Act 1, **The Glass** | 1–5 | Dwarves | Why is the glass breaking? | Something is hitting it from inside |
| Act 2, **The Frame** | 6–12 | Elves | Who is it? | Somebody whose name was erased |
| Act 3, **The Reflection** | 13–20 | Nymphs | What do I do about them? | They were you, once |
| Finale | after 20 | All | Who closed the door? | The man who sold you the way in |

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
  sells the way in. The town turns cold towards him. Correct, and too early.
- **The Deep Dream opens** through him, about halfway through the act: *"You want an answer? It
  doesn't have a floor. Bring gold."*
- **Turn:** he confesses: he was sent to bring somebody out, and came back alone. All of it is true.
  He leaves out why. The town apologises to him.
- **Close (tier 12):** he gives you the tally stone he has kept, with marks like those at the first
  camp. Second gift.

### Act 3, The Reflection (13–20) **[PROPOSED]**

- **Leads:** the last nymph and Nereth.
- At tier 15 the Mirror has one crack to give instead of three: its existing rule, now a story beat.
- A fixed story reality: the Drowned Mirror with a nymph in it. The nymphs were keeping company, not
  standing guard. She is tired, and there is nobody after her.
- Nereth, the Drowned Reflection, is what remains of a nymph who listened for too long.
- **Turn:** each reality you settle makes the walls firmer, and the place between them smaller. You
  have been closing the room they are in.
- The nymph says one thing that does not fit: *"We never closed the door."* Nobody picks it up.
- The Artificer, Escaldón and Ysolde each admit their people's share. The name goes back on the frame.
- **Close (tier 20):** the way in between opens. Third gift, offered with a goodbye.

### Finale **[ally, enemy and survival DECIDED; scenes PROPOSED]**

1. **The One Before.** The fight takes place in a mix of every biome, with the first camp in the
   middle. You win by calling them by their name, not by killing them.
2. **The reveal.** They are not angry with the town. They ask who sent you. Behind you the way out
   closes, gently, and Arehucaz is on the other side of the glass: *"You did come back. They always do."*
3. **Arehucaz, the final boss.** He has spent generations of somebody else's time and uses it all.
   The One Before fights beside you with the gifts you did not choose. The embers of the camp are lit again.
4. **After.** The door stays open. The One Before cannot leave whole: too much of them is spread
   between the realities. They speak to you from the Mirror, as a friend. Odran's room has an owner.

**Tiers above 20.** Each goes deeper to bring back another piece of the One Before. They are alive,
it never quite ends, and now you go for someone and with their help. The number design is issue
[#41](https://github.com/AlvaroFalcon/arpg_game/issues/41).

**The shard stall changes hands [DECIDED 2027-01-01].** Arehucaz stays the villain to the end. When he is
found out, a **new NPC** takes over the shop, so the game system never stops. It is the same shop; only
who runs it changes. Proposed: the **last nymph** of Act 3, who comes to live in town. The nymphs were almost gone,
so it is a hopeful close, and the way into the realities passes from the one who exploited it to the one
who looked after them. The handover has to happen at the reveal, before the player needs another shard.

## Character arcs **[PROPOSED]**

| Character | Starts | Learns | Ends |
|---|---|---|---|
| The Artificer | "Dwarven glass doesn't break" | His people knew it had failed once | Makes the first honest pane: one with a flaw, signed |
| Escaldón | Knows everything | He was made to forget | Teaches you the name first |
| Ysolde | Carves what sells | Her own family filed the line | Carves it again |
| Odran | Bread and prices | Who the room was for | Leaves the lamp lit |
| Arehucaz | "Take one more. You'll be back." | Nothing; you learn it about him | Beaten, and out of borrowed time; the stall is no longer his |
| The dark goddess | Everybody's suspect | That silence protected the wrong person | Tells the truth, late |
| The goddess | Forgets things | That she remembers perfectly | Apologises, perhaps in the ending scene |

## Names to choose **[OPEN, second round 2027-01-01]**

The first round proposed Canarian myth (Moneiba, Aranfa, Almogrote); the owner asked for another look.
This round looks for myths that already contain our plot: someone is left inside so that another can
leave. The myth is a skeleton and a source of names, not a retelling.

| | **A. Basque (recommended)** | **B. Mesopotamian** | **C. Greek** |
|---|---|---|---|
| The myth | Two brothers study in the devil's cave and one must stay as payment. Atarrabi stays in the other's place; he gets out, but **his shadow is kept inside** | Inanna goes down to her sister Ereshkigal's realm through seven gates, and **may leave only if someone takes her place** | Theseus and Pirithous are trapped in the underworld; Theseus is rescued and **Pirithous is left behind** |
| What it gives us | The one left inside, the swap Arehucaz wants, and the second reflection: a shadow without an owner | The swap as a law, two sisters, gates | The one left behind, forgetting |
| Goddess of the threshold | **Ilargi**, the moon | **Inna** (from Inanna) | **Lethe**, forgetting: the absent-minded one |
| Dark goddess | **Ekhi**, an old name of the sun: her name says she is not the dark one | **Eresh** (from Ereshkigal) | **Mneme**, memory: the one who remembers and keeps quiet |
| The One Before's erased name | **Atarrabi** | **Dumuz** (from Dumuzi) | **Pirith** (from Pirithous) |
| The last nymph, new shard seller | **Iturri**, "spring" | **Geshti** (from Geshtinanna, who offers herself in another's place) | **Echo** |
| The Artificer | **Burdin**, from "iron" | **Girra**, a fire god | **Brontes**, a smith cyclops |
| For | Little used in games, short names, and its *lamiak* are river nymphs | The closest plot | Everyone understands it |
| Against | Few players will catch the reference | Harder names | Very common in games (Hades) |

- In A and B the goddesses are sisters in the myth too (Ilargi and the sun are daughters of Ama Lur).
- If the One Before takes a mythic name, it is the one the town gave them, so there is room for an ordinary one
  from our world (Ellis) that only they remember.
- Versions of these myths differ. The name meanings of Iturri, Burdin, Lethe, Mneme, Girra and Brontes are from general
  knowledge, not checked. A search found no game character called Ilargi, Atarrabi or Ekhi; it was not exhaustive
  (*Sorgina: A Tale of Witches* uses Basque myth). The chosen set gets a full check.
- **Arehucaz is one letter away from Arehucas**, a Canarian rum brand. Before any public release, check the
  trademark or change the spelling, all the more now that he is the villain.

Sources: [Basque figures](https://en.wikipedia.org/wiki/List_of_Basque_mythological_figures),
[Mikelats and the cave](https://buber.net/Basque/2023/04/23/basque-fact-of-the-week-etsai-axular-and-mikelats/),
[Ilargi](https://en.wikipedia.org/wiki/Ilargi),
[The Descent of Inanna](https://www.worldhistory.org/article/215/the-descent-of-inanna-a-sumerian-tale-of-injustice/),
[Pirithous](https://en.wikipedia.org/wiki/Pirithous).

### Lovecraft as an influence **[PROPOSED 2027-01-01, asked by the owner]**

Recommended: take **plot devices** from his dream and mirror stories, and keep the names from the chosen
mythology. Leave out Cthulhu, tentacles and madness: they are the best-known part, the most used in games,
and they clash with "the world is beautiful; what hurts happens to people" (`lore.md` section 2).

| Story | What happens in it | What it gives us |
|---|---|---|
| *The Trap* (1932, published under Henry S. Whitehead's name, written with Lovecraft) | A glass-maker who wants to live for ever builds a mirror that is a prison, and lures people in. Nobody inside ages. A boy who gets out comes back **reversed**: left-handed, heart on the right | Almost our story, with a clue we lacked (below) |
| *The Dream-Quest of Unknown Kadath* | A dreamer crosses the Dreamlands. Nyarlathotep, polite and mocking, offers him passage home and is really sending him to his doom | Arehucaz's manner, and the Deep Dream as a place with its own geography |
| *The Outsider* | The narrator flees from a monster, reaches out and touches a mirror | The One Before, who does not know what they have become; you meet them as if they were the monster |
| *Through the Gates of the Silver Key* | A traveller goes through one gate after another, each further from anything human, with a guide | The mood of Act 3 and of the tiers above 20: wonder and vertigo |

**The reversal clue.** Whoever has been inside and come back is the wrong way round. Arehucaz buttons his
robe on the other side, pays with the left hand, and his portrait faces against everybody else's. It is
visible from the first day and nobody mentions it. In Act 3 the nymph says that those who return from in
between come back reversed, and the player can work it out before the reveal. By contrast the second
reflection in the Mirror is *not* inverted: it is not a reflection, it is somebody looking out.

**The price of time.** In the story, whoever has been inside longer than a natural life turns to dust on
coming out. Here it would explain why the One Before cannot simply leave at the end, and what happens to
Arehucaz when his borrowed time stops.

To settle if adopted: you return from realities unreversed because the Mirror brings you back whole; he left by a
way he forced open. The same rule explains why he cannot use the Mirror himself.

**Rights.** Chaosium, which publishes the Lovecraft role-playing games, says his own writings are in the public
domain; later authors' additions to the Mythos may not be, and "Call of Cthulhu" is its trademark. Project
Gutenberg found no US renewal for *The Trap*. We take ideas, not names or text, which keeps us clear either
way. Not legal advice; recheck before publishing.

Sources: [The Trap, full text](https://gutenberg.org/ebooks/73243),
[Dream-Quest](https://en.wikipedia.org/wiki/The_Dream-Quest_of_Unknown_Kadath),
[The Outsider](https://en.wikipedia.org/wiki/The_Outsider_(short_story)),
[Silver Key](https://en.wikipedia.org/wiki/Through_the_Gates_of_the_Silver_Key),
[Chaosium on the public domain](https://www.chaosium.com/blogfrom-the-qa-isnt-the-cthulhu-mythos-in-the-public-domain/).

## Why it is designed this way

- **It explains the game that exists.** Lives, the tier-15 rule, the Deep Dream, the shard dealer
  and the station quests all get a reason, with no change to their numbers.
- **The enemy has been in town since the beginning,** selling you something useful. The player's own
  habit (buying shards) becomes the plot, and the satire of paid shortcuts gets its point.
- **The feared one helps and the helpful one harms.** The gifts and the shop are the two sides of it,
  and both arrive through game systems.
- **Little text.** Each act needs one question, one turn and one close. The rest is in a line, an
  item or a place, as `lore.md` section 7 asks.

## Alternatives considered and rejected

- **Everything that could have been and was not**, piling up between realities and wanting to
  exist. It was the agent's recommendation; the owner preferred a person. The idea that settling
  realities squeezes them survives in Act 3.
- **An ancient being whose home the Mirror was built through.** Simpler, with no tie to the player.
- **A clean victory over the One Before**, or keeping them as a rival. The owner chose an ally.
- **Arehucaz as a harmless false lead** (`lore.md`, ticket #81). Replaced on 2026-12-27.
- **The One Before using your refused gifts against you.** Now that they are an ally, they lend them.

## What the game would need

Listed only; each item goes through `project-kit:feature`.

- Story quests by highest tier cleared, on top of the six station quests (`scripts/Quests/`).
- The gift choice at the Mirror, its saved state and its balance.
- Two final fights: the One Before, and Arehucaz with an ally beside the player.
- A new NPC for the shard stall, and the handover (per character, like the vendor's stock; decide what a co-op party sees).
- The scenes: death, goddess, second reflection, finale.
- Fixed story realities (Act 3's nymph, the finale) and rare lore objects (camps, tally marks).
- The Deep Dream locked until Act 2. It is open today, so existing characters need a rule.
- Co-op: whose act counts in a party, and who sees each scene.

## Open questions

1. What Arehucaz wants: stolen time and a replacement for the One Before (proposed)?
2. Who takes over the stall: the last nymph (recommended), or someone else?
3. The mythology and the names.
   And whether the Lovecraft devices above go in (recommended: yes, without his names).
4. What the gifts do.
