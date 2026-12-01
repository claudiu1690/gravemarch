using System;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================================================================
// GRAVEMARCH: the shared contract between gameplay (Core), UI and World (2026-11-17).
// Gameplay WRITES these values and raises the events; UI only READS them and calls the request methods; World provides
// scenes and markers. Change this file only by agreement (the lead integrates). Nothing here comes from Karrowfell.
// =====================================================================================================================

public enum Domain { Bone, Frost, Hex, Ash, Blood, Iron }
public enum Form { Strike, Projectile, Zone, Summon, Ward }
public enum CardKind { NewSkill, SkillLevel, Rune, Evolution, Keystone, Boon, Mastery, Passive }   // (Core, additive 2026-11-19, round 17) Mastery (and Capstone), Passive   // (lead, additive 2026-11-18) Boon = filler card such as Field Dressing
public enum FlowState { Title, CreateHero, ConquestMap, Battle, LevelUp, Paused, Result, ChooseHero
#if GM_SANDBOX
    , SandboxMenu
#endif
    , MarchRoute, MarchResult, MarchTravel
}
// (Core, additive 2026-11-20, round 19: gear and loot, brief r19_gear section 8)
public enum GearSlot { Weapon, Armour, Helm, Gloves, Boots, Trinket }
public enum Rarity { Worn, Tempered, Lordly, Ancient }

/// (Core, additive 2026-11-20, round 19) one piece of gear, ready to show. `uid` names this piece (equip / salvage / temper
/// by it); `id` names its item (the ledger). Empty worn slots are views with uid "" and the slot set.
[Serializable]
public class GearView
{
    public string uid = "", id = "", name = "";      // name without the rarity, e.g. "Rimewatch Helm"
    public string title = "";                        // e.g. "Rimewatch Helm, Tempered"
    public GearSlot slot; public Rarity rarity;
    public Domain domain; public bool noDomain;      // the Domain colour of the card background (Iron when noDomain)
    public bool relic; public string signature = ""; // a relic's boxed line under the heading "Relic" ("" for others)
    public Sprite icon;                              // a white icon (Synty HUD stand-ins until the owner approves item art)
    public string iconPath = "";                     // its Resources path, e.g. "GearIcons/helm"
    public List<StatRow> lines = new();              // what it gives at this rarity: label "Damage", now "+6%"
    public string firstLine = "";                    // the first line as one sentence, for the pickup notice
    public string source = "";                       // where it came from, e.g. "Warden's chest, Cold Harrow"
    public bool isNew;                               // an item never owned before (the "New" mark)
    public bool better;                              // more budget than the piece worn in its slot (the small arrow)
    public bool worn;                                // on the hero now
    public int salvage;                              // Grave-iron it gives when salvaged
    public List<StatRow> temperLines = new();        // the lines one rarity up (the Temper preview); empty when it cannot be tempered
    public int temperCost;                           // Grave-iron to raise it one rarity (0 = cannot: Ancient, or above the tier's cap)
    public bool canTemper;                           // temperCost > 0 and you have that much
    // (Core, additive 2026-11-20, round 20: weapon types) weapons only; "" for other slots
    public string weaponType = "";                   // "Sword", "Axe", "Mace", "Greatsword"
    public string typeLine = "";                     // e.g. "Axe. Wide cuts. Strikes 4 foes. They Bleed." (cards, Armoury, Spoils)
    public bool firstOfType;                         // the first weapon of a new type: the pickup notice shows typeLine as its second line
    // (Core, additive 2026-11-21, round 21) the Soldier's Sword: the start weapon, a real item with no lines. It cannot be
    // salvaged, tempered or taken off (taking another weapon off puts it back); disable those buttons when this is true.
    public bool starter;
}

/// (Core, additive 2026-11-20, round 19) one item in the ledger: 40 items x 4 rarities.
[Serializable]
public class LedgerView
{
    public string id = "", name = "", source = "";   // source: plain words, e.g. "Falls from a Bone lord, the first time on each tier"
    public string weaponType = "";                   // (round 20) the type word for weapons ("Axe"), "" for other slots
    public Sprite icon; public string iconPath = "";
    public GearSlot slot; public Domain domain; public bool noDomain, relic;
    public bool[] owned = new bool[4];                         // which rarities were ever owned
}

