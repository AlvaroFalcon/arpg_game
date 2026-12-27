# Art research: how to make all the art match the new Arcanist

Status: **adopted by the owner on 2026-12-27**. How it works now is in [`art-pipeline.md`](art-pipeline.md) ->
"Sculpted sprites"; this file keeps the research behind it. The skeleton came first; the
rest of the art followed the same day.

Owner brief: *how people make 2D game art now, whether the newest Claude is better for it, and what
strategy makes all our art homogeneous. Only spend: the Claude subscription. Pretty and detailed, about
like the new Arcanist.*

## Why the art does not match today (measured on 2026-12-27)

| | Arcanist (new) | The rest |
|---|---|---|
| Size of an art pixel | ×1 | monsters, pickups and floors ×2, some props ×2.5, bosses ×3 and ×3.5 |
| Colours | 34 | 557 in all the art; **none** of the monsters', bosses', props', icons', items', tiles' or portraits' colours are among the Arcanist's |
| Colours per monster | - | 4 to 8 |

## What people do

- **Claude cannot generate images.** The official docs say it is "an image understanding model only"
  ([vision docs](https://platform.claude.com/docs/en/build-with-claude/vision)). It makes art by writing
  code that draws, then looking at the result and fixing it.
- **Agent + paid image model** (GPT Image, PixelLab, Retro Diffusion). The most popular toolkit,
  [agent-sprite-forge](https://github.com/0x0funky/agent-sprite-forge), treats code-drawn art as "the last
  resort". Out: it costs money.
- **Local open models in ComfyUI** (free, needs a GPU). [SpriteKiln](https://github.com/brunocpf/spritekiln)
  uses the models we already have, and admits hand fixes, detached weapons and swapped sides.
- **3D as a throwaway step, then pixels.** Dead Cells did it with one artist
  ([80.lv](https://80.lv/articles/interview-with-the-developers-of-dead-cells)). A 2026 comparison for
  8-direction sprites also preferred it: "No single model we tried does this consistently; a pipeline does"
  ([from-words-to-walk-cycles](https://github.com/facilized-pbustamante/from-words-to-walk-cycles); a draft, not
  peer reviewed).
- **Claude drawing by code with strict rules**, e.g. [codixel](https://github.com/mankidev/codixel) (MIT):
  start from a reference, few colours, check every step.

## What we tried

`docs/prototypes/art-bench/`: Claude, numpy and Pillow only, no image model, no GPU. The palette is
built from the Arcanist's ramps plus the ones it lacks (bone, iron, stone, ember, hair).

![Today, the test and the Arcanist](../prototypes/art-bench/comparison.png)

| Route | Good at | Bad at |
|---|---|---|
| Drawn in 2D, pixel by pixel | Faces, front detail | One view; every other view and frame is drawn again |
| Modelled in 3D by code, turned into pixels | Three views and the walk come from one model; light, outline and palette are always the same; non-humanoids | Small faces are mush |
| **3D body + hand-drawn face** | Both | The face needs one drawing per direction |

Limits: four subjects (skeleton, warrior, colossus, chest), 1 to 3 rounds each. Attack animations, portraits, icons
and tiles were not tried. No comparison with other Claude models: community posts show no controlled one either.

## The strategy

1. **One style contract**, short and checkable: one art pixel is the same size everywhere (×1, the Arcanist's);
   one master palette of ramps with 5 tones; light from the upper left; one dark outline colour; the
   Arcanist's head-to-body proportions for humanoids.
2. **One tool per kind of art, all reading the same palette file.** Characters, monsters, bosses and props: 3D by
   code + hand-drawn face. Icons, items: drawn in 2D. Floors: 2D at 32×32 instead of 16×16.
3. **An art check in `scripts/check_all.sh`** that fails on colours outside the palette, half-transparent pixels
   or wrong frame sizes.
4. **Every new piece is reviewed next to the Arcanist**, first on a sheet, then in a `RunCapture`.
5. **Image models stay for ideas and for the portraits** (see below), not for sprites.

Order: the skeleton in the game first (the go/no-go), then the other monsters, bosses, classes, props, icons
and floors.

## The portraits (2026-12-27, later)

The first sculpted portraits were very ugly (the owner's words): the class's model from close, with the same frontal
face eleven times. Four ways out were compared, with the same rule: no spend beyond the Claude subscription.

| Way | Result |
|---|---|
| A finer 3D bust | What we had. Balls and boxes give volume, not a face |
| Claude draws it in 2D, as vectors in code | Tried with the Arcanist at 96×96: clearly better than the bust, but stiff, and every face is long work |
| **A free image model, then our palette** | **Chosen.** By far the best, and the same model and prompt make them one family |
| The owner generates them with ChatGPT | Not needed. The converter takes any picture, so one can still replace a portrait |

The model is [FLUX.2 Klein 4B](https://huggingface.co/black-forest-labs/FLUX.2-klein-4B) (Apache 2.0), which runs on the
processor of a cloud session with [stable-diffusion.cpp](https://github.com/leejet/stable-diffusion.cpp): 512×512 in 4
steps, about 4 minutes. What we learned:

- **It draws pixel art without a LoRA** if the prompt asks for it, on a grid of 4×4, so 128×128 loses nothing.
- **The colours are what makes a picture look foreign**, not the drawing. Snapped to the whole palette, skin went
  yellow and shaded faces grey. Limiting each portrait to its sprite's ramps, plus two skin ramps made for this
  (`flesh`, `dusk`), solved it.
- **Light effects spill on the backdrop** ("soft holy light" painted a glow behind the Paladin). Repainting without it gave a
  worse face twice, so the converter learned to cut such a backdrop out (`glow` in `picture.py`).
- Not tried: [Z-Image-Turbo](https://huggingface.co/Tongyi-MAI/Z-Image-Turbo) and Qwen-Image with
  [a pixel portrait LoRA](https://huggingface.co/svntax-dev/pixel_portrait_lora_v1-lora). Left out for their
  non-commercial licence: [Anima](https://huggingface.co/circlestone-labs/Anima) and FLUX.2 Klein 9B.
- **If the game goes to Steam, AI-made art that players see has to be declared** in its content survey
  ([the rules as reported in January 2026](https://www.videogameschronicle.com/news/valve-has-significantly-rewritten-steams-rules-for-how-developers-much-disclose-ai-use)).

## Licences checked on 2026-12-27

- Usable: FLUX.2 Klein 4B, Qwen Image Edit 2511,
  [the 32×48 LoRA behind the Arcanist](https://huggingface.co/svntax-dev/pixel_spritesheet_4walk_combat_32x48_v1)
  and [Limbicnation's pixel-art LoRA](https://huggingface.co/Limbicnation/pixel-art-lora): all Apache 2.0. The
  32×48 LoRA's page does not state its training data's licence.
- Avoid: Qwen-Image 2.1 and RD Flow 64 (non-commercial), the Octopath LoRA (no permission to sell images), as
  reported by [sprite-art-pipeline](https://github.com/mortiery/sprite-art-pipeline) and SpriteKiln.

## Open questions

- Bosses at ×1 need big frames (the Colossus is about 112×98 px on screen today). Same size or resize them?
- Does the Arcanist get its colours snapped to the master palette, or does the palette adopt all 34?
