using UnityEngine;

/// <summary>
/// Dar açıklıkta diz çöküp çalışan kurtarma görevlisi. Hazır hareket yerine bütün beden ellerin işine göre hesaplanır:
/// eller verilen yeri tutar, gövde eğilip döner, kalça ağırlığı taşır, baş işe ya da kazazedeye bakar.
/// El duruşu: +Z parmakların yönü, +Y elin sırtı, konum avuç içinin ortası (ElModeli ile aynı).
/// Kapatılınca kişi kendi hareketlerine (Insan) döner.
/// </summary>
[DefaultExecutionOrder(150)]
public class KurtarmaciBeden : MonoBehaviour
{
    [Tooltip("Baretteki fener (isteğe bağlı).")]
    public Light fener;
    public float kalcaYuksekligi = 0.37f;
    // Açıklıktan içeri uzanırken kalça yükselir, göğüs eşiğin üstünden geçer.
    [Tooltip("Kolların rahat çalıştığı uzaklık: kalçadan ele, öne doğru.")]
    public float erisim = 0.90f;

    [Tooltip("Boştaki ellerin dayandığı yer (eşiğin üstü): tabandan yukarı ve öne.")]
    public Vector3 dinlenme = new Vector3(0f, 0.72f, 0.88f);

    /// Başın baktığı yer (boşsa ellerin arası).
    [System.NonSerialized] public Transform bak;
    [System.NonSerialized] public float zorlanma;

    class El
    {
        public float s;
        public Vector3 yer, hedef, hiz;
        public Quaternion aci = Quaternion.identity, hedefAci = Quaternion.identity;
        public float kapama, hedefKapama, sure = 0.16f, agirlik = 1f;
        // Kemikler ve bağlama duruşundaki ölçüler (kişinin kendi ekseninde)
        public Transform omuz, ust, alt, el;
        public Quaternion omuz0, ust0, alt0, el0;
        public Vector3 du, da, n, uzun, sirt;
        public Transform[] parmak;
        public Transform bacak, diz, ayak, uc;
        public Quaternion bacak0, diz0, ayak0, uc0;
        public Vector3 bdu, bda, bn, bacakYeri, bacakYerel;
    }

    readonly El[] e = new El[2];
    Transform kalca, bel, gogus, ustGogus, boyun, bas;
    Quaternion kalca0, bel0, gogus0, ustGogus0, boyun0, bas0;
    SkinnedMeshRenderer[] ag;
    Vector3 taban;
    Quaternion yon = Quaternion.identity;
    float ileri, ileriHiz, egim = 58f, egimHiz, donus, donusHiz, ayakZ, ayakHiz, yanal, yanalHiz, zor;
    Vector3 bakis, bakisHiz;
    bool olculdu;

    public Vector3 On { get { return yon * Vector3.forward; } }
    public Vector3 Sag { get { return yon * Vector3.right; } }

    void Awake() { Olc(); enabled = false; }