[Serializable]
public class SkillView
{
    public string id, name, key;          // key = input label, e.g. "LMB", "Q"
    public Sprite icon;
    public Domain domain; public Form form;
    public int level;                     // 1..5
    public float cooldown01;              // 0 = ready, 1 = just used
    public List<string> runes = new();    // rune names socketed (max 3)
    public bool evolved;
    public string effect = "";            // (Core, additive 2026-11-19) one plain sentence: what the ability does
    public List<StatRow> stats = new();   // (Core, additive 2026-11-19, round 17) what it does now, ready-made text with units
    public bool mastery;                  // (Core, additive 2026-11-19, round 17) its Mastery is taken
    public string masteryEffect = "";     // (Core, additive 2026-11-19, round 17) the Mastery's plain sentence ("" when not taken)
    public string masteryName = "";       // (Core, additive 2026-11-19, round 17c) e.g. "Grave Pulse" ("" when not taken)
    public int maxLevel = 5;              // (Core, additive 2026-11-19) the level cap (pips)
}

[Serializable]
public class CardView
{
    public CardKind kind;
    public string skillId;                // The skill awarded or changed by this offer, if any.
    public string title;                  // e.g. "Riving Arc", "Echo"
    public string subtitle;               // e.g. "Level 2 of 5", "Rune for Riving Arc"
    public string effect;                 // one plain line, <= 110 chars
    public Sprite icon;
    public Domain domain; public Form form;
    public string footer;                 // e.g. "Blood rank 2 -> 3. Unlocks Open Veins."
    public List<StatRow> stats = new();   // (Core, additive 2026-11-19, round 17) up to 3 rows; upgrades show only what changes (now -> next)
    public bool noDomain;                 // (Core, additive 2026-11-19, round 17) a passive that belongs to no Domain
    public int rarity;                    // (Core, additive 2026-11-19, round 17) 0 Common, 1 Rare, 2 Legendary
}

/// (Core, additive 2026-11-19, round 17) one number row on a card or in the skill list: label, the value now, and the value
/// after the choice ("" = no change). Text is ready-made with units ("Damage", "52", "65"; "How often", "Every 2.5 s", "").
[Serializable]
public class StatRow
{
    public string label = "", now = "", next = "";
    // (Core, additive 2026-11-19, round 17c, build sheet layout B) optional: hover text (where the value comes from), the
    // Domain it belongs to by name ("Iron" ... or "" for none), green when it differs from base, dimmed at base
    public string source = "", domain = "";
    public bool changed, atBase;
}

/// (Core, additive 2026-11-19, round 17) a passive or keystone the hero holds: name, its plain line, its Domain (or none), an icon key.
[Serializable]
public class PassiveView { public string id = "", name = "", line = ""; public Domain domain; public bool noDomain; public string icon = ""; public int count; }

[Serializable]
public class ProvinceView
{
    public string id, name;
    public Domain domain;                 // the Domain this province grants a rank in while held
    public string faction;                // "Pale Court" / "Cinder Host"
    public string site;                   // Forge, Crypt, Shrine, Armoury, Muster, Keep
    public bool held, attackable, isStronghold;
    public string battle = "Hold";        // (lead, additive 2026-11-17) "March" (fight along a road to the site) or "Hold" (hold the arena)
    public Vector3 mapPosition;           // world position of the province's banner on the conquest-map diorama
    // (lead, additive 2026-11-18, step 3) province type and its Domain-point reward, shown on the map before you attack
    public string kind = "Treasure";      // "Home", "Lord", "Treasure", "Elite", "Boss"
    public Domain pointsA, pointsB;       // the two Domains this province pays out in
    public int amountA, amountB;          // e.g. 2 and 1, or 2 and 0 (rolled per map, shown before attacking)
    public string lordName = "";          // for kind Lord / Boss
    public int depth;                     // (lead, additive 2026-11-18, round 13) steps from Home; sets enemy strength (UI shows Danger)
    public int danger;                    // (Core, additive 2026-11-19, round 17) what sets enemy strength: 1 + max(depth - 1, 0.75 x provinces taken)
    // (Core, additive 2026-11-20, round 19) the province's loot, shown on the map panel next to its Domain points:
    // lines such as "Warden's chest: Helm", "Vault: choose 1 of 3", "Lord: Crown of the Pale Warden"; claimed ones are left out
    public List<string> loot = new();
    public bool lootChest;                // a Warden's chest is waiting (the map's chest mark)
    public string lootEnd = "";           // "vault", "champion", "lord", "boss" or "" (the ending's reward mark)
    // (Core A, additive 2026-11-27, round 39, step 7) written by the Plan lane, shown by the Map lane. army: "The Muster",
    // "The Flood", "The Rangers", "The Guard" ("" in battles 1-2); armyLine its map line; eventName / eventLine the battle's
    // event ("" for none); risks: the opt-in risks this province offers ("No Shrine", "Two Captains"; empty when none),
    // riskLines: the same order, the rule and what it pays in plain words; risksTaken: the ones chosen (kept in the save)
    public string army = "", armyLine = "", eventName = "", eventLine = "";
    public List<string> risks = new(), riskLines = new(), risksTaken = new();
}

