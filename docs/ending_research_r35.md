# The Pale Keep pull-back

Searched 2026-11-25. The timings below are decisions for Gravemarch. The references describe techniques. None prescribe a duration for this boss.

## From one place to a whole land

- The picnic in *Powers of Ten* gives the audience a place to remember as the field of view expands by orders of magnitude. Give the eye one subject through each change of scale. Start with the figure, keep the dais under the rising camera, then emerge facing the Keep. Let roads and adjacent provinces enter around it. [Eames Office, Powers of Ten](https://www.eamesoffice.com/the-work/powers-of-ten/)
- Santa Monica describes planning the handoff between gameplay and narrative around one continuous camera in *God of War*. Our battle and map are different scenes at different scales. Match the subject and direction of travel on either side of a bank of cloud. Fully cover the lens before requesting the load. Wind can carry the shot while scene activation holds the image. [Santa Monica Studio, An Impossible Camera](https://sms.playstation.com/stories/evolving-our-tech-building-powerful-and-unique-game-talented-creatives)
- In *Civilization VI* a player can center the view on a city and zoom to read its surroundings. Start the map shot close enough to distinguish the Keep’s standard changing hands. Finish exactly where manual map navigation begins. [Firaxis, Civilization VI manual, The Interface](https://steamcdn-a.akamaihd.net/steam/apps/289070/manuals/CIV_VI_25TH_ONLINE_MANUAL_ENG.pdf)
- Unity’s SmoothStep accelerates and decelerates at the ends. SmoothDamp is suited to following a moving target. Our endpoints are known, so take the live poses once and ease a single camera between them. A second following camera would introduce lag at the handoff. Give the first map frames time to settle under cover before starting the reveal clock. [Unity, SmoothStep](https://docs.unity3d.com/kr/current/ScriptReference/Mathf.SmoothStep.html) · [Unity, SmoothDamp](https://docs.unity3d.com/jp/current/ScriptReference/Vector3.SmoothDamp.html)

## Punctuation and silence

- Sakurai describes making big moments legible by briefly interrupting motion, including a short slow-motion release. Hold the impact almost still for a fraction of a second, let the Regent’s falling animation play through, and give the remaining court one collective fall. The bell gets the empty space left by the battle mix. [Masahiro Sakurai, Stop for Big Moments](https://www.youtube.com/watch?v=OdVkEOzdCPw)
- In *Ghost of Tsushima*, wind-borne particles guide attention and individual duels have their own environmental movement. Have dust drift north before the camera follows. The standard, approaching shadow and one green window can tell the story while the HUD is hidden. Place the single title above the standard once it turns. [Sucker Punch, visual effects in Ghost of Tsushima](https://blog.playstation.com/2021/01/12/how-stunning-visual-effects-bring-ghost-of-tsushima-to-life/)
- Microsoft describes letting the player bypass a sequence after it has started and still progress. Reserve two seconds for the impact, then accept a fresh press. Both paths must produce the same ownership, equipment offer and working map camera. [Microsoft, XAG 123](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/123)

## A storm with depth

- The sound team for *Ghost of Yōtei* describes rain surfaces around the listener. Close drops on stone make sense in the courtyard. As the camera climbs, crossfade those distinct taps into the broader sound of heavy rain. Give each bed a separate gain envelope. [Interview with the sound team, weather and wind](https://www.asoundeffect.com/ghost-of-yotei-game-audio/)
- Adobe’s J cut introduces the sound of the incoming shot before the image changes. Let wind arrive before drops, and rain before the cloud breaks open onto the board. Keep those sources alive through the load. Start the score under the last 0.30 s of cloud, after the new scene has settled, so a slow load preserves its swell. [Adobe, J and L cuts](https://helpx.adobe.com/ca/premiere/desktop/edit-projects/trim-clips/perform-j-cuts-and-l-cuts.html)
- Distant thunder loses its sharp onset. A nearby strike sounds more like a crack. Filter the far recording, give the approaching front a separate close recording with an audible tail, and place its attack just after the flash. Keep the rumble under the bell and leave out a second percussion hit at the strike. [US National Weather Service, Thunder](https://www.weather.gov/safety/lightning-science-thunder)
- Roll the cloud shadow across the board before the rain reaches full strength. Keep the warm province colours visible beneath it. Tint the clouds deep petrol and indigo-blue. The flash lights the ground cold blue-white, then the green point in the Keep outlasts it. These are our staging and colour choices, informed by the Storm tier brief and the wind and thunder references above.

## Pass 2 · capture and score measurements

Zoom frames 25–32 showed roughly two seconds of uninterrupted cover. Its load request and settling timestamps were only 0.20 s apart. Rain frames 50–63 hid the castle during the ownership change. These observations set the shorter covered hold, earlier scoring cue and protected opening around the roof. An RMS measurement of the supplied reveal WAV placed its strongest 300 ms window near 7.8 s, which sets the strike at 7.48 s after the map starts opening. [Zoom timeline](shots/round35/ending/pass1/zoom_ending_log.txt) · [Rain capture](shots/round35/ending/pass1/sheet_rain_02.jpg)

## Shot timing

| Seconds after impact | Zoom | Rain |
|---|---|---|
| 0–1 | The bell sounds. The battle mix fades over 0.72 s. The court falls, the tells clear and the camera gathers on the Regent. Sub rumble enters at 0.22. Bone dust begins at 0.88. | Same. |
| 1–2 | Wind enters at 1.14, already audible as the crane starts at 1.50. Pale grains draw together and stream north. | Wind enters at 1.20. The camera starts a shallow sideways push towards the dais. |
| 2–3 | A fresh press can skip at 2.00. The crane rises beyond the settling dust. | First taps on stone at 2.08, then visible drops at 2.23. Wind leans the cloth and flames. Skip opens at 2.00. |
| 3–4 | Tip down towards the courtyard. Enter the cloud at 3.75. | Water catches the light on stone. Expanding rings and splash crowns appear. Cold light breaks over the courtyard at 3.88. |
| 4–5 | Near rain enters the mix at 4.12. The cloud lights from within at 4.67. Filtered cloud thunder starts at 4.97. | Rain reaches full strength near 4.00. The distant roll follows the flash at 4.15. |
| 5–6 | Full cover and map request around 5.17. The cloud continues to move while the map loads. | The drift carries into the crane at 5.50. |
| 6–7 | Follow the map clock below. | The courtyard drops away through slanting rain. |
| 7–8 | | Reach the passing cloud at 7.75. |
| 8–9 | | Near and far vapor cross the lens at different speeds. Internal glow at 8.67, separate cloud thunder at 8.97. |
| 9–10 | | Full cover and map request around 9.17. Follow the map clock below. |

The load waits behind fully opaque cloud. After the map is ready and two frames have settled, the sub hit and score enter 0.30 s before the cloud opens. On a fast load the code allows 0.76 s from the load-cover timestamp to opening, plus the last and first opaque frames of the two eased wipes. The target visible opaque interval is about 0.8–1.0 s. Slow loads extend that interval. Map time below starts as the cloud opens.

| Map seconds | Both cuts |
|---|---|
| 0–1 | Vapor clears in 0.85 s. The camera faces the gate and standard. The rain cut carries more rain and a lower cloud front along the flanks. |
| 1–2 | The standard flips at 1.29. At 1.50 “The Pale Keep has fallen” begins to fade into a dark ruled band above the castle. |
| 2–3 | The title reaches full opacity at 2.25. Letter spacing eases inward. Close rain on stone gives way to the wider bed. |
| 3–4 | Wind moves the low cloud past a slower upper bank. A diffuse pulse at 3.22 lights the folds. The shade reaches ahead of the advancing front. |
| 4–5 | The title fades from 4.01 to 4.80. The camera eases up towards an overhead view within the board. |
| 5–6 | Internal light at 5.40. The lower shelf gathers on both sides of the Keep. |
| 6–7 | Wind and broad rain carry the peak of the front. The protected opening still frames the Keep. |
| 7–8 | At 7.48 the main bolt forks through the shelf. Three cold pulses span 0.34 s. Close thunder follows at 7.63. Pale green light grows inside the gate from 7.67. |
| 8–9 | Hold the green window against the darker castle as the thunder decays. |
| 9–10 | The window starts to fade at 9.30. The front starts withdrawing at 9.65. |
| 10–11 | The final pull towards the navigable camera begins at 10.35. The window fades out by 10.54. |
| 11–12 | The board widens. Rain and wind diminish, and the score begins to resolve. |
| 12–13 | Peripheral table props enter during the final pull. |
| 13–14 | The northern band settles by 13.70. The exact MapPan pose is reached by 13.80. At 14 the normal result and paid gear choices open. |
