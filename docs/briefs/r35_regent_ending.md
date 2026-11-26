# Round 35: the Pale Regent's ending and the Storm reveal (Fable, 2026-11-25)

_For Codex Ending. Design only; all times are start values to tune. Effect and sound names were checked to exist in the
project or the owned pack list; none was watched or heard this session. Today the kill shows the banner "THE REGION IS
YOURS / The map's boss has fallen." and the normal result screen (`GM.cs` about line 880)._

## What it must do
1. Make the kill feel like the biggest moment of the campaign so far.
2. End **on the conquest map**, not on "The End" or credits.
3. Show that **Storm is coming** and that **the Regent comes back**. Never say or show that he is destroyed for good.

## Part 1: in the Pale Keep (about 7 s, not skippable)

| Time | On screen | Sound |
|---|---|---|
| 0.0 s | The killing blow. Time runs at 30% for 1.2 s. Every other enemy drops where it stands (the normal death fade, no XP, no loot). The hero cannot be hurt from here on. | Battle sound and music duck to near silence. **One stroke of the bell** (event `bell`): it is his sound. |
| 0.0 to 2.5 s | The Regent plays his own death clip and holds its last frame. The violet Hex flame on his greatsword goes out. The green rune ring and wightfire on the dais fade to dark. Camera: eases 15% closer to him, no cut. | The bell rings out. Low rumble (`cinematic_deep_bass_rumble_01`, already in `victory`). |
| 2.5 to 5.0 s | **He does not burst or burn.** His body comes apart into bone dust (the dust his sword already sheds, more of it) and the dust is **pulled up and north** in one thin pale-green stream, over the wall and away (Dark Fortress `FX_Spirit_Lines_01`, `FX_SpiritFire_01`). His greatsword stays, standing point-down in the dais. | A long rising breath: `casting_charge_matter_grow_01` (already `regent.runes`), fading up and out. |
| 5.0 to 7.0 s | Banner, high on screen: **THE PALE KEEP IS YOURS** / "The Regent is beaten, not ended." | Silence under it, wind only. |
| 7.0 s | The loot and result screen as today (the boss reward is unchanged). | `victory` without a second bell. |

- The dust stream going north is the whole message: he left. No corpse stays on the dais.
- The result screen's button reads **"Back to the Harrowmark"**. No "The End", no credits, no "campaign complete".
- Words to avoid everywhere: dead, slain, destroyed, gone, forever, the end. Use: beaten, broken, driven out, falls.

## Part 2: on the conquest map (about 20 s; any key skips after 2 s, straight to the last state)

Input is locked. The camera stays at the map's normal pose and only leans in slightly toward the Pale Keep.

| Time | On screen | Sound |
|---|---|---|
| 0 to 3 s | The Pale Keep turns ours as any province does (`SetOwner`): blue cloth, orange seal, ember wash over its land. Its green light goes out. | Map drone only. One soft bell. |
| 3 to 6 s | Title: **THE HARROWMARK IS YOURS**, and under it the true count: "N of 20 provinces held". A beat of calm. | Quiet. |
| 6 to 10 s | A shadow comes down the map from the top edge, behind the Keep: dark cloud over the war-hide, deep blue-green, never grey (`FX_Fog_Big_01` tinted, or dark cloud cards). The map's small lights dim by about a third and flicker. Our banners start to stream sideways. | Wind rises. Far thunder (`thunder_lightning_strike_rumble_*`). |
| 10 to 13 s | **One lightning strike** lights the whole map cold blue-white for a blink (`FX_LightningStrike_01` or Dark Fortress `FX_Lightning_01`, plus one light pulse). **In that blink a pale green light burns in the Keep again**, then it is dark. Rain begins to fall on the map (`FX_Rain_01`). | The crack, close. Rain (`rain_heavy_*`). If the owner likes it: the 15 s `music_cinematic_reveal` from here. |
| 13 to 17 s | By the land's name a second line writes itself in: **STORM** with a lock, and under it: "The dead return better armed, under a worse sky. So does the Regent." Small tag: **Coming**. The Night line above it gets a mark: won. | Thunder rolls away. |
| 17 to 20 s | The storm draws back to the top edge of the map and **stays there**: a dark band with a flicker now and then, for the rest of this save. Rain stops over the board, lights come back. Input returns. | Rain fades; a faint far rumble stays in the map's sound bed. |

**After the reveal**
- The map keeps: the storm band at the top edge, "Night: won" and "Storm: Coming" by the land's name. This is the
  standing promise; a player who skipped still sees it.
- The player can go on taking the remaining Night provinces. Nothing is closed.
- Storm cannot be started yet. Hovering the Storm line shows only: "Coming." No date, no feature list beyond the one
  line above.

## Rules
- **Colour:** the storm is deep blue-green with a cold blue-white flash (the Storm tier's colour in
  `r34_tier_design.md`). No red, no magenta, no pale gold in the reveal. The one green light in the Keep is the Court's
  green, as everywhere.
- **Plays once per save.** Set a "reveal seen" mark when it starts, so quitting mid-way lands on the last state. Killing
  the Regent again on Night plays Part 1 and only the first 6 s of Part 2.
- **Save:** record the highest tier cleared for the Harrowmark (Night) now, apart from Domain points.
- **Text** sits high, clear of the map's centre, in the style of the existing banners. Plain words, no rank numbers.
- **Sound:** the bell stays the Regent's and victory's only. Round 34 logged a Storm reveal set (thunder, drum, horn);
  I did not find those event names in `GMAudio.Events.cs`. Use them if they exist, else the clips named above from the
  owned pack. Any new clip goes through Codex Audio's list, not this lane.

## Notes for the lead
- The kill banner text lives in `GM.cs` (not in Codex Ending's files): one line to change, by Core A or with leave.
- Whether the map has a visible light in the Keep's castle piece to re-kindle was not checked; if not, flash the Keep's
  own province light green for the blink instead.
- **Owner's ear needed:** `music_cinematic_reveal` under the storm, or thunder and rain alone. My pick: try the music.
- **Owner's words needed:** the two lines of text ("The Regent is beaten, not ended." and the Storm line). They are
  suggestions.

## Proof before the owner sees it
A clip from the player build of both parts, and three stills: the dust stream leaving, the lightning blink with the
green light in the Keep, and the map after the reveal with the storm band and the Storm line.
