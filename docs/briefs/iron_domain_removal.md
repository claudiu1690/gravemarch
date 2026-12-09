# Remove Iron entirely? (Fable, 2026-12-04)

Design advice only. No code, scene, asset or build was touched.

**Short answer: yes, remove it.** Iron already stopped being a playable Domain on 26 Nov. What is left is a
name in the code and, since today, a label on the map. Removing it finishes a decision you already made.

## 1. What Iron is today

You retired Iron as a Domain on 2026-11-26 ("Iron becomes the Knight-Marshal's own kit; four Domains on the
map"). Checked in the code and in `docs/domains_state_r37.md`:

| Thing | State today |
|---|---|
| Active Domains | Four: Frost, Hex, Blood, Bone (`BuildData.Domains`). Iron and Ash are only in the enum. |
| Iron skills | None. Weapon Attack, Bulwark and the Sorcerer's Staff Bolt are "no Domain" skills. The code stores `Domain.Iron` on them only as a filler value. |
| Iron Domain bonuses (3/6/9) | Not in the bonus table (12 bonuses, 3 per active Domain). The old Iron branches are still in `Hero.cs` and `Enemy.cs` but cannot fire. |
| Iron runes | None. Runes are 4 Domains x 3 grades = 12 (`RuneBook.RuneDomains`). The task note "2 per Domain" does not match the code. |
| Iron Sigil | "Iron Oath" still exists by name. It was moved under Frost. No Lord is Iron any more, so it looks unreachable in a new run (to confirm when implementing). |
| Iron Lord | The Lord of Brandholt now fights as Frost. |
| Iron gear | Re-assigned to Frost/Hex/Bone on 26 Nov, then all items were cut on 30 Nov. |
| The Knight's tie | His "home province" was Iron on the old conquest map. Today he keeps a fixed +8% damage and 8% less damage taken (`Stats.MarshalBaseBonus`), with no Domain label. |
| Map region | New today: "Iron: the undead's keep lands (Keep Terrace, Redwater Gate)" in `march_territory_map.md`. This is the only place Iron came back. No march node is Iron; Keep Terrace is Frost in `MarchRun.cs`. |
| Card colour | Neutral cards use Iron's steel blue. |

So Iron owns no skill, no rune, no bonus and no Lord. It is a leftover plus one map label.

## 2. For and against

**For removing**

- Nothing has to be re-homed. That work was done in round 37.
- A clean 2 v 2: undead hold Frost and Bone, demons hold Hex and Blood. Each faction teaches two Domains.
- The step-12 count already assumes four Domains: 8 skills per hero at 2 per Domain is 4 Domains.
- A region named Iron would give no Iron points, skills or runes. A player would ask what Iron is and find nothing.
- Bringing Iron back for real would cost 2 Knight skills, 2 Sorcerer skills, 3 runes, 3 bonuses, a Lord and a Sigil, each with its own effects (your rule: no recycled VFX).
- Less dead code and fewer old labels leaking into screens (one did in round 37).

**Against removing**

- "Steel and shield" is a natural Knight fantasy, and Iron was the only defensive Domain. Without it, defence lives in Bulwark, Crimson Aegis and the Knight's base bonus only.
- Four Domains is at the low end for build variety. The benchmark page suggests 5-6 fields per faction and 3-4 heroes; it does not set a Domain count, so this is my read, not a sourced number.
- The undead get two regions instead of three on the map, so the keep lands need another identity.

The "against" points are about wanting more Domains later, not about Iron as it stands. They do not justify keeping an empty one.

## 3. Recommendation: remove it, and close Ash at the same time

**Skills, runes, Sigil**

- Weapon Attack, Bulwark, Staff Bolt: stay as they are, no Domain. They are the heroes' own kit.
- Bulwark keeps its name and its "iron burst" line. Iron as a metal is fine; only the Domain goes.
- Runes: no change (12, none are Iron).
- Iron Oath Sigil: cut it. If you like its ability, keep the ability under a Frost name instead (see question 3).
- Names such as Ironmaw, Ironshod and Grave-iron are place and metal names. Leave them.
- Neutral cards keep the steel-blue colour, called "neutral" from now on.

**The Knight's home Domain**

None. He is the Marshal: sword, Bulwark and his base bonus. On the hero-select screen show "starting skill"
and drop "starting Domain" for him, or show the Domain of the first step of the road.

**The keep lands**

Fold them into Frost. The Pale Keep sits on frozen high ground; the graveyard below it is Bone.

- Frost region: Keep Terrace, Rimewatch, the Pale Causeway and the approach to the Keep. Blue stone, battlements, snow particles.
- Bone region: Cold Harrow, Graven Hollow, the graveyard fields.
- This also answers the asset note in the map brief: we own no snow ground or ice models, and Rimewatch already uses the Keep Terrace field. A Frost region built from the keep kit needs no new snow art.
- The Pale Keep itself is the goal of the march, not a region. It can keep whatever Domain the re-deal gives it.

**Ash**

Settle it now: no Ash for Early Access. In code Ash already folds into Blood. A fifth Domain would break the
2 v 2 split and add the same content bill as Iron. If the game earns a third faction after launch, Ash is the
natural Domain to arrive with it. "What is Bone" is already answered in the game (Brittle: foes take more
damage) and today's map gives it a home (the graveyard).

**Final picture**

| Faction | Domains | Regions |
|---|---|---|
| Undead | Frost, Bone | Frozen keep lands, the graveyard |
| Demons | Hex, Blood | Two demon regions |

## 4. Cost: small

- **Design and docs (now):** change one line in `march_territory_map.md` (keep lands become Frost), close the Ash item in step 12 of `plan.json`, record the decision.
- **Code (later, when you ask):** small to medium clean-up with no gameplay change. About 70 runtime mentions, most of them the filler value on no-Domain skills and passives, plus dead bonus branches (`Hero.cs`, `Enemy.cs`), colour tables (`BuildData.cs`, `GearLooks.cs`, FX hook), the Sigil id (`Battle.cs`, `GMSigilChoice.cs`), old-save translation (`Campaign.cs`, `ProvinceDomains.cs`) and editor test fixtures.
- Cleanest route for the coder: rename the enum value to a neutral name (for example `None`) instead of deleting it, because the code needs a filler for no-Domain things. Ash sits in the middle of the enum, so deleting it shifts saved numbers; that needs care.
- The map re-deal of Domains per region is already needed by today's map direction, so it is not an extra cost of this decision.
- No art, VFX, audio or animation work.

## 5. Questions for you

1. Keep lands: fold into Frost (my pick), or make them a no-Domain final region around the Keep?
2. Ash: confirm no Ash for Early Access, so step 12's open item closes with four Domains.
3. Iron Oath Sigil: cut it, or keep its ability under a new Frost name?

---

## Owner decisions (2026-12-04)

- **Iron goes.** The game keeps four Domains: Frost and Bone for the undead, Hex and Blood for the demons.
- **The keep lands fold into Frost** (Keep Terrace, Rimewatch, Pale Causeway).
- **No Ash for Early Access.** Ash is kept for a possible third faction after launch.
- **Iron Oath Sigil:** the owner's rule was "if we already have the VFX approved for it, keep as Frost; if not, cut it". Its effect, an iron shockwave that staggers and throws back everything within 7 m, was in the Sigil effects approved in step 0 ("Sigil spell effects for every skill, rune and burst (approved)"). So it **stays, as a Frost Sigil**. The code already treats it as Frost (docs/domains_state_r37.md). Whether it gets a Frost name is to be settled when it's implemented.
- Code clean-up is for later: no gameplay change, rename the enum value rather than delete it. Not started.
