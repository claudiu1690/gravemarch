# Round 36: sound direction, what "epic" means here (Fable, 2026-11-26)

_For the Audio lane and for whoever shortlists packs. Owner note 13: "the music doesn't suit it... the effects for the
skills are either not there or not epic enough". Design only: I cannot hear anything, so this says what to aim for and
how to judge it, not which file to use. `docs/audio_audit_r36.md` did not exist when this was written; where its
findings disagree with a guess here, the audit wins. Levels are start values against the round 35 mix
(`docs/audio_state_r35.md`)._

## The one rule
**The player's power must be the loudest, deepest and longest sound in the fight.** Today a skill is one mid-weight
sound among a hundred bone hits. Epic is not "more sounds": it is **weight** (low end), **shape** (a build, a hit, a
tail) and **room** (everything else steps back for a moment).

## Anatomy of an epic skill sound: four layers
Every skill, Sigil and ultimate is built from the same four parts. A skill with fewer than three is "not there".

| Layer | What it is | Length | Frequency home | Job |
|---|---|---|---|---|
| **1. Tell** (wind-up) | an in-breath: a short riser, a rune hum, a blade drawn back | 150 to 400 ms, ends exactly on the hit frame | mids, rising | tells hand and ear the hit is coming |
| **2. Impact** | the body: a hard transient plus a low thump | 80 to 250 ms | **sub and low, 50 to 150 Hz**, plus a crack at 2 to 5 kHz | the weight. This is the layer that is missing today |
| **3. Element** (the magic shimmer) | what kind of power it is: see the table below | 300 to 900 ms, starts with the impact | highs, 3 to 10 kHz | identity: you know the Domain with your eyes shut |
| **4. Tail** | the space ringing after: a boom decaying, a bell, debris, a choir breath | 0.8 to 2.5 s, quiet | low-mids, wide stereo | scale. Long tail = big spell |

- **Small skills** (the ones that fire on their own, several a second): layers 2 and 3 only, short, quiet, and a light
  tail every third cast at most. They must not turn into a wall.
- **Pressed skills** (the X skill, the roll): layers 1, 2, 3 and a short tail.
- **Sigils and ultimates** (rare, chosen): all four, the longest tail in the game, plus the **duck** below.

## Element layer by Domain (so each school has a voice)
| Domain | Sounds like | Avoid |
|---|---|---|
| **Bone** | dry cracks, a rattle of many bones, a hollow knock; deep and woody | wet gore, cartoon xylophone bones |
| **Frost** | glass and ice: a sharp crystalline crack, then a thin singing ring, air freezing | sleigh bells, sparkle "magic wand" chimes |
| **Hex** | a voice reversed, a low choir breath, a detuned hum that bends downward | sci-fi lasers, synth zaps |
| **Ash / fire** | a deep whoosh of flame with a roar under it, then crackle and falling cinders | a single "fwoosh" with no low end |
| **Blood** | a heavy wet thud, a heartbeat-like double pulse, a sucking pull-back | splatter comedy; anything shrill |
| **Iron** | struck metal with long ring: anvil, great bell partials, chain | thin sword "shing" with no body |
| **The hero's steel** (basic swings and hits) | already rebuilt in round 35: keep | |

## What makes it epic (do)
1. **Low end on every pressed skill and every Sigil**: a sub thump around 60 to 90 Hz under the impact. If the pack's
   magic sounds have none, layer one of its cinematic hits or booms underneath at -6 dB.
2. **A gap before the hit.** 60 to 100 ms of near silence between the tell and the impact makes the impact feel twice
   as heavy.