/// (Core A, additive 2026-11-24, round 31, The Rounds, as agreed with UI through the lead) one ground of a Hold: kind
/// (shrine1, captain, reliquary, warden, altar, shrine2, shrine_extra, gate), where, metres from the hero, the main
/// (oldest unfinished) one, and its state ("lit", "done", "dark").
[Serializable]
public class GroundView
{
    public string kind = "", state = "";
    public Vector3 pos;
    public float metres;
    public bool main;
}

/// (lead, additive 2026-11-18, step 3) one collected Lord's Sigil
[Serializable]
public class SigilView
{
    public string id, name, lordName;
    public Domain domain;
    public string effect;                 // one plain line
    public Sprite icon;
}

[Serializable]
public class RunResult
{
    public bool won;
    public string provinceName;
    public Domain domain;                 // (lead-approved, additive 2026-11-17) the attacked province's Domain
    public string battle = "Hold";        // (lead, additive 2026-11-17 r4) "March" or "Hold"
    public string siteName = "";          // (lead, additive 2026-11-17 r4) e.g. "the Hex Shrine"; empty when unknown
    public float time; public int level, kills, elitesSlain, damageTaken, flasksUsed;
    public Dictionary<Domain, int> ranks = new();
    public List<(string skill, float share)> damageShare = new();
    public List<GearView> gearFound = new();   // (Core, additive 2026-11-20, round 19) pieces taken this battle (mid-battle and at the end)
    // (Core C, additive 2026-11-21, round 21: places on the field and the last minute) for the end screen, e.g. "Urns 7 / 12"
    public int urnsBroken, urnsTotal;
    public int reapKills, reapIron;          // the Reaping: kills from 5:00 to 6:00 and the Grave-iron they paid
    public int xpFromPlaces;                 // XP from urns, the Reliquary and pacts (levels from a pact count as their XP)
    public List<string> fieldLines = new();  // plain lines, e.g. "Urns 7 / 12", "Reliquary opened", "Pact: Lose 30% of your health now. Gain 2 levels."
}

/// (Core C, additive 2026-11-21, round 21) one place on the field (brief r21_explore_and_levels, option A).
/// Round 22 (owner): no urns any more (kind "urn" never appears; UrnsBroken / UrnsTotal stay 0); a shrine is in
/// GameState.Places ONLY while it is open (state "open"): nothing about a shrine shows before it wakes or after it ends.
/// kind: "urn", "shrine", "reliquary", "altar". state:
///   urn "intact" | "broken"; shrine "dark" (waits for its time) | "open" (active: the kill circle) | "taken" | "faded";
///   reliquary "guarded" (its camp stands still) | "fighting" (the camp is awake) | "open" (the piece lies on the ground) | "taken" | "lost";
///   altar "dormant" (until the Warden falls) | "awake" | "used".
/// edge: Core's rule for the edge-of-screen arrow (owner 2026-11-21: the Reliquary and the altar while they matter, the
/// shrines while dark or open, urns only within 20 m). metres: flat distance from the hero. label: a short name for the arrow.
[Serializable]
public class PlaceView
{
    public int id; public string kind = "", state = "", label = "";
    public Vector3 pos; public bool edge; public float metres;
}

/// One hero and the conquest available from their selection panel.
[Serializable]
public class HeroSlotView
{
    public string id, name, line, attackName, tierName;
    public bool hasConquest;
    public int provincesHeld, provincesTotal, level;
}

