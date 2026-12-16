using System.Collections.Generic;
using UnityEngine;

public enum YakitTuru { Yag, Ahsap, Kumas }

/// <summary>
/// Yangının küçük bir parçası. Nesnenin konumu alevin DİBİDİR (yanan yüzey).
/// Toz yalnızca dibe gelirse kaplama yapar ve ateşi boğar; alevin tepesine sıkmak neredeyse işe yaramaz.
/// Hücreler komşularını ısıtarak yayılır. Hesabı AtesAlani yapar.
/// </summary>
public class AtesHucresi : MonoBehaviour
{
    public YakitTuru yakit = YakitTuru.Ahsap;
    [Tooltip("Ocak gözü gibi dışarıdan beslenen kaynak mı? Gaz açıkken sönmez.")]
    public bool beslenen;
    [Tooltip("Tam yanarken alev boyu (metre).")]
    public float alevBoyu = 0.7f;
    public Transform alevKok;
    [Tooltip("Yanan yüzeyde kalan is lekesi.")]
    public Material isMalzemesi;

    [Header("Durum (otomatik)")]
    [Range(0f, 1f)] public float siddet;
    [Range(0f, 1f)] public float toz;
    [Range(0f, 1f)] public float isi;

    [System.NonSerialized] public readonly List<AtesHucresi> komsular = new List<AtesHucresi>();
    [System.NonSerialized] public float korSuresi;

    ParticleSystem[] parcaciklar;
    float[] oranlar;
    float gorunen, komur;
    MeshRenderer[] isler;
    MaterialPropertyBlock isBlok;

    public bool Yaniyor { get { return siddet > 0.01f; } }
    public bool Tehlikeli { get { return Yaniyor || korSuresi > 0f; } }

    void Awake()
    {
        if (alevKok == null) return;
        parcaciklar = alevKok.GetComponentsInChildren<ParticleSystem>(true);
        oranlar = new float[parcaciklar.Length];
        for (int i = 0; i < parcaciklar.Length; i++)
        {
            oranlar[i] = parcaciklar[i].emission.rateOverTimeMultiplier;
            parcaciklar[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void Update()
    {
        if (parcaciklar == null) return;
        gorunen = Mathf.MoveTowards(gorunen, siddet, Time.deltaTime * 1.6f);
        bool yak = gorunen > 0.02f;
        for (int i = 0; i < parcaciklar.Length; i++)
        {
            ParticleSystem ps = parcaciklar[i];
            if (yak && !ps.isEmitting) ps.Play(false);
            else if (!yak && ps.isEmitting) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (!yak) continue;
            var y = ps.emission;
            y.rateOverTimeMultiplier = oranlar[i] * Mathf.Lerp(0.35f, 1f, gorunen);
        }
        IsBirak();
        if (yak)
        {
            // Küçük ateş basık ve dar, büyük ateş uzun: en ve boy ayrı ölçeklenir.
            float boy = alevBoyu * Mathf.Lerp(0.28f, 1f, gorunen);
            float en = alevBoyu * Mathf.Lerp(0.40f, 0.85f, gorunen);
            alevKok.localScale = new Vector3(en, boy, en);
        }
    }

    /// Ateş arkasındaki yüzeyi karartır; sönünce is kalır.
    void IsBirak()
    {
        if (isMalzemesi == null || siddet < 0.05f || komur >= 1f) return;
        if (isler == null) IsleriKur();
        komur = Mathf.Min(1f, komur + siddet * Time.deltaTime * 0.07f);
        if (isBlok == null) isBlok = new MaterialPropertyBlock();
        Color r = isMalzemesi.GetColor("_BaseColor");
        r.a = Mathf.SmoothStep(0f, 0.92f, komur);
        isBlok.SetColor("_BaseColor", r);
        for (int i = 0; i < isler.Length; i++) isler[i].SetPropertyBlock(isBlok);
    }

    void IsleriKur()
    {
        List<MeshRenderer> l = new List<MeshRenderer>();
        Vector3 b = transform.position + Vector3.up * 0.10f;
        RaycastHit en = new RaycastHit(), c;
        float k = 0.45f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 y = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            if (Physics.Raycast(b, y, out c, k, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(c.normal.y) < 0.2f) { k = c.distance; en = c; }
        }
        if (en.collider != null)
        {
            // Leke yüzeyin kenarından taşmasın.
            float w = alevBoyu * 1.5f, h = alevBoyu * 2.1f;
            Vector3 yan = Vector3.Cross(Vector3.up, en.normal);
            while (w > 0.12f && !(Yuzeyde(en, yan * w * 0.45f) && Yuzeyde(en, yan * -w * 0.45f))) w *= 0.8f;
            while (h > 0.12f && !Yuzeyde(en, Vector3.up * h * 0.75f)) h *= 0.8f;
            l.Add(Leke(en, new Vector2(w, h), h * 0.26f));
        }
        if (yakit != YakitTuru.Yag && Physics.Raycast(b, Vector3.down, out c, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            l.Add(Leke(c, Vector2.one * alevBoyu * 1.3f, 0f));
        isler = l.ToArray();
    }

    static bool Yuzeyde(RaycastHit c, Vector3 kayma)
    {
        RaycastHit d;
        return Physics.Raycast(c.point + kayma + c.normal * 0.05f, -c.normal, out d, 0.07f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    MeshRenderer Leke(RaycastHit c, Vector2 boy, float yukari)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(g.GetComponent<Collider>());
        g.name = "Is";
        g.transform.position = c.point + c.normal * 0.004f + Vector3.up * yukari;
        g.transform.rotation = Quaternion.LookRotation(-c.normal, Mathf.Abs(c.normal.y) > 0.5f ? Vector3.forward : Vector3.up);
        g.transform.localScale = new Vector3(boy.x, boy.y, 1f);
        g.transform.SetParent(c.transform, true);
        MeshRenderer r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = isMalzemesi;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }
}
