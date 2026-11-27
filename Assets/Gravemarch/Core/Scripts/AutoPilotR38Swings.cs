#if GM_DEBUG
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        sealed class SwingFrames
        {
            public readonly string move;
            public string clip;
            public int attempt, startFrame, hitFrame, foes;
            public float startTime, hitTime, groundTime;
            public bool active, complete, cleave, drewSwing, overlappedCleave;
            public SwingFrames(string move) { this.move = move; }
        }

        SwingFrames[] swingsToCapture;
        MaterialPropertyBlock rendererBlock, slotBlock;

        internal void ObserveSwingStart(string move, string clip)
        {
            if (swingsToCapture == null) return;
            var s = Array.Find(swingsToCapture, item => item.move == move);
            if (s == null || s.complete || s.active) return;
            s.active = true; s.attempt++; s.startFrame = Time.frameCount; s.startTime = Time.time;
            s.hitFrame = -1; s.groundTime = -1f; s.foes = 0; s.overlappedCleave = s.cleave = s.drewSwing = false; s.clip = clip;
        }

        internal void ObserveSwingHit(SwingCall call, bool drewSwing, bool cleave)
        {
            if (swingsToCapture == null) return;
            var s = Array.Find(swingsToCapture, item => item.move == call.move);
            if (s == null || !s.active || s.hitFrame >= 0) return;
            s.hitFrame = Time.frameCount; s.hitTime = Time.time;
            s.foes = call.hits; s.cleave = cleave; s.drewSwing = drewSwing;
        }

        static Canvas[] HideBattleCanvases()
        {
            var enabled = FindObjectsByType<Canvas>(FindObjectsInactive.Include)
                .Where(canvas => canvas.enabled).ToArray();
            foreach (var canvas in enabled) canvas.enabled = false;
            return enabled;
        }

        IEnumerator CaptureSwings()
        {
            var hero = Hero.I;
            var rig = CameraRig.I;
            var worn = Gear.Worn(GearSlot.Weapon);
            if (!Hero.UseTypes || Weapons.Current != WeaponType.Mace || worn?.id != "ossuary_mace" ||
                !hero.body || !hero.body.Held || hero.body.WeaponOf != "mace_B")
            { RejectProof("Expected the worn Ossuary Mace, its mace_B hand model and typed moves."); yield break; }
            Note($"R38 swinging {worn.id}, look {hero.body.WeaponOf}, rarity {Weapons.Rarity}, scene {SceneManager.GetActiveScene().name}");
            var hud = HideBattleCanvases();
            rendererBlock = new MaterialPropertyBlock();
            slotBlock = new MaterialPropertyBlock();
            var endFrame = new WaitForEndOfFrame();
            int oldRate = Time.captureFramerate;
            Time.captureFramerate = swingFps;
            swingsToCapture = new[] { new SwingFrames("light1"), new SwingFrames("finisher") };
            void GroundContact(Vector3 point, float radius)
            {
                var finisher = swingsToCapture[1];
                if (finisher.active) finisher.groundTime = Time.time;
            }
            Gravemarch.FX.GMFxBlade.MaceImpact += GroundContact;
            var camera = GM.I.cam;
            float deadline = Time.time + 120f;
            try
            {
                using var ledger = new StreamWriter(Path.Combine(dir, "swing_frames.log"));
                while (Time.time < deadline && !hero.Dead && !Battle.I.over)
                {
                    if (GameState.Flow == FlowState.LevelUp)
                    {
                        // Collect a new, uninterrupted swing if a card picker interrupted this one.
                        foreach (var s in swingsToCapture) s.active = false;
                        Pick();
                    }
                    rig.SetZoom(0f, true);
                    hero.intent.Clear();
                    var foe = Horde.I.Nearest(hero.transform.position, 50f);
                    if (foe)
                    {
                        var to = foe.Pos - hero.transform.position;
                        to.y = 0f;
                        hero.intent.aim = to.normalized;
                        if (to.sqrMagnitude > 1.6f * 1.6f) hero.intent.move = to.normalized;
                    }
                    // Keep one three-quarter view for both blows. Normal camera collision, shake and FOV still run.
                    rig.yaw = 35f; rig.pitch = 14f;
                    yield return endFrame;
                    foreach (var s in swingsToCapture)
                    {
                        if (!s.active) continue;
                        string name = $"{s.move}_{s.attempt:00}_{Time.frameCount - s.startFrame:000}";
                        WriteProofFrame(name);
                        LogSwingFrame(ledger, hero, camera, s, name);
                        // The logical hit can precede the weapon head reaching the ground. A missed
                        // contact falls back to a shock at the end of the normal blade-watch window.
                        float impact = s.move == "finisher" && s.drewSwing
                            ? (s.groundTime >= 0f ? s.groundTime : s.hitTime + Gravemarch.FX.GMFxBlade.Window)
                            : s.hitTime;
                        if (s.hitFrame >= 0 && Time.time - impact >= (s.move == "finisher" ? .65f : .30f))
                        {
                            s.active = false;
                            s.complete = s.foes > 0 && (s.move != "finisher" || s.drewSwing && s.groundTime >= s.hitTime && s.overlappedCleave);
                            Note($"R38 {(s.complete ? "captured" : "missed")} {s.move} attempt={s.attempt:00} clip={s.clip} " +
                                $"start={s.startFrame} hit={s.hitFrame} end={Time.frameCount} foes={s.foes} post={Time.time - s.hitTime:F3}");
                        }
                        else if (s.hitFrame < 0 && Time.time - s.startTime > 2f) s.active = false;
                    }
                    if (swingsToCapture.All(s => s.complete)) { proofComplete = true; yield break; }
                    yield return null;
                }
                RejectProof("Battle ended or timed out before both uninterrupted mace blows hit an enemy.");
            }
            finally
            {
                Time.captureFramerate = oldRate;
                Gravemarch.FX.GMFxBlade.MaceImpact -= GroundContact;
                swingsToCapture = null;
                foreach (var canvas in hud) if (canvas) canvas.enabled = true;
            }
        }

        static string ObjectId(UnityEngine.Object value) => value ? value.name + "#" + value.GetEntityId() : "-";
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Albedo = Shader.PropertyToID("_BaseMap"),
            BaseTint = Shader.PropertyToID("_BaseColor"), EmissionMap = Shader.PropertyToID("_EmissionMap");

        static string Overrides(MaterialPropertyBlock b)
        {
            if (b.isEmpty) return "empty";
            var values = new StringBuilder("set");
            if (b.HasColor(Emission)) values.Append(" emission=").Append(b.GetColor(Emission));
            if (b.HasColor(BaseTint)) values.Append(" baseTint=").Append(b.GetColor(BaseTint));
            if (b.HasTexture(Albedo)) values.Append(" baseMap=").Append(ObjectId(b.GetTexture(Albedo)));
            return values.ToString();
        }

        void LogSwingFrame(StreamWriter ledger, Hero hero, Camera cam, SwingFrames s, string name)
        {
            var pos = hero.transform.position;
            var held = hero.body.Held;
            ledger.WriteLine($"FRAME {name}.png frame={Time.frameCount} t={Time.time:F3} move={s.move} clip={s.clip} " +
                $"sinceStart={Time.time-s.startTime:F3} hit={s.hitFrame} groundContactTime={s.groundTime:F3} foes={s.foes} weaponFx={s.drewSwing} cleave={s.cleave} " +
                $"currentClipTime={hero.body.anim.Time:F3} hero={pos:F3} damageEvents={Hero.Hits} hp={hero.Hp:F1} " +
                $"camera={cam.transform.position:F3} angles={cam.transform.eulerAngles:F2} fov={cam.fieldOfView:F2} " +
                $"handModel={ObjectId(held)} grip={held.transform.localPosition:F3} headModelRotation={held.transform.eulerAngles:F2}");
            ledger.WriteLine("  nearby FX " + string.Join(", ", FxPool.LiveFrom(0)
                .Where(fx => fx.go && (fx.go.transform.position - pos).sqrMagnitude < 36f)
                .Select(fx => $"{fx.key}@{fx.go.transform.position:F2}")));
            foreach (var fx in FxPool.LiveFrom(0).Where(fx => fx.go && (fx.key == "mace_blow" || fx.key == "mace_ring")
                && (fx.go.transform.position - pos).sqrMagnitude < 36f))
                foreach (var ps in fx.go.GetComponentsInChildren<ParticleSystem>())
                {
                    if (!ps.TryGetComponent<ParticleSystemRenderer>(out var renderer)) continue;
                    var mat = renderer.sharedMaterial;
                    if (s.move == "finisher" && s.groundTime >= 0f && fx.key == "mace_ring" && ps.name == "crater" &&
                        ps.particleCount > 0 && fx.go.transform.lossyScale.x > 1.5f &&
                        (fx.go.transform.position-pos).sqrMagnitude < 1f) s.overlappedCleave = true;
                    if (mat) ledger.WriteLine($"  impact={fx.key}/{ps.name} mat={mat.name} shader={mat.shader.name} " +
                        $"receiver={(mat.HasProperty("_ReceiverTest") ? mat.GetFloat("_ReceiverTest") : -1):F0} live={ps.particleCount} scale={fx.go.transform.lossyScale.x:F2} overlap={s.overlappedCleave}");
                }
            var rig = hero.body.animator;
            Vector3 ScreenBone(HumanBodyBones bone) => cam.WorldToScreenPoint(rig.GetBoneTransform(bone).position);
            var lights = FxPool.LiveFrom(0).Where(fx => fx.go && (fx.go.transform.position - pos).sqrMagnitude < 36f)
                .SelectMany(fx => fx.go.GetComponentsInChildren<Light>()).Where(light => light.isActiveAndEnabled);
            ledger.WriteLine($"  pose head={ScreenBone(HumanBodyBones.Head):F1} elbow={ScreenBone(HumanBodyBones.RightLowerArm):F1} " +
                $"grip={ScreenBone(HumanBodyBones.RightHand):F1} bodyLight={BodyLight.Active} activeFxLights={lights.Count()}");
            foreach (var group in hero.GetComponentsInChildren<LODGroup>(true))
                ledger.WriteLine($"  LOD {ObjectId(group)} enabled={group.enabled} levels=" +
                    string.Join(" / ", group.GetLODs().Select(l => $"{l.screenRelativeTransitionHeight:F3} [{string.Join(",", l.renderers.Select(ObjectId))}]")));
            Vector3 beard = default, sleeve = default;
            foreach (var r in hero.GetComponentsInChildren<Renderer>(true))
            {
                if (r.enabled && r.name.Contains("09FCHR")) beard = cam.WorldToScreenPoint(r.bounds.center);
                if (r.enabled && r.name.Contains("14ALWR")) sleeve = cam.WorldToScreenPoint(r.bounds.center);
                r.GetPropertyBlock(rendererBlock);
                var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                ledger.WriteLine($"  renderer={ObjectId(r)} mesh={ObjectId(mesh)} active={r.gameObject.activeInHierarchy} " +
                    $"enabled={r.enabled} visible={r.isVisible} off={r.forceRenderingOff} layers={r.renderingLayerMask} " +
                    $"bounds={r.bounds} block={Overrides(rendererBlock)}");
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var m = materials[i];
                    r.GetPropertyBlock(slotBlock, i);
                    string state = !m ? "missing" : $"{ObjectId(m)} shader={ObjectId(m.shader)} passes={m.passCount} queue={m.renderQueue} " +
                        $"keywords=[{string.Join(",", m.shaderKeywords)}] baseMap={ObjectId(m.HasProperty(Albedo) ? m.GetTexture(Albedo) : null)} " +
                        $"emissionMap={ObjectId(m.HasProperty(EmissionMap) ? m.GetTexture(EmissionMap) : null)} " +
                        $"emission={(m.HasProperty(Emission) ? m.GetColor(Emission).ToString() : "-")}";
                    ledger.WriteLine($"    slot={i} {state} block={Overrides(slotBlock)}");
                }
            }
            if (beard.z > 0 && sleeve.z > 0)
                ledger.WriteLine($"  beardToSleevePx={Vector2.Distance(beard, sleeve):F1} sleeveDepthMinusBeard={sleeve.z-beard.z:F3}");
            ledger.Flush();
        }
    }
}
#endif