3. **Duck the world.** When a Sigil or ultimate fires: the horde bus and music drop **6 dB for 400 ms**, then recover
   over 600 ms. Pressed skills: 3 dB for 200 ms. (The Lord's entrance hush already does this to music; reuse it.)
4. **One voice per power.** A second cast of the same Sigil cuts or fades the first tail; never stack three tails.
5. **Pitch says size.** Bigger rank or evolved skill = the same sound pitched down 2 to 3 semitones with a longer tail,
   not a different sound.
6. **Kills answer the skill.** When one cast kills 10 or more, add a single low "mass fall" layer (bones collapsing,
   bodies dropping) instead of 10 separate death sounds.

## What kills it (avoid)
- Thin, bright, short "UI magic" sounds: chimes, twinkles, zaps, 8-bit sweeps.
- High-pitched whooshes with no body: they read as arcade, not as dark fantasy.
- The same sample on every cast with no pitch or take variation: it becomes a machine gun within a minute.
- Long tails on auto-firing skills: after 30 seconds it is mud.
- Comedy and gore-for-laughs. Serious tone, as everywhere.
- Anything in the 2 to 4 kHz band held longer than 300 ms at volume: it tires the ear over a 6-minute battle.

## How loud, next to the horde
Relative to an ordinary sword hit on bone (call that 0 dB, the round 35 `hit.bone`):

| Sound | Level | Notes |
|---|---|---|
| Horde footsteps, idle rattle, far deaths | -14 to -10 dB | a bed, never the foreground; limit to a handful of voices |
| Enemy hits and deaths near the hero | -4 to 0 dB | as today |
| Hero's sword swings and hits | 0 dB | the reference |
| Auto-firing skills | **-3 to 0 dB**, short | present but under the sword |
| Pressed skill (X), impact layer | **+3 dB** | clearly above the fight |
| Sigil / ultimate, impact layer | **+6 dB**, with the duck | the loudest thing the player causes |
| Elite and captain tells (the red warning) | +2 dB, dry, mid-high | must cut through everything: it is information |
| Boss attacks (Lords, the Regent's sweep and slam, the bell) | +5 to +6 dB | equal to a Sigil; the bell stays his alone |
| Level-up, Sigil-choice sting | +3 dB over a ducked mix | |
| Music | -16 dB as today in the fight; up 3 dB when fewer than 10 enemies are alive | it should breathe with the fight |

Priority when voices run out: boss tells, elite tells, hero skills, hero hits, music, then the horde. The horde is the
first thing to lose voices, never the hero.

## Music

**Why the current track misses** (my reading of the note, not a hearing): one 43-second cinematic loop at about
112 BPM under a 6-minute fight repeats eight times, and a trailer-style cue has no room for the fight's own rhythm.

**What fits Gravemarch: slow, low, human and old.** A march to the grave, not a trailer.

| | Mood | Tempo | Instruments | Shape |
|---|---|---|---|---|
| **Battle (Hold, March, Arena)** | grim resolve; you are outnumbered and advancing anyway | **80 to 100 BPM**, a steady march or a slow 6/8 | low strings (cellos, basses) carrying an ostinato, war drums and frame drums, a low male choir on open vowels, a tolling bell, a lone bowed or reed instrument (hurdy-gurdy, nyckelharpa, low whistle) for the tune | **2 to 4 minute loops**, or two to three layers (drone / drums / choir) that come in as the fight grows: quiet first minute, full by the surge. No big melody that repeats every 40 s |
| **Lord duel, the Regent** | dread, then fury | 100 to 120 BPM | add brass swells (low horns, trombones), anvil or chain hits, choir louder and with words | a distinct cue, or the battle cue's top layer; the Regent keeps his bell |
| **Conquest map** | cold, wide, patient: a war table at night | free time or below 70 BPM | drone, a single voice or solo string, sparse harp or lute notes, wind | very quiet, long (3 minutes or more), almost ambience. Silence was chosen in round 35; a bed this sparse is better than silence and better than a tune |
| **Title** | the same as the map with the main theme stated once | | solo instrument, then choir | |
| **Victory** | relief, not triumph: a held chord, one bell | | strings and voice | 6 to 10 s sting |
| **Defeat** | a breath out | | low strings, one drum | 4 to 6 s sting |
| **The Regent's ending** | awe, then threat | starts with no pulse; a slow pulse when the storm comes | solo voice or choir alone after the kill; thunder is the percussion; low brass on the lightning | follow the ending brief's beats (the bell, the dust, the storm, the green light). It must **not resolve**: it ends on an open, unsettled chord, because he comes back |

**Avoid in music:** electric guitars, synth arps, dubstep-style drops, heroic major-key fanfares, "epic trailer" risers
every eight bars, anything that sounds like a mobile game or a Marvel film. Also avoid pure horror ambience with no
pulse in battle: the fight needs a march under it.

**The test for any battle track:** play it under a muted 6-minute battle capture. If by minute three you notice the
loop point, or you want to turn it down, it fails.

## For the pack audit and the shortlist (what to look for)
- **In the owned Gamemaster pack first:** any cinematic hits, booms, sub drops, risers, whooshes with low end, bells,
  choir or drone beds, thunder, stone and metal impacts. These are the missing layers 1, 2 and 4, even if its "magic"
  folder is thin. List what exists per layer and per Domain; mark each skill and Sigil **covered / partly / missing**.
- **Music in the owned pack:** anything slow, in a minor mode, with drums and low strings and a loop of 90 s or more;
  anything delivered as stems or layers is worth more than a finished mix.
- **If buying:** judge a pack by (1) heavy magic and elemental impacts with separate low layers, (2) dark-fantasy music
  with long loops or stems (battle, boss, map), (3) a licence that allows a commercial Steam game with no per-copy fee
  and no attribution requirement on the store page, (4) WAV at 44.1 or 48 kHz. Price and licence text go to the owner
  as found; nothing is bought without the owner's yes.
- One SFX pack and one music pack by the same hand sound better together than five mixed sources.

## Proof for the owner
1. A **before/after clip** of 30 seconds of the same battle: old mix, then new (skills layered, duck on), same seed.
2. A **skill sheet**: every skill, Sigil and ultimate with its four layers named (file per layer) and "covered /
   partly / missing".
3. **Three music candidates per slot** (battle, boss, map) as 60-second clips under real battle sound, for the owner's
   ear. The owner picks; nobody else does.
