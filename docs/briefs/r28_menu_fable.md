# Fable: three real main-menu designs (lead, 2026-11-24)

## Why this exists
The owner asked for more work on the main menu ("needs a little bit more work.. don't know what yet"). Round 27's
renders only changed the **background**; the buttons, panel, layout and title were today's, and the owner was
angry: "you haven't changed menu at all.. you just changed the fucking background". Then: "yes let fable do 3 real
menu designs". So: **the menu itself must change** in every design: layout, buttons, what it shows, title, motion.
A background alone is not a design.

## Today's menu (facts)
- Screenshot: `docs/shots/round27/corea/final_build/domains/01_title.png`. A dark oak framed panel on the left with
  a crimson crest rail on top; five plain text buttons stacked: Continue (only with a save), New Game, Options,
  Credits, Quit; the title "Gravemarch" in gold blackletter top centre-right; the scene is Gallowgate's graveyard
  gate with a green light beam.
- Code: `Assets/Gravemarch/UI/Scripts/GMTitleScreen.cs` (45 lines: five buttons, Continue hidden without a save).
- Owned UI art: Synty fantasy UI (buttons, panels, frames, icons); the game's own fonts; the Armoury and conquest
  map screens exist and can be shown or linked from the menu.
- Data the menu can read today: whether a save exists; the save's land, tier, provinces held (x / 20), the hero's
  level, gear and Sigils (the Armoury reads them). Read `docs/briefs/r23_step5_context.md` if you need more.

## Owner rules that apply
Serious tone, never chibi or candy; never grey or washed out; plain words, every control labelled; owned art only,
no AI characters; red is for elites, captains and bosses, magenta for the enrage. "Match the reference" when the
owner names a game. The owner hates flat single-tone panels; textured dark panels were chosen before.

## What to write: `docs/briefs/r28_menu_designs.md`
Three **different** designs. For each:
1. **One line idea** and the feeling it gives.
2. **Layout:** a sketch in text (where each element sits on a 1920 x 1080 screen, with sizes).
3. **What it shows:** the buttons and their exact words; any Continue card (what it shows from the save); any
   other panels (hero, campaign progress, news, settings shortcuts).
4. **Button and panel style:** shape, texture, colours (hex), hover and selected states, fonts.
5. **Title treatment.**
6. **Motion:** how the menu appears, hover feedback, what pressing Continue / New Game does (transition).
7. **Background:** which scene and camera (you may reuse A gate, B war table, C terrace from round 27, or none).
8. **Cost:** what exists vs what must be made, in owned art.
Then a short **render brief per design** so an Opus agent can mock it up in Unity at 1920 x 1080 as a still that
shows the whole menu (including the hover state of one button and the Continue card with a real save).

Keep it under about 3 pages. Mark your pick. Report back a short summary.
