using System.Collections.Generic;
using UnityEngine;

public enum InsanHali { Dur, Otur, Cok, Yarali }

/// <summary>
/// Oyundaki kişi: oturur, yürür, koşar, çöker, konuşur. Nereye gideceğine senaryo karar verir;
/// bu script yolu izler, kalabalıkta itişir, yere basar ve uygun hareketi oynatır.
/// </summary>
[RequireComponent(typeof(Animator))]
public class Insan : MonoBehaviour
{
    public static readonly List<Insan> Hepsi = new List<Insan>();

    public string ad = "";
    public bool kadin;
    [Tooltip("Boş değilse sakin dururken bu hareket oynar (ör. ders anlatma).")]
    public string durusHareketi = "";
    public InsanHali hal = InsanHali.Dur;
    [Tooltip("0: sakin, 1: panik. Duruş ve yürüyüş buna göre değişir.")]
    [Range(0f, 1f)] public float panik;
    [Tooltip("Kalabalıkta kişiler arasında korunan mesafe.")]
    public float aralik = 0.46f;
    public float oturmaKaymasi = -0.07f;
    [Tooltip("Yaralı: aksayarak yürür.")]
    public bool topal;

    Animator an;
    Konusma konusma;
    CapsuleCollider kapsul;
    readonly List<Vector3> yol = new List<Vector3>();
    System.Action varinca;
    float hiz = 1.4f, gercekHiz, yerY, takilma, kapan, faz;
    string oynayan = "";
    Vector3 itme;
    Transform bakilan, uzanilan;
    float uzanma;
    float bakma;
    Quaternion hedefYon;
    bool yonVar;

    public bool Yuruyor { get { return yol.Count > 0; } }
    public Vector3 BasKonumu { get { Transform b = an != null ? an.GetBoneTransform(HumanBodyBones.Head) : null; return b != null ? b.position : transform.position + Vector3.up * 1.6f; } }

    void Awake()
    {
        an = GetComponent<Animator>();
        an.applyRootMotion = false;
        kapsul = GetComponent<CapsuleCollider>();
        if (kapsul != null) kapsul.excludeLayers = ~(1 << 2);     // yalnız oyuncuya engel olur, sandalyeleri fırlatmaz
        konusma = gameObject.AddComponent<Konusma>();
        yerY = transform.position.y;
        faz = Random.value;
        hedefYon = transform.rotation;
    }

    void OnEnable() { Hepsi.Add(this); oynayan = ""; }
    void OnDisable() { Hepsi.Remove(this); }

    // ---------------------------------------------------------------- Emirler
    public void BalonHepUstte() { konusma.HepUstte(); }
    public void Soyle(string metin, float sure = 0f) { konusma.Goster(this, metin, sure); }

    /// Noktaları sırayla izler. hizi: 1.2 yürüme, 1.8 hızlı yürüme, 3+ koşma.
    public void Git(float hizi, System.Action bitince, params Vector3[] noktalar)
    {
        yol.Clear();
        yol.AddRange(noktalar);
        hiz = hizi;
        varinca = bitince;
        hal = InsanHali.Dur;
        yonVar = false;
        takilma = 0f;
    }

    public void Ekle(params Vector3[] noktalar) { yol.AddRange(noktalar); }

    public void Dur()
    {
        yol.Clear();
        varinca = null;
    }

    public void Cok() { Dur(); hal = InsanHali.Cok; }
    public void Yaralan() { Dur(); hal = InsanHali.Yarali; }
    public void Kalk() { hal = InsanHali.Dur; }
    public void Don(Vector3 nokta) { Vector3 y = nokta - transform.position; y.y = 0f; if (y.sqrMagnitude > 0.01f) { hedefYon = Quaternion.LookRotation(y); yonVar = true; } }
    /// Çömelip elini verilen noktaya uzatır (null: indir).
    public void ElUzat(Transform t) { uzanilan = t; if (t != null) { Dur(); hal = InsanHali.Yarali; } }
    public void Bak(Transform t) { bakilan = t; }

