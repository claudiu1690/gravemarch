#if GM_SANDBOX
using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        SorcererHeroPicker picker;
        float pickerTime;
        int sorcLook;
        internal bool PickingHero => picker;
        internal bool ShowCursor => picker || overlayShown;
        internal bool PointerOverControls
        {
            get
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (!overlayShown || mouse == null) return false;
                Vector2 pos = mouse.position.ReadValue();
                return new Rect(Screen.width - 252, 8, 244, 190).Contains(new Vector2(pos.x, Screen.height - pos.y));
            }
        }
        bool previousAbilities, ownsAbilityTick;
        void Start()
        {
            if (!IsSorcerer || MarchRun.Active) return;
            previousAbilities=Abilities.On;
            // This field owns all thirteen auditions, including the shared frost
            // and bone skills. Suppress the legacy automatic copies while here.
            ownsAbilityTick=true;
            Abilities.On=false;
            if (!sorcTest && Array.IndexOf(Environment.GetCommandLineArgs(),"-sandboxpick")>=0)
                OpenHeroPicker();
        }
        void OnDisable()
        {
            if (ownsAbilityTick) Abilities.On=previousAbilities;
            ownsAbilityTick=false;
        }
        internal void DriveSorcerer()
        {
            if (!ownsAbilityTick || !IsSorcerer || sorcTest || picker || !Caster || Caster.Dead ||
                GameInput.Locked || GameState.Flow!=FlowState.Battle) return;
            if (!Auto && !PointerOverControls && GameInput.Held(Act.Attack) && Battle.Build.attack.cd<=0)
                CastSpell(Battle.Build.attack);
            else if (Auto) TickSpells(Time.deltaTime);
        }

        void DrawModeControls()
        {
            float x = Screen.width - 252;
            if (GUI.Button(new Rect(x, 8, 244, 30), "Choose hero  [P]")) OpenHeroPicker();
            if (GUI.Button(new Rect(x, 40, 244, 30), "K   Change look   " + Caster.body.StaffName)) ShowSorcLook((sorcLook + 1) % 4);
            if (GUI.Button(new Rect(x, 72, 244, 30), "N   Head socket   " + (RuneBook.Socketed(0)?.Name ?? "Empty"))) CycleSocket(0);
            if (GUI.Button(new Rect(x, 104, 244, 30), "M   Shaft socket   " + (RuneBook.Socketed(1)?.Name ?? "Empty"))) CycleSocket(1);
            if (GUI.Button(new Rect(x, 136, 244, 30), "T   Auto-cast all spells   " + (Auto ? "On" : "Off")))
            { Auto = !Auto; if (!Auto) stonesActive = false; }
            if (GUI.Button(new Rect(x,168,244,30), "B   Switch glyph   " + (hangingTree ? "Hanging Tree" : "Witherbriar"))) hangingTree = !hangingTree;
        }

        internal void ShowSorcLook(int index)
        {
            sorcLook = Mathf.Clamp(index, 0, 3);
            Caster.body.DressSorcerer(sorcLook, RuneBook.Socketed(0), RuneBook.Socketed(1));
            GM.I.SandboxLook("sorcerer", sorcLook);
        }
        void OnApplicationQuit() => GM.I?.SaveSorcererSlot();
        void RefreshStaff()
        {
            if (IsSorcerer && Caster) Caster.body.SetStaffRunes(RuneBook.Socketed(0), RuneBook.Socketed(1));
        }
        void SetSocket(int index, DomainRune rune, bool refresh = true)
        {
            var pouch = GM.I.campaign.Runes;
            pouch.Unsocket(index);
            if (rune != null)
            {
                if (pouch.Available(rune) == 0) pouch.Grant(rune);
                pouch.Socket(rune, index);
            }
            if (refresh) { GM.I.RefreshRunes(); RefreshStaff(); }
        }
        void CycleSocket(int index)
        {
            var current = RuneBook.Socketed(index);
            int next = 0;
            while (next < RuneBook.Catalog.Count && RuneBook.Catalog[next] != current) next++;
            next = (next + 1) % (RuneBook.Catalog.Count + 1);
            SetSocket(index, next == RuneBook.Catalog.Count ? null : RuneBook.Catalog[next]);
        }

        internal void OpenHeroPicker()
        {
            if (picker) return;
            pickerTime = Time.timeScale; Time.timeScale = 0;
            picker = new GameObject("Choose your hero", typeof(RectTransform)).AddComponent<SorcererHeroPicker>();
            picker.Show(CloseHeroPicker, (id, fresh) =>
            {
                CloseHeroPicker();
                GM.I.LoadSorcererSlot(id, fresh);
            }, GM.I.SandboxLook("knight"), GM.I.SandboxLook("sorcerer"), GM.I.SorcererSlot("knight"), GM.I.SorcererSlot("sorcerer"), training: true);
        }
        void CloseHeroPicker()
        {
            if (!picker) return;
            picker.gameObject.SetActive(false); Destroy(picker.gameObject); picker = null;
            Time.timeScale = pickerTime;
        }
    }

    public partial class Campaign
    {
        partial class SaveData { public int sandboxPreviewLook; }
        static string ArenaPath(string id) => System.IO.Path.Combine(SandboxArena.SaveFolder, "arena_" + id + ".json");
        internal void WriteArenaSlot(string id, int look)
        {
            try
            {
                var data = ReadCheckpoint(ToJson());
                data.carry = Carry.Capture(build);
                data.sandboxPreviewLook = look;
                WriteCheckpoint(ArenaPath(id), JsonUtility.ToJson(data));
            }
            catch (Exception e) { Debug.LogError("[Sandbox] Could not write " + id + " slot: " + e.Message); }
        }
        internal static Campaign ReadArenaSlot(string id, out int look)
        {
            look = 0;
            var path = ArenaPath(id);
            if (!System.IO.File.Exists(path)) return null;
            string json = System.IO.File.ReadAllText(path);
            var slot = FromJson(json);
            if (slot != null)
            {
                var data = ReadCheckpoint(json);
                look = Mathf.Clamp(data.sandboxPreviewLook, 0, 3);
                // Arena auditions own every row, including those beyond a campaign belt's slot limit.
                foreach (var ability in data.carry.skills ?? Array.Empty<Carry.Ability>())
                {
                    var def = BuildData.Skill(ability?.id);
                    if (HeroKit.CanDeal(def) && slot.build.Owned(def.id) == null) slot.build.skills.Add(ability.Restore(def));
                }
            }
            return slot;
        }
    }

    public partial class GM
    {
        // The common training loader constructs a Knight campaign before loading
        // Cold Harrow. Select and restore the Sorcerer slot before StartBattle consumes it.
        internal void EnterSorcererTraining(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene.name!="Battle_ColdHarrow" || MarchRun.Active || !Battle.Quiet ||
                !Hero.ClipInvulnerable || campaign==null || campaign==SorcererSlot("sorcerer")) return;
            var args=Environment.GetCommandLineArgs();
            if (!Array.Exists(args, a => a.StartsWith("-sandboxsorc", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("-sandboxpick", StringComparison.OrdinalIgnoreCase))) return;
            auditionTest=Array.Exists(args,a=>a.Equals("-sandboxsorctest",StringComparison.OrdinalIgnoreCase) ||
                a.Equals("-sandboxsorclooktest",StringComparison.OrdinalIgnoreCase));
            PrepareSorcererField(false, Array.Exists(args,a=>a.Equals("-sandboxpick",StringComparison.OrdinalIgnoreCase)));
        }

        readonly System.Collections.Generic.Dictionary<string,Campaign> sandboxHeroes = new();
        bool readSlots, auditionTest, previewOnly;
        internal void SaveSorcererSlot()
        {
            string id=HeroKit.Current.id;
            if(previewOnly || auditionTest || campaign==null || SorcererSlot(id)!=campaign) return;
            campaign.WriteArenaSlot(id,SandboxLook(id));
        }
        void ReadSorcererSlots()
        {
            if(readSlots || auditionTest) return;
            readSlots=true;
            var previous=HeroKit.Current.id;
            try
            {
                foreach(string id in new[]{"knight","sorcerer"})
                {
                    HeroKit.Set(id);
                    var saved=Campaign.ReadArenaSlot(id,out int look);
                    if(saved==null) continue;
                    sandboxHeroes[id]=saved;
                    SandboxLook(id,look);
                }
            }
            finally { HeroKit.Set(previous); }
        }
        internal Campaign SorcererSlot(string id) => sandboxHeroes.TryGetValue(id,out var slot) ? slot : null;
        internal void PrepareSorcererField(bool fresh, bool preview=false)
        {
            const string id="sorcerer";
            SaveSorcererSlot();
            previewOnly=preview;
            ReadSorcererSlots();
            if (GMUIRoot.Instance) GMUIRoot.Instance.gameObject.SetActive(false);
            HeroKit.Set(id);
            Hero.LegacyAnim = false;
            Hero.RunVariant = "c";
            var previous = SorcererSlot(id);
            campaign = fresh || previous == null ? new Campaign() : previous;
            if (campaign != previous)
            {
                campaign.InheritLooks(previous);
                if (previous != null) campaign.Runes.Restore(previous.Runes.SavePouch(),previous.Runes.SaveSockets(),previous.Runes.SaveLordClaims(),previous.Runes.SaveUnseen());
                campaign.build.level = 15;
                campaign.build.attack.mastery = true;
                campaign.build.attack.Relevel();
            }
            foreach (var skill in SandboxArena.SpellIds)
                if (skill != campaign.build.attack.def.id) AutoPilotStep8Knight.HoldForTest(campaign.build, skill);
            if (!preview || previous!=null) sandboxHeroes[id] = campaign;
            SaveSorcererSlot();
            Battle.Quiet = true;
            Hero.ClipInvulnerable = true;
        }

        internal void LoadSorcererSlot(string id, bool fresh)
        {
            if (loading || id!="sorcerer") return;
            PrepareSorcererField(fresh);
            StartCoroutine(Load("Battle_ColdHarrow", () =>
            {
                StartBattle();
                var arena = battle.gameObject.AddComponent<SandboxArena>();
                arena.Begin(battle);
            }));
        }

        readonly int[] sandboxLooks = new int[2];
        internal int SandboxLook(string id) => sandboxLooks[id == "knight" ? 0 : 1];
        internal void SandboxLook(string id, int value) => sandboxLooks[id == "knight" ? 0 : 1] = value;
    }
}
#endif