/// Live game state for the UI. Core sets the fields every frame or on change.
public static class GameState
{
    public static string HeroId = "knight";
    public static List<HeroSlotView> Heroes = new();
    public static RenderTexture HeroPreviewRT2;
    public static FlowState Flow = FlowState.Title;
    // hero
    public static float Hp, HpMax, Resource01, Ultimate01;
    public static int Level = 1; public static float Xp01;
    public static int Flasks, FlasksMax, DodgeCharges, DodgeChargesMax;
    public static List<SkillView> Skills = new();           // up to 6, in slot order
    public static SkillView Ultimate;
    public static Dictionary<Domain, int> Ranks = new();     // Domain rank (skills + held provinces)
    // battle
    public static string ProvinceName = "";
    public static string BattleKind = "Hold";               // (lead, additive 2026-11-17 r4) the current battle's format: "March" or "Hold"
    // (Core A, additive 2026-11-23, round 26) the Arena ("The Gauntlet"): BattleKind = "Arena"
    public static int ArenaWave;                            // the wave fighting now or just cleared (1..20; 0 before wave 1)
    public static int ArenaWaves = 20;                      // waves in the Arena
    public static bool ArenaBreak;                          // between waves, including while the Wager or card pickers are open
    public static float ArenaBreakLeft;                     // seconds to the next wave (counts only once the last pick is made)
    public static int ArenaQueuedPicks;                     // banked card pickers still to come after the one on screen
    public static System.Collections.Generic.List<string> ArenaWagers = new();   // the curse texts taken, in order
    // (Core A, additive 2026-11-23, round 27) the Pale Regent: 3 in his battle (0 elsewhere), and how many have fallen
    public static int RegentBanners, RegentBannersBroken;
    // (Core A, additive 2026-11-24, round 30, agreed with UI through the lead) the Pale Keep's banner-bearers, one at a time:
    // BearerAlive while one is on the field (his bar is BossName "Banner-bearer" / Boss01), BearerPos his feet every frame,
    // NextBearerIn > 0 only while the next one is on his way (seconds). Hexed: the Regent's Witchmark (the hero takes 20% more
    // damage) for HexedLeft more seconds.
    public static bool BearerAlive; public static Vector3 BearerPos; public static float NextBearerIn;
    public static bool Hexed; public static float HexedLeft;
    // (Core A, additive 2026-11-24, round 31, names as UI's GMSigilChoice reads them; through the lead) "Choose your Sigil":
    // killing a Lord whose Sigil differs from the one carried opens the choice; the battle is paused (timeScale 0, input
    // locked) until GameRequests.ResolveSigilChoice(true = take the new one, false = keep yours). Ids are Battle.SigilId's
    // (bone, frost, hex, blood, iron); names and lines are the plain player text of each Sigil.
    public static bool SigilChoiceOpen;
    public static string SigilOfferId = "", SigilCurrentId = "", SigilOfferName = "", SigilCurrentName = "", SigilOfferLine = "", SigilCurrentLine = "";
    // (Core A, additive 2026-11-24, round 31, note 7) the Sigil key: SigilCooldownLeft in seconds (0 = ready), and
    // SigilDeniedAt = Time.time of the last press made while it was not ready (UI flashes the cooldown ring), -1 = none.
    public static float SigilCooldownLeft, SigilDeniedAt = -1f;
    // (Core A, additive 2026-11-24, round 31, The Rounds) the Hold's lit grounds (lit ones only; empty outside The Rounds),
    // how many are done of the total ("Grounds 6 / 7"), and whether the hero is within 12 m of the main one (+25% XP).
    public static List<GroundView> Grounds = new();
    public static int GroundsDone, GroundsTotal;
    public static bool NearLitGround;
    public static float RunTime, ObjectiveTimeLeft;
    public static string ObjectiveText = "";                 // e.g. "HOLD THE FIELD"
    public static float Objective01;
    // (Core A, additive 2026-11-22, round 23: March) the road bar. Objective01 = how far up the road (0 start, 1 the site).
    public static float[] MarchWalls01 = new float[0];       // the three rune walls' places on the road, 0-1
    public static bool[] MarchWallsOpen = new bool[0];       // which walls are open
    public static bool PursuitEnraged;                       // the Pursuit is enraged (from 6:00)
    // (lead, additive 2026-11-17) where the HUD's objective arrow points (the march's next waypoint / the site); false hides it
    public static bool HasObjectivePoint; public static Vector3 ObjectivePoint;
    public static int Kills;
    public static string BossName; public static float Boss01 = -1;   // < 0 hides the bar
    // (Core A, additive 2026-11-28, round 40) the one living captain / warden / lord / regent the top HUD's boss bar shows:
    // role is "captain", "warden", "lord" or "regent", name its display name, hp01 its health fraction; role null = none.
    // Published by HudBossFeed every frame; stable while that enemy lives. Champions and Banner-bearers are not included.
    public static (string role, string name, float hp01) HudBoss = (null, null, -1f);
    // (Core A, additive 2026-11-28, round 40 Purge seam; docs/briefs/r40_purge_build.md section 5) a Purge battle:
    // FieldLeft = alive plus the second line not yet placed (Core writes, HUD reads); FieldRoll = the battle's roll;
    // CaptainCame = the captain has arrived (Core writes; Plan's Reaping and the HUD read); LastPacks = where the last packs
    // stand after the captain dies (Core writes, Signals' edge markers read); KindWord = the shown word for the Hold kind
    // (Plan writes "Purge"; HUD and Map read; code and saves keep "Hold").
    public static int FieldLeft = -1, FieldRoll;
    public static bool CaptainCame;
    public static List<Vector3> LastPacks = new();
    public static string KindWord = "Purge";
    public static bool HasLordSigil; public static float LordSigil01;
    public static bool AutoAim;
    public static float FlaskFill01;
    // (lead, additive 2026-11-18, step 3) Domain points earned on this map (your stats), Sigils collected, and the one carried
    public static Dictionary<Domain, int> DomainPoints = new();
    public static List<SigilView> Sigils = new();
    public static string CarriedSigilId = "";
    public static int MapProvincesHeld, MapProvincesTotal;
    // (lead, additive 2026-11-18, round 13) opening hand: abilities you may start the next battle with, how many you may pick, and the picks
    public static List<SkillView> HandOptions = new();
    // (Core A, additive 2026-11-23, round 27) "Domains for this battle" (spec r23 section 8): for the selected province, the
    // battle's pool (your Domains with points, Iron, the province's) and the three chosen. Both empty when the pool has fewer
    // than four (no row; today's rule). Answer with GameRequests.ChooseBattleDomains: 0 to 3 from the pool (round 31, UI's
    // toggle; once the player has used it the choice is kept as made, with no filling; none on falls back to the filled three).
    public static List<Domain> BattleDomainPool = new();
    public static List<Domain> BattleDomains = new();
    public static int HandSize = 1;
    public static List<string> HandPicks = new();
    // (Core, additive 2026-11-19, round 17: option A, 6-minute battles in three acts) the act (1-3), the coming events for
    // the timer bar (seconds from the start and a short name, same order), and the shrine objective
    public static int ActIndex;
    public static List<float> EventTimes = new(); public static List<string> EventNames = new();
    public static bool ShrineActive; public static int ShrineKills, ShrineNeed; public static float ShrineTimeLeft;
    // (Core, additive 2026-11-20, round 18) the surge comes from one edge: where from (world point 24 m out), while it lasts
    public static bool SurgeActive; public static Vector3 SurgeFrom;
    // (Core, additive 2026-11-20, round 18, brief C) the special enemies the UI marks: id (stable while alive), rank
    // (1 captain, 2 elite, 3 the Warden, 4 champion / lord / boss), the world point over the head (head bone + 0.35 m x scale).
    // Filled every frame in battle; bodies still in their spawn tell are left out.
    public struct RankMarker { public int id, rank; public Vector3 head; }
    public static List<RankMarker> RankMarkers = new();
    // (Core C, additive 2026-11-21, round 21: places on the field, the Reaping, the lord's guard; docs/core_c_state_r21.md)
    public static List<PlaceView> Places = new();         // every place on this field, filled every frame in battle (same objects, same order)
    public static int UrnsBroken, UrnsTotal;
    public static bool AltarStanding; public static float Altar01;   // the hero stands on the awake altar: 0..1 of the 2 s
    public static bool ReapingActive; public static int ReapingKills, ReapingIron; public static float ReapingTimeLeft;   // 5:00 to 6:00
    public static string ChoiceKind = "";                 // "altar" or "guard" while those cards show on the card screen; "" for a level-up
    public static int EndRarityStep;                      // rarity steps the ending's reward gets this battle (the guard call, a pact)
    public static int ProvinceDanger;                     // (Core, additive 2026-11-19, round 17) the attacked province's danger (see ProvinceView.danger)
    public static int ProvinceDepth;                      // how deep the attacked province is (sets enemy strength)                                    // round 11 (Core): progress to the next flask charge from kills                                         // round 10 (Core): auto-aim on (F toggles, saved)   // round 9 (Core): the Lord's Sigil key (R / right mouse) and its cooldown, 1 = ready
    // (Core, additive 2026-11-19, round 15) what Domain points give, in plain words: now (for your points) and per point
    public static Dictionary<Domain, string> DomainStats = new(), DomainStatEach = new();
    public static List<string> Passives = new();          // (Core, additive 2026-11-19, round 17) plain lines, e.g. "All damage +20%"
    public static List<PassiveView> PassiveViews = new(); // (Core, additive 2026-11-19, round 17) the same as views
    public static List<PassiveView> Keystones = new();    // (Core, additive 2026-11-19, round 17) keystones held, with their sentence
    public static List<StatRow> HeroStats = new();        // (Core, additive 2026-11-19, round 17) ready-made rows from Stats (label, now)
    public static List<string> Loot = new();              // (Core, additive 2026-11-18, round 13) loot kept between battles and maps (names; placeholders until step 4 gear)
    // conquest map
    public static List<ProvinceView> Provinces = new();
    // (Core, additive 2026-11-20, round 19: gear) six worn slots in GearSlot order (empty = uid ""), the stash (at most StashMax),
    // pieces waiting because the stash was full (salvage or equip one to make room), Grave-iron, the ledger, the drop odds
    // ("Worn", "75%"...), and the gear's Domain points (also counted in DomainPoints)
    public static List<GearView> GearWorn = new(), GearStash = new(), GearWaiting = new();
    public static int StashMax = 12, GraveIron;
    public static List<LedgerView> Ledger = new();
    public static List<StatRow> DropOdds = new();
    public static Dictionary<Domain, int> GearDomainPoints = new();
    public static bool GearLocked;                         // true in battle: gear changes only between battles
    public static Func<string, List<StatRow>> GearCompare; // (uid) -> rows "Damage", now = worn piece's value, next = this piece's ("" = none)
    public static List<GearView> SpoilsChoice = new();     // a vault / boss offer still open (choose one); empty when none
    public static bool ArmouryOpen;                        // (UI writes) the Armoury is showing: Core renders the dressed hero into HeroPreviewRT
    public static string GearHover = "";                   // (UI writes) the uid of the hovered / selected piece ("" = none)
    public static List<StatRow> HeroStatsIf = new();       // the hero's rows as if GearHover were worn: now = today, next = with it ("" = no change); empty = no preview
    public static string SelectedProvinceId;
    // hero creation: Core renders the hero preview into this texture; UI shows it and edits HeroDraft
    public static RenderTexture HeroPreviewRT;
    public static HeroLook HeroDraft = new();
    public static Action HeroDraftChanged;                // UI calls after editing HeroDraft; Core rebuilds the preview
    // (UI, additive) how many options each HeroLook picker has, and optional swatch colours for the two colour pickers
    public static HeroLookLimits HeroLimits = new();
    // (Core, additive 2026-11-17) true when a saved march exists (JSON in Application.persistentDataPath)
    public static bool HasSave;
    // (Core A, additive 2026-11-27, round 39, step 7) the battle has woken (first startle or 0:30); written by the Opening lane
    public static bool BattleWoke;
}