    // ---------------------------------------------------------------- Hareket
    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector3 eski = transform.position;
        if (yol.Count > 0) Yuru(dt);
        else
        {
            if (yonVar) transform.rotation = Quaternion.RotateTowards(transform.rotation, hedefYon, 260f * dt);
            if (hal == InsanHali.Dur) Ayril(dt, 0.6f);
        }
        if (hal == InsanHali.Dur) YereBas(dt);
        Vector3 d = transform.position - eski;
        d.y = 0f;
        gercekHiz = Mathf.Lerp(gercekHiz, d.magnitude / dt, 1f - Mathf.Exp(-9f * dt));
        kapan = Mathf.MoveTowards(kapan, hal == InsanHali.Cok ? 1f : 0f, dt * 2.2f);
        bakma = Mathf.MoveTowards(bakma, bakilan != null && hal != InsanHali.Cok ? 1f : 0f, dt * 2f);
        if (kapsul != null)
        {
            float boy = hal == InsanHali.Dur ? 1.7f : hal == InsanHali.Otur ? 1.25f : 0.85f;
            kapsul.height = boy;
            kapsul.center = new Vector3(0f, boy * 0.5f + 0.02f, 0f);
        }
        Oynat();
    }

    void Yuru(float dt)
    {
        Vector3 fark = yol[0] - transform.position;
        fark.y = 0f;
        float u = fark.magnitude, yeter = yol.Count > 1 ? 0.35f : 0.12f;
        if (u < yeter || (takilma > 1.2f && u < 0.8f))
        {
            yol.RemoveAt(0);
            takilma = 0f;
            if (yol.Count == 0)
            {
                System.Action v = varinca;
                varinca = null;
                if (v != null) v();
            }
            return;
        }
        Vector3 yon = fark / u;
        Vector3 it = Itme(hiz > 2.5f ? 0.8f : 1f);
        // Öndeki biri yolu kapatıyorsa yavaşla, yana kay.
        float engel = Mathf.Clamp01(-Vector3.Dot(it, yon));
        Vector3 adim = yon * hiz * Mathf.Min(1f, u / 0.3f + 0.35f) * (1f - engel * 0.9f) + (it - yon * Vector3.Dot(it, yon)) * 1.1f;
        Vector3 yeni = transform.position + adim * dt;
        transform.position = yeni;
        takilma = adim.magnitude < hiz * 0.25f ? takilma + dt : Mathf.Max(0f, takilma - dt);
        Vector3 bak = Vector3.Lerp(yon, adim.normalized, 0.4f);
        if (bak.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(bak), 1f - Mathf.Exp(-8f * dt));
    }

    /// Yakındaki kişilerden (ve oyuncudan) uzaklaştıran yön.
    Vector3 Itme(float oran)
    {
        Vector3 t = Vector3.zero;
        for (int i = 0; i < Hepsi.Count; i++)
        {
            Insan o = Hepsi[i];
            if (o == this || o.hal == InsanHali.Otur || Mathf.Abs(o.transform.position.y - transform.position.y) > 1f) continue;
            Vector3 f = transform.position - o.transform.position;
            f.y = 0f;
            float u = f.magnitude, r = aralik * oran;
            if (u < r && u > 0.001f) t += f / u * (1f - u / r) * 2.2f;
        }
        OyuncuDurumu oy = OyuncuDurumu.Ornek;
        if (oy != null)
        {
            Vector3 f = transform.position - oy.AyakKonumu;
            if (Mathf.Abs(f.y) < 1.2f)
            {
                f.y = 0f;
                float u = f.magnitude;
                if (u < 0.55f && u > 0.001f) t += f / u * (1f - u / 0.55f) * 2.4f;
            }
        }
        itme = Vector3.Lerp(itme, Vector3.ClampMagnitude(t, 1.6f), 0.35f);
        return itme;
    }

    void Ayril(float dt, float guc)
    {
        Vector3 i = Itme(0.9f);
        if (i.sqrMagnitude < 0.02f) return;
        Vector3 p = transform.position + i * guc * dt;
        // Duvarın içine itilmesin.
        if (!Physics.CheckSphere(p + Vector3.up * 1f, 0.16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) transform.position = p;
    }

    /// Kişiyi yere basacak şekilde başka bir yere taşır.
    public void Isinla(Vector3 p) { transform.position = p; yerY = p.y; }

    static readonly RaycastHit[] vurus = new RaycastHit[12];

    void YereBas(float dt)
    {
        Vector3 p = transform.position;
        int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.55f, Vector3.down, vurus, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float en = float.MinValue;
        for (int i = 0; i < n; i++)
            if (vurus[i].collider.attachedRigidbody == null && vurus[i].normal.y > 0.6f) en = Mathf.Max(en, vurus[i].point.y);
        if (en > float.MinValue) yerY = en;
        p.y = Mathf.MoveTowards(p.y, yerY, Mathf.Max(2.2f, Mathf.Abs(p.y - yerY) * 9f) * dt);
        transform.position = p;
    }

    // ---------------------------------------------------------------- Animasyon
    void Gec(string klip, float sure, float oran = -1f)
    {
        if (oynayan == klip) return;
        oynayan = klip;
        an.CrossFadeInFixedTime(klip, sure, 0, oran >= 0f ? oran : faz * 5f);
    }

    void Oynat()
    {
        string c = kadin ? "f_" : "m_";
        float v = gercekHiz;
        an.speed = 1f;
        if (hal == InsanHali.Otur) Gec(c + (panik > 0.4f ? "sit_table_idle_look_around" : "sit_table_idle_neutral_01"), 0.5f);
        else if (hal == InsanHali.Cok || hal == InsanHali.Yarali) Gec(c + "crouch_idle", 0.35f);
        else if (topal && v > 0.2f) { Gec(kadin ? "f_walk_injured" : "m_run_injured", 0.25f, faz); an.speed = Mathf.Clamp(v / (kadin ? 1.13f : 3.2f), 0.45f, 1.3f); }
        else if (v > 2.3f)
        {
            bool hizli = v > 4f;
            Gec(c + (hizli ? "run_fast_01" : "run_neutral"), 0.2f, faz);
            an.speed = Mathf.Clamp(v / (hizli ? 5.3f : 3.0f), 0.7f, 1.4f);
        }
        else if (v > 0.25f)
        {
            bool hizli = panik > 0.3f || v > 1.5f;
            Gec(c + (hizli ? "walk_fast_01" : "walk_neutral"), 0.22f, faz);
            an.speed = Mathf.Clamp(v / (hizli ? 1.5f : 1.3f), 0.55f, 1.6f);
        }
        else
        {
            bool konusuyor = konusma != null && konusma.Gorunuyor;
            string d = konusuyor ? (panik > 0.35f || !kadin ? "gestic_talk_nervous_01" : "gestic_talk_excited_01")
                : panik > 0.35f ? "idle_nervous_01" : durusHareketi != "" ? durusHareketi : "idle_neutral_01";
            Gec(c + d, 0.35f);
        }
    }

    void OnAnimatorIK(int katman)
    {
        if (an == null) return;
        if (hal == InsanHali.Otur) an.bodyPosition += Vector3.up * oturmaKaymasi;
        if (kapan > 0.01f) an.bodyPosition += Vector3.down * 0.10f * Mathf.SmoothStep(0f, 1f, kapan);
        if (bakilan != null || bakma > 0f)
        {
            an.SetLookAtWeight(bakma * 0.8f, 0.15f, 0.85f, 0f, 0.6f);
            if (bakilan != null) an.SetLookAtPosition(bakilan.position);
        }
    }

    /// Kapan: gövde öne kapanır, eller enseyi korur (kemikler animasyondan sonra elle döndürülür).
    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        uzanma = Mathf.MoveTowards(uzanma, uzanilan != null ? 1f : 0f, Time.deltaTime * 1.4f);
        if (uzanma > 0.01f && uzanilan != null)
        {
            float w = Mathf.SmoothStep(0f, 1f, uzanma);
            Egil(HumanBodyBones.Spine, 14f * w);
            Egil(HumanBodyBones.Chest, 8f * w);
            Egil(HumanBodyBones.Neck, -16f * w);
            Kol(false, uzanilan.position, transform.position + transform.right * 0.7f + Vector3.up * 0.3f, w);
            // Parmaklar karşıdakine uzanır, el bileği sarkmaz.
            Transform el = an.GetBoneTransform(HumanBodyBones.RightHand), parmak = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (el != null && parmak != null)
                el.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(parmak.position - el.position, transform.forward + Vector3.up * 0.08f), w) * el.rotation;
        }
        if (kapan < 0.01f) return;
        float k = Mathf.SmoothStep(0f, 1f, kapan);
        Egil(HumanBodyBones.Spine, 34f * k);
        Egil(HumanBodyBones.Chest, 24f * k);
        Egil(HumanBodyBones.Neck, 14f * k);
        Egil(HumanBodyBones.Head, 18f * k);
        Vector3 b = BasKonumu, sag = transform.right, on = transform.forward;
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Kol(i == 0, b + sag * s * 0.06f + Vector3.up * 0.14f - on * 0.02f, b + sag * s * 0.40f + on * 0.20f, k);
        }
    }

    void Egil(HumanBodyBones kemik, float aci)
    {
        Transform t = an.GetBoneTransform(kemik);
        if (t != null) t.rotation = Quaternion.AngleAxis(aci, transform.right) * t.rotation;
    }

    /// İki kemikli kol çözümü: el hedefe, dirsek yana.
    void Kol(bool sol, Vector3 hedef, Vector3 dirsekYonu, float agirlik)
    {
        Transform ust = an.GetBoneTransform(sol ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        Transform alt = an.GetBoneTransform(sol ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Transform el = an.GetBoneTransform(sol ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        if (ust == null || alt == null || el == null) return;
        Quaternion u0 = ust.rotation, a0 = alt.rotation;
        float l1 = Vector3.Distance(ust.position, alt.position), l2 = Vector3.Distance(alt.position, el.position);
        Vector3 d = hedef - ust.position;
        float u = Mathf.Clamp(d.magnitude, 0.05f, (l1 + l2) * 0.995f);
        Vector3 n = d.normalized, yan = Vector3.ProjectOnPlane(dirsekYonu - ust.position, n).normalized;
        float c = Mathf.Clamp((l1 * l1 + u * u - l2 * l2) / (2f * l1 * u), -1f, 1f);
        Vector3 dirsek = ust.position + n * (l1 * c) + yan * (l1 * Mathf.Sqrt(1f - c * c));
        ust.rotation = Quaternion.FromToRotation(alt.position - ust.position, dirsek - ust.position) * ust.rotation;
        alt.rotation = Quaternion.FromToRotation(el.position - alt.position, ust.position + n * u - alt.position) * alt.rotation;
        Quaternion u1 = ust.rotation, a1 = alt.rotation;
        ust.rotation = Quaternion.Slerp(u0, u1, agirlik);
        alt.rotation = Quaternion.Slerp(a0, a1, agirlik);
    }
}
