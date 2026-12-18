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
        if (kapsul != null) kapsul.excludeLayers = ~(1 << 2);     // sandalyeleri fırlatmaz; oyuncuyla çarpışması aşağıda kapatılır
        konusma = gameObject.AddComponent<Konusma>();
        yerY = transform.position.y;
        faz = Random.value;
        hedefYon = transform.rotation;
        OlcuAl();
    }

    void OnEnable() { Hepsi.Add(this); oynayan = ""; }
    void OnDisable() { Hepsi.Remove(this); }

    // ---------------------------------------------------------------- Beden ölçüleri (ilk duruştan)
    class El
    {
        public Transform kok, omuz;
        public Transform[] parmak;          // her parmağın ilk iki boğumu
        public Vector3 uzun, avuc;          // elin kendi ekseninde: parmak yönü ve avucun baktığı yön
    }
    readonly El[] eller = new El[2];
    Transform bas;
    Quaternion basFarki;

    void OlcuAl()
    {
        bas = an.GetBoneTransform(HumanBodyBones.Head);
        if (bas != null) basFarki = Quaternion.Inverse(bas.rotation) * transform.rotation;
        for (int i = 0; i < 2; i++)
        {
            bool sol = i == 0;
            El e = eller[i] = new El();
            e.kok = an.GetBoneTransform(sol ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            e.omuz = an.GetBoneTransform(sol ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
            int b = (int)(sol ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            List<Transform> l = new List<Transform>();
            for (int p = 0; p < 4; p++) for (int s = 0; s < 2; s++) { Transform t = an.GetBoneTransform((HumanBodyBones)(b + p * 3 + s)); if (t != null) l.Add(t); }
            e.parmak = l.ToArray();
            Transform isaret = an.GetBoneTransform((HumanBodyBones)b), orta = an.GetBoneTransform((HumanBodyBones)(b + 3)), serce = an.GetBoneTransform((HumanBodyBones)(b + 9));
            if (e.kok == null || isaret == null || orta == null || serce == null) { e.kok = null; continue; }
            Vector3 u = (orta.position - e.kok.position).normalized, yan = (isaret.position - serce.position).normalized, a = Vector3.Cross(u, yan).normalized * (sol ? -1f : 1f);
            e.uzun = Quaternion.Inverse(e.kok.rotation) * u;
            e.avuc = Quaternion.Inverse(e.kok.rotation) * a;
        }
    }

    /// Eli çevirir: parmaklar "yon"e uzanır, avuç "avuc"a bakar; parmaklar verilen açı kadar kapanır.
    void ElYonu(El e, Vector3 yon, Vector3 avuc, float kapama, float agirlik)
    {
        if (e == null || e.kok == null) return;
        Quaternion hedef = Quaternion.LookRotation(yon, avuc) * Quaternion.Inverse(Quaternion.LookRotation(e.uzun, e.avuc));
        e.kok.rotation = Quaternion.Slerp(e.kok.rotation, hedef, agirlik);
        Vector3 eksen = Vector3.Cross(e.kok.rotation * e.uzun, e.kok.rotation * e.avuc).normalized;
        Vector3 duz = e.kok.rotation * e.uzun;
        for (int i = 0; i < e.parmak.Length; i++)
        {
            Transform t = e.parmak[i];
            if (t.childCount == 0) continue;
            // Parmağın şu anki açısından bağımsız: ilk boğum "kapama", ikincisi iki katı kadar kapanır.
            float simdi = Vector3.SignedAngle(duz, Vector3.ProjectOnPlane(t.GetChild(0).position - t.position, eksen), eksen);
            t.rotation = Quaternion.AngleAxis((kapama * (1 + i % 2) - simdi) * agirlik, eksen) * t.rotation;
        }
    }

    // ---------------------------------------------------------------- Tepkiler
    float irkilme = -1f;
    Transform eskiBakilan;

    /// Biri seslendi: irkilir, sesin geldiği yere döner.
    public void Duy(Transform kaynak)
    {
        if (hal == InsanHali.Cok) return;
        irkilme = 0f;
        if (bakilan != kaynak) { eskiBakilan = bakilan; bakilan = kaynak; StartCoroutine(BakmayiBirak(kaynak)); }
        if (!Yuruyor && hal == InsanHali.Dur && kaynak != null) Don(kaynak.position);
    }

    System.Collections.IEnumerator BakmayiBirak(Transform kaynak)
    {
        yield return new WaitForSeconds(2.5f);
        if (bakilan == kaynak) bakilan = eskiBakilan;
    }

    Vector3 tutunulan;
    bool tutunuyor;
    /// Çökünce bir eliyle buraya (masanın ayağı) tutunur, öbür eliyle ensesini korur.
    public void TutunYeri(Vector3 p) { tutunulan = p; tutunuyor = true; }

    /// Oyuncunun uzattığı eli tutar (null: bırakır). Yürürken de çalışır.
    public Transform elVerilen;
    /// İki eliyle tutar (ağır bir şeyi kaldırırken).
    public bool ikiEl;
    float elVerme;

    float adimYolu;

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

    public void Cok() { Dur(); hal = InsanHali.Cok; SesUretici.Cal(SesUretici.Kumas, transform.position, 0.35f); }
    public void Yaralan() { Dur(); hal = InsanHali.Yarali; }
    public void Kalk() { hal = InsanHali.Dur; }
    public void Don(Vector3 nokta) { Vector3 y = nokta - transform.position; y.y = 0f; if (y.sqrMagnitude > 0.01f) { hedefYon = Quaternion.LookRotation(y); yonVar = true; } }
    /// Çömelip elini verilen noktaya uzatır (null: indir).
    public void ElUzat(Transform t) { uzanilan = t; if (t != null) { Dur(); hal = InsanHali.Yarali; } }
    public void Bak(Transform t) { bakilan = t; }

    // ---------------------------------------------------------------- Hareket
    static CharacterController[] oyuncular;
    static float oyuncuAramasi = -10f;
    float yoksayZamani;

    /// Kişinin gövdesi oyuncuya çarpmaz: yürüyen biri oyuncunun içine girince onu yukarı kaldırıp
    /// sıkıştırıyordu. Kişiler zaten oyuncudan uzak durur (Itme).
    void OyuncuyuYoksay()
    {
        if (kapsul == null) return;
        if (oyuncular == null || Time.time - oyuncuAramasi > 2f)
        {
            oyuncular = FindObjectsByType<CharacterController>(FindObjectsInactive.Include);
            oyuncuAramasi = Time.time;
        }
        for (int i = 0; i < oyuncular.Length; i++)
            if (oyuncular[i] != null) Physics.IgnoreCollision(kapsul, oyuncular[i], true);
    }

    void Update()
    {
        // Kapatılan çarpışma, bir taraf kapanıp açılınca sıfırlanır; ara ara yenilenir.
        if (Time.time >= yoksayZamani) { yoksayZamani = Time.time + 2f; OyuncuyuYoksay(); }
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
        adimYolu += d.magnitude;
        if (adimYolu > (gercekHiz > 2.3f ? 1.05f : 0.68f))
        {
            adimYolu = 0f;
            OyuncuDurumu oy = OyuncuDurumu.Ornek;
            if (oy != null && d.magnitude < 0.5f && (oy.KafaKonumu - transform.position).sqrMagnitude < 144f)
                SesUretici.Cal(SesUretici.Adim(transform.position), transform.position, gercekHiz > 2.3f ? 0.34f : 0.2f, kadin ? 1.06f : 0.92f);
        }
        kapan = Mathf.MoveTowards(kapan, hal == InsanHali.Cok ? 1f : 0f, dt * 2.2f);
        bakma = Mathf.MoveTowards(bakma, bakilan != null && hal != InsanHali.Cok ? 1f : 0f, dt * 2f);
        if (kapsul != null)
        {
            float boy = hal == InsanHali.Dur ? 1.7f : hal == InsanHali.Otur ? 1.25f : 0.85f;
            kapsul.height = boy;
            kapsul.center = new Vector3(0f, boy * 0.5f + 0.02f, 0f);
        }
        // Kemikleri elle döndürürken animasyon görünmese de her kare yazılmalı; yoksa eğilme üst üste birikir.
        bool elleDurus = kapan > 0f || uzanilan != null || uzanma > 0f || elVerilen != null || elVerme > 0f || irkilme >= 0f;
        an.cullingMode = elleDurus ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;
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
        if (an.cullingMode != AnimatorCullingMode.AlwaysAnimate) return;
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
        if (irkilme >= 0f)
        {
            irkilme += Time.deltaTime;
            float q = Mathf.Sin(Mathf.Clamp01(irkilme / 0.55f) * Mathf.PI);
            Egil(HumanBodyBones.Spine, -5f * q);
            Egil(HumanBodyBones.Chest, -5f * q);
            for (int i = 0; i < 2; i++) if (eller[i] != null && eller[i].omuz != null) eller[i].omuz.rotation = Quaternion.AngleAxis((i == 0 ? -9f : 9f) * q, transform.forward) * eller[i].omuz.rotation;
            if (irkilme > 0.55f) irkilme = -1f;
        }
        elVerme = Mathf.MoveTowards(elVerme, elVerilen != null && kapan < 0.01f ? 1f : 0f, Time.deltaTime * 2.5f);
        if (elVerme > 0.01f && elVerilen != null)
        {
            // Oyuncuya yakın olan elini yukarı, onun eline uzatır.
            bool sol = Vector3.Dot(elVerilen.position - transform.position, transform.right) < 0f;
            float w = Mathf.SmoothStep(0f, 1f, elVerme);
            if (ikiEl) { Egil(HumanBodyBones.Spine, 18f * w); Egil(HumanBodyBones.Chest, 10f * w); }
            for (int i = 0; i < 2; i++)
            {
                if (!ikiEl && (i == 0) != sol) continue;
                El e = eller[i];
                float y = i == 0 ? -1f : 1f;
                Vector3 p = elVerilen.position + (ikiEl ? transform.right * y * 0.2f : Vector3.zero);
                Kol(i == 0, p, transform.position + transform.right * y * 0.5f + Vector3.up * 0.3f - transform.forward * 0.2f, w);
                // Tek el: avuç içe; iki el: avuçlar yukarı, yükün altında.
                ElYonu(e, (p - transform.position - Vector3.up * (ikiEl ? 0.9f : 0.6f)).normalized, ikiEl ? Vector3.up : -transform.right * y, ikiEl ? 45f : 28f, w);
            }
        }
        if (kapan < 0.01f || bas == null) return;
        float k = Mathf.SmoothStep(0f, 1f, kapan);
        // Gövde, sırtı yere yakın olacak kadar kapanır (herkesin duruşu farklı; kalan açı ölçülür).
        Transform kalca = an.GetBoneTransform(HumanBodyBones.Hips);
        Vector3 govde = bas.position - kalca.position;
        float egim = Mathf.Atan2(Vector3.Dot(govde, transform.forward), govde.y) * Mathf.Rad2Deg;
        float kalan = Mathf.Clamp(KapanmaEgimi - egim, 0f, 80f) * k;
        Egil(HumanBodyBones.Spine, kalan * 0.62f);
        Egil(HumanBodyBones.Chest, kalan * 0.50f);
        Egil(HumanBodyBones.Neck, 8f * k);
        Egil(HumanBodyBones.Head, 14f * k);
        // Başın kendi eksenleri: eller başla birlikte döner, havada kalmaz.
        Quaternion bq = bas.rotation * basFarki;
        Vector3 b = bas.position, sag = bq * Vector3.right, on = bq * Vector3.forward, yukari = bq * Vector3.up;
        bool tutanSol = Vector3.Dot(tutunulan - transform.position, transform.right) < 0f;
        for (int i = 0; i < 2; i++)
        {
            El e = eller[i];
            if (e == null || e.kok == null) continue;
            float s = i == 0 ? -1f : 1f;
            if (tutunuyor && tutanSol == (i == 0))
            {
                Vector3 y = Vector3.ProjectOnPlane(tutunulan - transform.position, Vector3.up).normalized;
                Vector3 disari = Vector3.Cross(Vector3.up, y) * s;       // el ayağın dış yanında, avuç ayağa bakar
                Vector3 p = tutunulan - y * 0.075f + disari * 0.035f;
                Kol(i == 0, p, transform.position + transform.right * s * 0.55f + Vector3.up * 0.1f, k);
                ElYonu(e, y, -disari, 62f, k);
                continue;
            }
            // Avuç ensede ve kafanın arkasında; iki elin parmakları birbirine doğru, dirsekler yüzün iki yanında önde.
            if (e.omuz != null) e.omuz.rotation = Quaternion.AngleAxis(s * 14f * k, on) * e.omuz.rotation;
            float ust = i == 0 ? 0.015f : -0.015f;          // eller üst üste biner, iç içe geçmez
            Vector3 bilek = b + sag * s * (bilekYan) + yukari * (bilekUst + ust) - on * (bilekArka + (i == 0 ? 0.018f : 0f));
            Kol(i == 0, bilek, b + sag * s * 0.34f + on * 0.30f + yukari * 0.10f, k);
            ElYonu(e, (-sag * s + yukari * 0.45f - on * 0.12f).normalized, on, 16f, k);
        }
    }

    const float KapanmaEgimi = 66f;
    const float bilekYan = 0.115f, bilekUst = 0.055f, bilekArka = 0.085f;

    void Egil(HumanBodyBones kemik, float aci)
    {
        Transform t = an.GetBoneTransform(kemik);
        if (t == null) return;
        if (kemik != HumanBodyBones.Spine) { t.rotation = Quaternion.AngleAxis(aci, transform.right) * t.rotation; return; }
        // Bu iskelette bacaklar bel kemiğine bağlı: bel eğilirken bacaklar yerinde kalsın.
        Transform l = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), r = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Vector3 lp = l.position, rp = r.position;
        Quaternion lq = l.rotation, rq = r.rotation;
        t.rotation = Quaternion.AngleAxis(aci, transform.right) * t.rotation;
        l.SetPositionAndRotation(lp, lq);
        r.SetPositionAndRotation(rp, rq);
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