    void Olc()
    {
        if (olculdu) return;
        olculdu = true;
        Animator an = GetComponent<Animator>();
        Quaternion k = Quaternion.Inverse(transform.rotation);
        System.Func<Transform, Quaternion> q = t => k * t.rotation;
        System.Func<Transform, Transform, Vector3> d = (a, b) => (k * (b.position - a.position)).normalized;
        kalca = an.GetBoneTransform(HumanBodyBones.Hips); bel = an.GetBoneTransform(HumanBodyBones.Spine); gogus = an.GetBoneTransform(HumanBodyBones.Chest);
        ustGogus = an.GetBoneTransform(HumanBodyBones.UpperChest); boyun = an.GetBoneTransform(HumanBodyBones.Neck); bas = an.GetBoneTransform(HumanBodyBones.Head);
        kalca0 = q(kalca); bel0 = q(bel); gogus0 = q(gogus); ustGogus0 = q(ustGogus); boyun0 = q(boyun); bas0 = q(bas);
        for (int i = 0; i < 2; i++)
        {
            bool sol = i == 0;
            El h = e[i] = new El { s = sol ? -1f : 1f };
            h.omuz = an.GetBoneTransform(sol ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
            h.ust = an.GetBoneTransform(sol ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            h.alt = an.GetBoneTransform(sol ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            h.el = an.GetBoneTransform(sol ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            h.omuz0 = q(h.omuz); h.ust0 = q(h.ust); h.alt0 = q(h.alt); h.el0 = q(h.el);
            h.du = d(h.ust, h.alt); h.da = d(h.alt, h.el); h.n = Vector3.Cross(h.du, h.da).normalized;
            int b = (int)(sol ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            Transform isaret = an.GetBoneTransform((HumanBodyBones)b), orta = an.GetBoneTransform((HumanBodyBones)(b + 3)), serce = an.GetBoneTransform((HumanBodyBones)(b + 9));
            h.uzun = d(h.el, orta);
            Vector3 yan = d(serce, isaret);
            h.sirt = Vector3.Cross(h.uzun, yan).normalized * h.s * -1f;
            h.parmak = new Transform[8];
            for (int p = 0; p < 4; p++) for (int j = 0; j < 2; j++) h.parmak[p * 2 + j] = an.GetBoneTransform((HumanBodyBones)(b + p * 3 + j));
            h.bacak = an.GetBoneTransform(sol ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            h.diz = an.GetBoneTransform(sol ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            h.ayak = an.GetBoneTransform(sol ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            h.uc = an.GetBoneTransform(sol ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
            h.bacak0 = q(h.bacak); h.diz0 = q(h.diz); h.ayak0 = q(h.ayak); if (h.uc != null) h.uc0 = q(h.uc);
            h.bdu = d(h.bacak, h.diz); h.bda = d(h.diz, h.ayak); h.bn = Vector3.Cross(h.bdu, h.bda).normalized;
            h.bacakYeri = k * (h.bacak.position - kalca.position);
            h.bacakYerel = h.bacak.localPosition;
        }
        ag = GetComponentsInChildren<SkinnedMeshRenderer>(true);
    }

    /// Verilen yere, verilen yöne bakarak diz çöker. Eller dizlerin önünde bekler.
    public void Basla(Vector3 yer, Vector3 ileriYon)
    {
        Olc();
        taban = yer;
        yon = Quaternion.LookRotation(Vector3.ProjectOnPlane(ileriYon, Vector3.up));
        transform.SetPositionAndRotation(taban, yon);
        ileri = ayakZ = yanal = donus = 0f;
        for (int i = 0; i < 2; i++)
        {
            Dinlen(i);
            e[i].yer = e[i].hedef; e[i].aci = e[i].hedefAci; e[i].kapama = e[i].hedefKapama;
        }
        bakis = taban + yon * new Vector3(0f, 0.5f, 1.5f);
        foreach (SkinnedMeshRenderer r in ag) r.updateWhenOffscreen = true;
        enabled = true;
    }

    void OnDisable()
    {
        if (!olculdu || ag == null) return;
        foreach (SkinnedMeshRenderer r in ag) if (r != null) r.updateWhenOffscreen = false;
        for (int i = 0; i < 2; i++) if (e[i] != null && e[i].bacak != null) e[i].bacak.localPosition = e[i].bacakYerel;
        if (fener != null) fener.enabled = false;
    }

    // ---------------------------------------------------------------- Eller
    /// i: 0 sol, 1 sağ. sure: ele yumuşak gidiş (0: tam yapışır). agirlik: gövde bu eli ne kadar izler.
    public void ElKoy(int i, Vector3 yer, Quaternion aci, float kapama, float sure, float agirlik = 1f)
    {
        El h = e[i];
        h.hedef = yer; h.hedefAci = aci; h.hedefKapama = kapama; h.sure = sure; h.agirlik = agirlik;
    }

    public void Dinlen(int i, float sure = 0.30f)
    {
        float s = i == 0 ? -1f : 1f;
        ElKoy(i, taban + yon * new Vector3(s * 0.19f, dinlenme.y, dinlenme.z), yon * Quaternion.LookRotation(new Vector3(-s * 0.3f, -0.10f, 1f), new Vector3(s * 0.5f, 1f, 0f)), 22f, sure);
    }

    public Vector3 ElYeri(int i) { return e[i].yer; }
    public bool Yetisti(int i, float tol = 0.03f) { return (e[i].yer - e[i].hedef).sqrMagnitude < tol * tol; }

    // ---------------------------------------------------------------- Duruş
    static Quaternion Yonelt(Vector3 d, Vector3 n, Vector3 d0, Vector3 n0) { return Quaternion.LookRotation(d, n) * Quaternion.Inverse(Quaternion.LookRotation(d0, n0)); }

    /// İki kemikli uzuv: ucu hedefe, eklem verilen yana. Alt kemiğin son dönüşünü verir.
    static Quaternion Uzuv(Transform ust, Transform alt, Transform uc, Quaternion ust0, Quaternion alt0, Vector3 du0, Vector3 da0, Vector3 n0, Vector3 hedef, Vector3 eklem, out Vector3 altYon)
    {
        float l1 = Vector3.Distance(ust.position, alt.position), l2 = Vector3.Distance(alt.position, uc.position);
        Vector3 p = ust.position, d = hedef - p;
        float u = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.02f, (l1 + l2) * 0.997f);
        Vector3 y = d.normalized, yan = Vector3.ProjectOnPlane(eklem, y).normalized;
        float c = Mathf.Clamp((l1 * l1 + u * u - l2 * l2) / (2f * l1 * u), -1f, 1f);
        Vector3 ek = p + y * (l1 * c) + yan * (l1 * Mathf.Sqrt(1f - c * c)), son = p + y * u, n = Vector3.Cross(yan, y);
        altYon = (son - ek).normalized;
        ust.rotation = Yonelt((ek - p).normalized, n, du0, n0) * ust0;
        Quaternion a = Yonelt(altYon, n, da0, n0);
        alt.rotation = a * alt0;
        return a;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || !olculdu) return;
        float t = Time.time;
        zor = Mathf.MoveTowards(zor, zorlanma, dt * 4f);

        // Eller hedefe gider; bir şey tutuyorsa ona yapışır.
        for (int i = 0; i < 2; i++)
        {
            El h = e[i];
            if (h.sure <= 0.001f) { h.yer = h.hedef; h.aci = h.hedefAci; h.hiz = Vector3.zero; }
            else
            {
                h.yer = Vector3.SmoothDamp(h.yer, h.hedef, ref h.hiz, h.sure, 3.5f, dt);
                h.aci = Quaternion.Slerp(h.aci, h.hedefAci, 1f - Mathf.Exp(-dt * 1.6f / h.sure));
            }
            h.kapama = Mathf.MoveTowards(h.kapama, h.hedefKapama, dt * 190f);
        }

        // Gövde elleri izler: uzanınca eğilir ve öne kayar, çekince topuklarının üstüne oturur.
        float ag0 = e[0].agirlik + e[1].agirlik;
        Vector3 m = Quaternion.Inverse(yon) * ((e[0].yer * e[0].agirlik + e[1].yer * e[1].agirlik) / Mathf.Max(0.01f, ag0) - taban);
        float uzak = m.z - erisim;
        ileri = Mathf.SmoothDamp(ileri, Mathf.Clamp(uzak, -0.14f, 1.1f), ref ileriHiz, 0.24f, 2f, dt);
        egim = Mathf.SmoothDamp(egim, Mathf.Clamp(60f + (m.z - ileri - erisim) * 55f + (0.42f - m.y) * 18f, 44f, 74f) - 5f * zor, ref egimHiz, 0.20f, 200f, dt);
        donus = Mathf.SmoothDamp(donus, Mathf.Clamp(Mathf.Atan2(m.x, 0.62f) * Mathf.Rad2Deg * 0.85f, -42f, 42f), ref donusHiz, 0.20f, 300f, dt);
        yanal = Mathf.SmoothDamp(yanal, Mathf.Clamp(m.x * 0.22f, -0.08f, 0.08f), ref yanalHiz, 0.25f, 1f, dt);
        ayakZ = Mathf.SmoothDamp(ayakZ, ileri, ref ayakHiz, 0.40f, 1.5f, dt);

        float nefes = Mathf.Sin(t * (2.0f + zor * 2.2f)) * (0.9f + zor * 0.8f), titre = (Mathf.PerlinNoise(t * 17f, 0.3f) - 0.5f) * 1.8f * zor, sal = (Mathf.PerlinNoise(t * 0.5f, 5f) - 0.5f) * 2.5f;
        System.Func<float, float, Quaternion> g = (ka, kd) => yon * Quaternion.Euler(0f, donus * kd + sal * ka, 0f) * Quaternion.Euler(egim * ka + nefes * ka + titre * ka, 0f, -donus * 0.18f * kd);
        kalca.position = taban + yon * new Vector3(yanal * 0.5f, kalcaYuksekligi - 0.04f * Mathf.Clamp01(-ileri * 6f) + 0.20f * Mathf.SmoothStep(0f, 1f, ileri / 0.5f) + 0.004f * nefes, ileri);
        Quaternion kq = g(0.62f, 0.25f), gq = g(1f, 1f);
        kalca.rotation = kq * kalca0;
        bel.rotation = g(0.78f, 0.5f) * bel0;
        gogus.rotation = g(0.92f, 0.8f) * gogus0;
        ustGogus.rotation = gq * ustGogus0;

        // Baş
        Vector3 bh = bak != null ? bak.position : (e[0].yer + e[1].yer) * 0.5f;
        bakis = Vector3.SmoothDamp(bakis, bh, ref bakisHiz, 0.16f, 12f, dt);
        Vector3 by = bakis - bas.position;
        Vector3 gy = Vector3.ProjectOnPlane(gq * Vector3.forward + gq * Vector3.up * 0.9f, yon * Vector3.right).normalized;
        by = Vector3.RotateTowards(gy, by.normalized, 62f * Mathf.Deg2Rad, 0f);
        Quaternion bq = Quaternion.LookRotation(by, Vector3.Slerp(Vector3.up, gq * Vector3.up, 0.15f)) * Quaternion.Euler(titre, 0f, Mathf.Sin(t * 0.7f) * 1.5f);
        boyun.rotation = Quaternion.Slerp(gq, bq, 0.5f) * boyun0;
        bas.rotation = bq * bas0;

        for (int i = 0; i < 2; i++)
        {
            El h = e[i];
            // Kol: omuz öne verilir, dirsek dışa ve aşağı.
            Vector3 bilek = h.yer - h.aci * Vector3.forward * 0.088f + h.aci * Vector3.up * 0.020f, ay;
            float boy = Vector3.Distance(h.ust.position, h.alt.position) + Vector3.Distance(h.alt.position, h.el.position);
            h.omuz.rotation = gq * h.omuz0;
            float ger = Mathf.Clamp01((Vector3.Distance(h.ust.position, bilek) / boy - 0.82f) / 0.25f);
            h.omuz.rotation = gq * Quaternion.Euler(0f, -h.s * 22f * ger, h.s * 6f * ger) * h.omuz0;
            Quaternion aq = Uzuv(h.ust, h.alt, h.el, h.ust0, h.alt0, h.du, h.da, h.n, bilek, gq * new Vector3(h.s * 0.9f, 0f, 0f) + Vector3.down * 0.8f, out ay);
            // Önkol burulması: bilek tek başına dönmez.
            Vector3 u1 = Vector3.ProjectOnPlane(aq * h.sirt, ay), u2 = Vector3.ProjectOnPlane(h.aci * Vector3.up, ay);
            if (u1.sqrMagnitude > 1e-4f && u2.sqrMagnitude > 1e-4f) h.alt.rotation = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(u1, u2, ay), -150f, 150f) * 0.55f, ay) * h.alt.rotation;
            h.el.rotation = h.aci * Quaternion.Inverse(Quaternion.LookRotation(h.uzun, h.sirt)) * h.el0;
            // Parmaklar
            Vector3 duz = h.aci * Vector3.forward, eksen = Vector3.Cross(duz, -(h.aci * Vector3.up)).normalized;
            for (int p = 0; p < h.parmak.Length; p++)
            {
                Transform f = h.parmak[p];
                if (f == null || f.childCount == 0) continue;
                float simdi = Vector3.SignedAngle(duz, Vector3.ProjectOnPlane(f.GetChild(0).position - f.position, eksen), eksen);
                f.rotation = Quaternion.AngleAxis(h.kapama * (1f + p % 2) - simdi, eksen) * f.rotation;
            }
            // Bacak: diz yerde, ayak geride parmak ucunda
            h.bacak.position = kalca.position + kq * h.bacakYeri;
            Vector3 bilekA = taban + yon * new Vector3(h.s * 0.15f + yanal * 0.5f, 0.12f, ayakZ - 0.12f - (i == 0 ? 0.04f : 0f)), ba;
            Uzuv(h.bacak, h.diz, h.ayak, h.bacak0, h.diz0, h.bdu, h.bda, h.bn, bilekA, yon * new Vector3(h.s * 0.18f, 0f, 1f), out ba);
            h.ayak.rotation = yon * Quaternion.Euler(72f, h.s * 6f, 0f) * h.ayak0;
            if (h.uc != null) h.uc.rotation = yon * Quaternion.Euler(8f, h.s * 6f, 0f) * h.uc0;
        }

        if (fener != null)
        {
            Vector3 f0 = bq * Vector3.forward;
            fener.transform.position = bas.position + f0 * 0.17f + bq * Vector3.up * 0.20f;
            fener.transform.rotation = Quaternion.LookRotation(f0 + Vector3.down * 0.12f);
        }
    }
}
