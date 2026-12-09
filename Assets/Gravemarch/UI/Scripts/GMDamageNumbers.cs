using System;
using System.Globalization;
using TMPro;
using UnityEngine;

internal static class GMBattleNumber
{
    internal static string Format(int value)
    {
        long magnitude = Math.Abs((long)value);
        if (magnitude < 1000) return value.ToString(CultureInfo.InvariantCulture);

        bool millions = magnitude >= 1000000;
        decimal scaled = value / (millions ? 1000000m : 1000m);
        return Math.Round(scaled, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture)
            + (millions ? "m" : "k");
    }
}

/// Gravemarch UI: floating damage numbers that stay readable in a horde fight.
/// Flood control: (1) hits that land close together within a short window merge into one growing number,
/// (2) a fixed pool caps how many are on screen, (3) when the pool is full, ordinary hits are dropped and
/// crits steal the oldest ordinary number, (4) ordinary numbers are small and short-lived, crits are big.
public class GMDamageNumbers : MonoBehaviour
{
    public TMP_Text[] pool = new TMP_Text[0];
    public RectTransform area;                 // full-screen rect the numbers live in
    public float mergeRadius = 1.6f;           // world units
    public float mergeWindow = 0.35f;          // seconds
    public float life = 0.7f, critLife = 1.1f;
    public bool show = true;
    public float keepOutWidth = 1560f, keepOutHeight = 600f, keepOutBottom = 600f, bossHalfWidth = 960f, bossHeight = 330f;   // canvas units

    struct Num { public bool on, crit; public Vector3 world; public float amount, age, born, jitter; }
    Num[] nums;
    Camera cam;

    void Ensure() { if (nums == null || nums.Length != pool.Length) nums = new Num[pool.Length]; }

    public void Spawn(Vector3 world, float amount, bool crit)
    {
        if (!show || pool.Length == 0 || amount <= 0f) return;
        Ensure();
        int free = -1, oldestPlain = -1;
        float oldest = -1f;
        for (int i = 0; i < nums.Length; i++)
        {
            if (!nums[i].on) { if (free < 0) free = i; continue; }
            if (nums[i].age < mergeWindow && (nums[i].world - world).sqrMagnitude < mergeRadius * mergeRadius)
            {
                nums[i].amount += amount; nums[i].crit |= crit; nums[i].age = 0f; nums[i].born = 0f;
                Paint(i);
                return;
            }
            if (!nums[i].crit && nums[i].age > oldest) { oldest = nums[i].age; oldestPlain = i; }
        }
        if (free < 0)
        {
            if (!crit || oldestPlain < 0) return;      // full: ordinary hits are dropped
            free = oldestPlain;
        }
        nums[free] = new Num { on = true, crit = crit, world = world, amount = amount, jitter = UnityEngine.Random.Range(-40f, 40f) };
        Paint(free);
        pool[free].gameObject.SetActive(true);
        Place(free);
    }

    void Paint(int i)
    {
        var t = pool[i];
        t.text = GMBattleNumber.Format(Mathf.RoundToInt(nums[i].amount));
        t.fontSize = nums[i].crit ? 120f : 68f;   // canvas units (3840 x 2160 reference)
        var preferred = t.GetPreferredValues(t.text, Mathf.Infinity, Mathf.Infinity);
        t.rectTransform.sizeDelta = Vector2.Max(t.rectTransform.sizeDelta, preferred + Vector2.one * 12);
        t.color = nums[i].crit ? GMUIStyle.Gold : GMUIStyle.Parchment;
    }

    void Update() { Tick(Time.unscaledDeltaTime); }

    public void Tick(float dt)
    {
        if (pool.Length == 0) return;
        Ensure();
        for (int i = 0; i < nums.Length; i++)
        {
            if (!nums[i].on) continue;
            nums[i].age += dt; nums[i].born += dt;
            float l = nums[i].crit ? critLife : life;
            if (nums[i].age >= l) { nums[i].on = false; pool[i].gameObject.SetActive(false); continue; }
            Place(i);
        }
    }

    void Place(int i)
    {
        if (!cam) cam = Camera.main;
        var t = pool[i];
        float l = nums[i].crit ? critLife : life;
        float k = nums[i].age / l;
        Vector2 local = Vector2.zero;
        bool visible = true;
        if (cam)
        {
            Vector3 sp = cam.WorldToScreenPoint(nums[i].world + Vector3.up * 1.8f);
            visible = sp.z > 0f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, sp, null, out local);
        }
        else local = new Vector2(nums[i].world.x, nums[i].world.y);   // no camera (UI harness): world xy is canvas xy
        local += new Vector2(nums[i].jitter, 150f * k);
        // keep numbers off the HUD plates: the top-left block (province, objective) and the bottom skill bar
        var ar = area.rect;
        if (local.x < ar.xMin + keepOutWidth && local.y > ar.yMax - keepOutHeight) local.y = ar.yMax - keepOutHeight;
        if (GameState.Boss01 >= 0f && Mathf.Abs(local.x) < bossHalfWidth && local.y > ar.yMax - bossHeight) local.y = ar.yMax - bossHeight;   // the boss bar, top centre
        if (local.y < ar.yMin + keepOutBottom) local.y = ar.yMin + keepOutBottom;
        t.rectTransform.anchoredPosition = local;
        float pop = nums[i].born < 0.08f ? Mathf.Lerp(1.5f, 1f, nums[i].born / 0.08f) : 1f;
        t.rectTransform.localScale = Vector3.one * pop;
        var c = t.color; c.a = visible ? Mathf.Clamp01((1f - k) * 3f) : 0f; t.color = c;
    }

    public void Clear()
    {
        Ensure();
        for (int i = 0; i < nums.Length; i++) { nums[i].on = false; if (pool[i]) pool[i].gameObject.SetActive(false); }
    }
}