/// Events Core raises for the UI.
public static class GameEvents
{
    public static Action<List<CardView>> LevelUpOffered;   // UI shows the cards, answers with GameRequests.ChooseCard
    public static Action<RunResult> RunEnded;
    public static Action<string, string> Banner;           // title, subtitle (e.g. "AN ELITE RISES", name)
    public static Action<Vector3, float, bool> DamageNumber; // world pos, amount, crit
    public static Action<FlowState> FlowChanged;
    public static Action<string> SkillFired;
    public static Action<GearView, bool> GearFound;           // (Core, additive 2026-11-20, round 19) a piece was taken (true = mid-battle pickup)
    public static Action<List<GearView>, bool> SpoilsOffered; // (Core, additive 2026-11-20, round 19) after a battle: the pieces found; true = choose one (vault, boss)
    public static Action GearChanged;                         // (Core, additive 2026-11-20, round 19) worn / stash / Grave-iron changed
    // (Core A, additive 2026-11-24, round 31, The Rounds) a ground lit or a Rounds line: kind (shrine1, captain, reliquary,
    // warden, altar, shrine2, shrine_extra, gate, gate_open, captain_ignored, warden_ignored, elites_ignored, shrine_failed,
    // opening), text (empty = UI uses the spec's line)
    public static Action<string, string> GroundLit;
    // (Core A, additive 2026-11-27, round 39, step 7) Startled: a wanderer saw the hero (where), raised by the Opening lane.
    // Herald: kind ("captain", "shrine", "warden", "surge", "elites", "lord") and where, raised by the Plan lane 4 s before it.
    public static Action<Vector3> Startled;
    public static Action<string, Vector3> Herald;
    // (Core A, round 40 Purge seam) the captain's call: where and how many he summons (Core raises; Signals plays sound and flash).
    public static Action<Vector3, int> CaptainCall;
    public static Action<string, Vector3, string> PlaceEvent; // (Core C, additive 2026-11-21, round 21) kind ("urn", "shrine", "reliquary", "altar", "reaping", "guard"), where, short text ("+40 XP", "+1 flask", "+2 Grave-iron")               // (Core, additive 2026-11-19) an always-on ability fired (its id), for the socket flash
}

/// Requests the UI makes; Core implements them by assigning the delegates.
public static class GameRequests
{
    public static Action<string> ChooseSigil;
    public static Action<bool> ResolveSigilChoice;            // (Core A, additive 2026-11-24, round 31) the "Choose your Sigil" panel: true = Take the Lord's, false = Keep yours
    public static Action<List<Domain>> ChooseBattleDomains;   // (Core A, additive 2026-11-23, round 27) up to three Domains from BattleDomainPool (0 to 3 since round 31)
    public static Action<List<string>> ChooseHand;          // (lead, additive 2026-11-18, round 13) the abilities to start the next battle with (ids)              // (lead, additive 2026-11-18, step 3) pick the Sigil to carry into the next battle
    public static Action<int> ChooseCard;
    public static Action OpenHeroes;
    public static Action<string> ContinueHero, NewConquest;
    public static Action StartNewGame;                      // Title -> CreateHero
    public static Action<HeroLook> ConfirmHero;            // CreateHero -> ConquestMap
    public static Action<string> AttackProvince;           // ConquestMap -> Battle
    public static Action Pause, Resume, QuitToTitle, ReturnToMap;
    public static Action ContinueGame;                     // (Core, additive) Title -> ConquestMap with the saved march; only when GameState.HasSave
    public static Action<string> SelectProvince;           // (UI, additive) the player clicked a province tag; Core sets GameState.SelectedProvinceId
    // (Core, additive 2026-11-20, round 19: gear; ignored in battle) by GearView.uid
    public static Action<string> Equip, Salvage, Temper;   // Equip moves the worn piece of that slot to the stash (or the waiting list)
    public static Action<GearSlot> TakeOff;                // to the stash (refused when it is full)
    public static Action<string> ToStash;                  // the Spoils "To the stash" button: takes a just-worn piece off; a stash piece stays
    public static Action<int> ChooseSpoil;
    public static Action<List<string>> ChooseRisks;        // (Core A, additive 2026-11-27, round 39, step 7) the risks taken for the selected province (Map -> Plan)                 // the vault / boss offer: keep GameState.SpoilsChoice[i]
}

/// The player's chosen look at hero creation (Sidekick base body, no gear).
[Serializable]
public class HeroLook
{
    public float masculine01 = 1f, heavy01 = 0.4f, muscular01 = 0.6f;
    public int head, hair, beard, skinTone, hairColour;
    public string name = "Marshal";
}

/// (UI, additive) Option counts for the hero-creation pickers. Core fills this from the Sidekick parts it has.
[Serializable]
public class HeroLookLimits
{
    public int heads = 6, hairs = 8, beards = 6, skinTones = 6, hairColours = 8;
    public Color[] skinToneSwatches, hairColourSwatches;   // optional; when set, the UI shows the colour beside the number
}
