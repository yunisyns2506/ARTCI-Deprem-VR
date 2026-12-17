using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sade oyun arayüzü. Yazılar kısa süre görünür ve söner; ekranda sürekli duran kalabalık yoktur.
///   Masaüstü : sol üstte hedefler, altta mesaj kartı, ortada nişan noktası ve ipucu.
///   VR       : mesaj kartı önünde süzülür; hedef listesi sol bileğe bakınca açılır.
/// Bütün parçalar oyun başında kodla oluşturulur.
/// </summary>
public class HudGosterge : MonoBehaviour
{
    public TMP_FontAsset yaziTipi;
    public TMP_FontAsset yaziTipiKalin;

    [Header("VR")]
    public float uzaklik = 1.25f;
    public float yukseklikFarki = -0.34f;
    public float yumusaklik = 4f;

    static readonly Color Zemin = new Color(0.05f, 0.06f, 0.08f, 0.80f);
    static readonly Color Vurgu = new Color(1f, 0.70f, 0.22f);
    static readonly Color Olumlu = new Color(0.40f, 0.85f, 0.52f);
    static readonly Color Soluk = new Color(1f, 1f, 1f, 0.62f);

    class Kart
    {
        public RectTransform kok;
        public CanvasGroup grup;
        public TextMeshProUGUI yazi;
        public Image serit;
        public float enGenis, bosluk;
        public string son;

        public void Yaz(string s)
        {
            if (s == son) return;
            son = s;
            yazi.text = s;
            Vector2 b = yazi.GetPreferredValues(s, enGenis, 0f);
            kok.sizeDelta = new Vector2(Mathf.Min(enGenis, b.x) + bosluk * 2f + 2f, b.y + bosluk * 1.3f);
        }
    }

    class Satir { public GameObject kok; public Image daire; public TextMeshProUGUI yazi; }

    Canvas ana, bilek;
    Kart mesaj, ipucu, alet, sayac, altyazi, adimlar;
    RectTransform hedefler, canDolgu;
    CanvasGroup hedefGrup, canGrup;
    TextMeshProUGUI hedefBaslik;
    Image nisan;
    readonly List<Satir> satirlar = new List<Satir>();
    Sprite yuvarlak, daireDolu, daireBos;
    Material ustteMat;
    bool masaustu, kuruldu;
    string sonMesaj = "";
    float mesajSuresi, hedefSuresi;
    int sonTamam = -1;
    Transform solEl;

    static Sprite ortakYuvarlak;
    /// Diğer dünya içi yazılar (konuşma balonu) da aynı görünümü kullanır.
    public static Sprite Yuvarlak { get { return ortakYuvarlak != null ? ortakYuvarlak : (ortakYuvarlak = Sekil(48, 14f, false, new Vector4(16f, 16f, 16f, 16f))); } }
    public static TMP_FontAsset Yazi;

    // ---------------------------------------------------------------- Kurulum
    void Awake() { Yazi = yaziTipi; }
    void Start() { Kur(); }

    void Kur()
    {
        MasaustuTestKontrol m = FindAnyObjectByType<MasaustuTestKontrol>();
        bool yeni = m != null && m.isActiveAndEnabled;
        if (kuruldu && yeni == masaustu) return;
        masaustu = yeni;
        kuruldu = true;
        if (ana != null) Destroy(ana.gameObject);
        if (bilek != null) Destroy(bilek.gameObject);
        satirlar.Clear();
        if (yuvarlak == null) SekilleriCiz();

        ana = Tuval("Arayuz", masaustu);
        Transform t = ana.transform;
        if (masaustu)
        {
            nisan = Resim("Nisan", t, daireDolu, new Color(1f, 1f, 1f, 0.75f));
            nisan.rectTransform.sizeDelta = new Vector2(7f, 7f);
            mesaj = KartYap("Mesaj", t, new Vector2(0.5f, 0f), new Vector2(0f, 96f), 860f, 30f, 26f);
            altyazi = KartYap("AltYazi", t, new Vector2(0.5f, 0f), new Vector2(0f, 56f), 1040f, 30f, 28f);
            adimlar = KartYap("Adimlar", t, new Vector2(0.5f, 1f), new Vector2(0f, -36f), 900f, 32f, 28f);
            ipucu = KartYap("Ipucu", t, new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), 620f, 24f, 16f);
            alet = KartYap("Alet", t, new Vector2(1f, 0f), new Vector2(-40f, 40f), 520f, 22f, 16f);
            sayac = KartYap("Sayac", t, new Vector2(0.5f, 1f), new Vector2(0f, -32f), 420f, 24f, 18f);
            HedefleriKur(t, new Vector2(0f, 1f), new Vector2(40f, -40f));
            CaniKur(t, new Vector2(0f, 0f), new Vector2(40f, 40f));
        }
        else
        {
            ((RectTransform)t).sizeDelta = new Vector2(1000f, 400f);
            t.localScale = Vector3.one * 0.00085f;
            mesaj = KartYap("Mesaj", t, new Vector2(0.5f, 0.5f), Vector2.zero, 760f, 34f, 28f);
            altyazi = KartYap("AltYazi", t, new Vector2(0.5f, 1f), new Vector2(0f, -260f), 820f, 34f, 28f);
            adimlar = KartYap("Adimlar", t, new Vector2(0.5f, 0f), new Vector2(0f, 270f), 760f, 34f, 28f);
            bilek = Tuval("BilekPaneli", false);
            ((RectTransform)bilek.transform).sizeDelta = new Vector2(520f, 400f);
            bilek.transform.localScale = Vector3.one * 0.00042f;
            HedefleriKur(bilek.transform, new Vector2(0.5f, 1f), Vector2.zero);
            CaniKur(bilek.transform, new Vector2(0.5f, 1f), new Vector2(0f, 26f));
        }
    }

    Canvas Tuval(string ad, bool ekran)
    {
        GameObject g = new GameObject(ad, typeof(RectTransform));
        g.transform.SetParent(transform, false);
        Canvas c = g.AddComponent<Canvas>();
        CanvasScaler s = g.AddComponent<CanvasScaler>();
        if (ekran)
        {
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.matchWidthOrHeight = 0.5f;
        }
        else
        {
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 50;
            s.dynamicPixelsPerUnit = 4f;
        }
        return c;
    }

    Image Resim(string ad, Transform ebeveyn, Sprite s, Color renk)
    {
        GameObject g = new GameObject(ad, typeof(RectTransform));
        g.transform.SetParent(ebeveyn, false);
        Image i = g.AddComponent<Image>();
        i.sprite = s;
        i.color = renk;
        i.raycastTarget = false;
        if (s == yuvarlak) i.type = Image.Type.Sliced;
        if (!masaustu) i.material = UstteMateryal();
        return i;
    }

    /// VR'da panel duvarın içine girse bile görünür kalsın.
    Material UstteMateryal()
    {
        if (ustteMat == null)
        {
            ustteMat = new Material(Shader.Find("UI/Default"));
            ustteMat.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        }
        return ustteMat;
    }

    TextMeshProUGUI Metin(string ad, Transform ebeveyn, float boy, Color renk, bool kalin)
    {
        GameObject g = new GameObject(ad, typeof(RectTransform));
        g.transform.SetParent(ebeveyn, false);
        TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset f = kalin && yaziTipiKalin != null ? yaziTipiKalin : yaziTipi;
        if (f != null) t.font = f;
        t.fontSize = boy;
        t.color = renk;
        t.raycastTarget = false;
        if (!masaustu) t.fontMaterial.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        return t;
    }

    static void Yerlestir(RectTransform r, Vector2 capa, Vector2 konum)
    {
        r.anchorMin = r.anchorMax = r.pivot = capa;
        r.anchoredPosition = konum;
    }

    Kart KartYap(string ad, Transform ebeveyn, Vector2 capa, Vector2 konum, float enGenis, float boy, float bosluk)
    {
        Kart k = new Kart();
        Image arka = Resim(ad, ebeveyn, yuvarlak, Zemin);
        k.kok = arka.rectTransform;
        Yerlestir(k.kok, capa, konum);
        k.grup = arka.gameObject.AddComponent<CanvasGroup>();
        k.grup.alpha = 0f;
        k.yazi = Metin("Yazi", k.kok, boy, Color.white, false);
        k.yazi.alignment = TextAlignmentOptions.Center;
        k.yazi.lineSpacing = -6f;
        RectTransform y = k.yazi.rectTransform;
        y.anchorMin = Vector2.zero; y.anchorMax = Vector2.one;
        y.offsetMin = new Vector2(bosluk, 0f); y.offsetMax = new Vector2(-bosluk, 0f);
        k.serit = Resim("Serit", k.kok, yuvarlak, Vurgu);
        RectTransform s = k.serit.rectTransform;
        s.anchorMin = new Vector2(0f, 0f); s.anchorMax = new Vector2(0f, 1f); s.pivot = new Vector2(0f, 0.5f);
        s.sizeDelta = new Vector2(6f, -20f); s.anchoredPosition = new Vector2(9f, 0f);
        k.serit.enabled = false;
        k.enGenis = enGenis;
        k.bosluk = bosluk;
        return k;
    }

    void HedefleriKur(Transform ebeveyn, Vector2 capa, Vector2 konum)
    {
        Image arka = Resim("Hedefler", ebeveyn, yuvarlak, new Color(Zemin.r, Zemin.g, Zemin.b, masaustu ? 0.80f : 0.92f));
        hedefler = arka.rectTransform;
        Yerlestir(hedefler, capa, konum);
        hedefGrup = arka.gameObject.AddComponent<CanvasGroup>();
        hedefGrup.alpha = 0f;
        hedefBaslik = Metin("Baslik", hedefler, 22f, Vurgu, true);
        hedefBaslik.characterSpacing = 4f;
        Yerlestir(hedefBaslik.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -16f));
        hedefBaslik.rectTransform.sizeDelta = new Vector2(420f, 30f);
    }

    void CaniKur(Transform ebeveyn, Vector2 capa, Vector2 konum)
    {
        Image arka = Resim("Can", ebeveyn, yuvarlak, Zemin);
        Yerlestir(arka.rectTransform, capa, konum);
        arka.rectTransform.sizeDelta = new Vector2(280f, 16f);
        canGrup = arka.gameObject.AddComponent<CanvasGroup>();
        canGrup.alpha = 0f;
        Image d = Resim("Dolgu", arka.transform, yuvarlak, Color.white);
        canDolgu = d.rectTransform;
        canDolgu.anchorMin = canDolgu.anchorMax = canDolgu.pivot = new Vector2(0f, 0.5f);
        canDolgu.anchoredPosition = new Vector2(3f, 0f);
    }

    void SekilleriCiz()
    {
        yuvarlak = Sekil(48, 14f, false, new Vector4(16f, 16f, 16f, 16f));
        daireDolu = Sekil(64, 31f, false, Vector4.zero);
        daireBos = Sekil(64, 31f, true, Vector4.zero);
    }

    static Sprite Sekil(int n, float r, bool bos, Vector4 kenar)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Clamp;
        Color32[] p = new Color32[n * n];
        float m = n * 0.5f, ic = m - r - 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - m) - ic), dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - m) - ic);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                float a = Mathf.Clamp01(0.5f - d);
                if (bos) a = Mathf.Min(a, Mathf.Clamp01(d + 7f));
                p[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        t.SetPixels32(p);
        t.Apply(true);
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, kenar);
    }

    // ---------------------------------------------------------------- Her kare
    void LateUpdate()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyun == null || oyuncu == null || oyuncu.kafa == null) return;
        Kur();
        bool suruyor = oyun.OyunSuruyor;

        MesajiGoster(oyun, suruyor);
        HedefleriGoster(oyun, suruyor);
        AsistaniGoster(suruyor);
        AdimlariGoster();

        float can = Mathf.Clamp01(oyuncu.can / Mathf.Max(1f, oyuncu.maksimumCan));
        canDolgu.sizeDelta = new Vector2(Mathf.Max(10f, 274f * can), 10f);
        canDolgu.GetComponent<Image>().color = Color.Lerp(new Color(0.95f, 0.3f, 0.25f), Olumlu, can);
        Sondur(canGrup, suruyor && can < 0.995f ? 1f : 0f, 4f);

        if (masaustu) MasaustuParcalari(oyun, suruyor);
        else VrYerlesimi(oyuncu);
    }

    void MesajiGoster(OyunYoneticisi oyun, bool suruyor)
    {
        string uyari = oyun.uyari;
        if (!string.IsNullOrEmpty(uyari))
        {
            mesaj.Yaz(uyari);
            mesaj.serit.enabled = true;
            mesajSuresi = 0f;
            Sondur(mesaj.grup, suruyor ? 1f : 0f, 6f);
            return;
        }
        if (oyun.mesaj != sonMesaj)
        {
            sonMesaj = oyun.mesaj;
            mesajSuresi = string.IsNullOrEmpty(sonMesaj) ? 0f : Mathf.Clamp(3f + sonMesaj.Length * 0.06f, 5f, 12f);
        }
        if (oyun.asama == OyunAsamasi.Deprem) mesajSuresi = Mathf.Max(mesajSuresi, 0.1f);
        mesajSuresi -= Time.deltaTime;
        bool goster = suruyor && mesajSuresi > 0f;
        if (goster)
        {
            mesaj.Yaz(sonMesaj);
            mesaj.serit.enabled = oyun.asama == OyunAsamasi.Deprem;
        }
        Sondur(mesaj.grup, goster ? 1f : 0f, goster ? 6f : 2.5f);
    }

    /// Eğitim asistanının alt yazısı. Görünürken mesaj kartı yukarı kayar.
    void AsistaniGoster(bool suruyor)
    {
        EgitimAsistani s = EgitimAsistani.Ornek;
        string m = s != null ? s.AltYazi : "";
        bool var = !string.IsNullOrEmpty(m);
        if (var) altyazi.Yaz(m);
        Sondur(altyazi.grup, var ? 1f : 0f, var ? 8f : 4f);
        if (!masaustu) return;
        float y = altyazi.grup.alpha > 0.02f ? 56f + altyazi.kok.sizeDelta.y + 14f : 96f;
        mesaj.kok.anchoredPosition = new Vector2(0f, Mathf.Lerp(mesaj.kok.anchoredPosition.y, y, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime)));
    }

    int sonAdim = -1;

    /// Sarsıntıda üç adım: yapılan yeşile döner.
    void AdimlariGoster()
    {
        bool goster = VrElGorseli.Ornek != null && VrElGorseli.Sarsinti;
        if (goster)
        {
            int d = (GuvenliAlanHalkasi.Cok ? 1 : 0) | (GuvenliAlanHalkasi.Kapan ? 2 : 0) | (GuvenliAlanHalkasi.Tutun ? 4 : 0);
            if (d != sonAdim)
            {
                sonAdim = d;
                const string var = "<color=#5BE08A>", yok = "<color=#FFFFFF8C>";
                adimlar.Yaz(((d & 1) != 0 ? var : yok) + "ÇÖK</color>     " + ((d & 2) != 0 ? var : yok) + "KAPAN</color>     " + ((d & 4) != 0 ? var : yok) + "TUTUN</color>");
            }
        }
        Sondur(adimlar.grup, goster ? 1f : 0f, 5f);
    }

    void HedefleriGoster(OyunYoneticisi oyun, bool suruyor)
    {
        bool hazirlik = oyun.asama == OyunAsamasi.Hazirlik;
        int n = 0, tamam = 0;
        for (int i = 0; i < oyun.gorevler.Length; i++)
        {
            Gorev g = oyun.gorevler[i];
            if (g == null || g.gizli || (oyun.depremVar && g.hazirlikta != hazirlik) || g.depremde && !g.tamamlandi) continue;
            SatirYaz(n++, g.baslik, g.tamamlandi);
            if (g.tamamlandi) tamam++;
        }
        if (hazirlik && oyun.toplamTehlike > 0)
            SatirYaz(n++, "Tehlikeli eşyalar  " + oyun.bulunanTehlike + " / " + oyun.toplamTehlike, oyun.bulunanTehlike >= oyun.toplamTehlike);
        EnkazYoneticisi enkaz = EnkazYoneticisi.Ornek;
        if (enkaz != null) { if (enkaz.DurumYazisi != "") SatirYaz(n++, enkaz.DurumYazisi, false); }
        else if (oyun.asama == OyunAsamasi.Tahliye && oyun.toplanmaAlani != null) SatirYaz(n++, "Toplanma alanına git", false);
        for (int i = n; i < satirlar.Count; i++) if (satirlar[i].kok.activeSelf) satirlar[i].kok.SetActive(false);

        hedefBaslik.text = hazirlik ? "DEPREM ÖNCESİ" : "DEPREM SONRASI";
        float y = 56f, en = 220f;
        for (int i = 0; i < n; i++)
        {
            ((RectTransform)satirlar[i].kok.transform).anchoredPosition = new Vector2(24f, -y);
            y += satirlar[i].yazi.preferredHeight + 10f;
            en = Mathf.Max(en, satirlar[i].yazi.preferredWidth);
        }
        hedefler.sizeDelta = new Vector2(Mathf.Min(en, 400f) + 84f, y + 10f);

        if (tamam * 100 + n != sonTamam) { sonTamam = tamam * 100 + n; hedefSuresi = 9f; }
        hedefSuresi -= Time.deltaTime;
        bool goster = suruyor && n > 0 && oyun.asama != OyunAsamasi.Deprem;
        float a = goster ? (masaustu ? (hedefSuresi > 0f || MasaustuTestKontrol.HedefGoster ? 1f : 0.90f) : BilekGorunur()) : 0f;
        Sondur(hedefGrup, a, 5f);
    }

    void SatirYaz(int i, string metin, bool tamam)
    {
        while (satirlar.Count <= i)
        {
            Satir s = new Satir();
            s.kok = new GameObject("Satir", typeof(RectTransform));
            s.kok.transform.SetParent(hedefler, false);
            Yerlestir((RectTransform)s.kok.transform, new Vector2(0f, 1f), Vector2.zero);
            s.daire = Resim("Daire", s.kok.transform, daireBos, Soluk);
            Yerlestir(s.daire.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -7f));
            s.daire.rectTransform.sizeDelta = new Vector2(16f, 16f);
            s.yazi = Metin("Yazi", s.kok.transform, 24f, Color.white, false);
            Yerlestir(s.yazi.rectTransform, new Vector2(0f, 1f), new Vector2(30f, 0f));
            s.yazi.rectTransform.sizeDelta = new Vector2(400f, 30f);
            satirlar.Add(s);
        }
        Satir r = satirlar[i];
        if (!r.kok.activeSelf) r.kok.SetActive(true);
        if (r.yazi.text != metin) r.yazi.text = metin;
        r.daire.sprite = tamam ? daireDolu : daireBos;
        r.daire.color = tamam ? Olumlu : Soluk;
        r.yazi.color = tamam ? Soluk : Color.white;
    }

    ElNesnesi sonSag, sonSol;
    string sonIpucu;

    void MasaustuParcalari(OyunYoneticisi oyun, bool suruyor)
    {
        string s = MasaustuTestKontrol.Ipucu;
        bool var = !string.IsNullOrEmpty(s);
        if (var) ipucu.Yaz(s);
        Sondur(ipucu.grup, var ? 1f : 0f, 10f);
        nisan.color = var ? Vurgu : new Color(1f, 1f, 1f, 0.7f);
        nisan.rectTransform.sizeDelta = Vector2.one * (var ? 11f + 22f * MasaustuTestKontrol.IpucuOrani : 7f);

        ElNesnesi e = ElNesnesi.Eldeki;
        bool ikiEl = ElNesnesi.SagEl != null && ElNesnesi.SolEl != null && ElNesnesi.SagEl != ElNesnesi.SolEl;
        bool yaz = e != null && (ikiEl || !string.IsNullOrEmpty(e.kullanimIpucu));
        if (yaz && (ElNesnesi.SagEl != sonSag || ElNesnesi.SolEl != sonSol || e.kullanimIpucu != sonIpucu))
        {
            sonSag = ElNesnesi.SagEl; sonSol = ElNesnesi.SolEl; sonIpucu = e.kullanimIpucu;
            alet.Yaz(ikiEl ? "Sol el: " + sonSol.kisaAd + "     Sağ el: " + sonSag.kisaAd + "\n[Sol tık] kullan   [Q] bırak" : sonIpucu);
        }
        Sondur(alet.grup, suruyor && yaz ? 0.9f : 0f, 6f);

        bool sureVar = suruyor && !(oyun.asama == OyunAsamasi.Hazirlik && oyun.sureGizli && !oyun.KesifSuruyor)
            && oyun.asama != OyunAsamasi.Deprem && !oyun.ArtciSuruyor && (oyun.asama != OyunAsamasi.Tahliye || oyun.tahliyeSuresi > 0f);
        if (sureVar)
        {
            int sn = Mathf.Max(0, Mathf.CeilToInt(oyun.kalanSure));
            sayac.Yaz(sn / 60 + ":" + (sn % 60).ToString("00"));
            sayac.yazi.color = sn <= 20 ? Vurgu : Color.white;
        }
        Sondur(sayac.grup, sureVar ? 0.85f : 0f, 5f);
    }

    void VrYerlesimi(OyuncuDurumu oyuncu)
    {
        Transform kafa = oyuncu.kafa;
        Vector3 hedef = kafa.position + oyuncu.YatayBakis * uzaklik + Vector3.up * yukseklikFarki;
        Transform t = ana.transform;
        // Uzun süre kapalıysa doğrudan yeni yerinde belirsin; açıkken yumuşak takip etsin.
        float o = mesaj.grup.alpha < 0.02f ? 1f : 1f - Mathf.Exp(-yumusaklik * Time.deltaTime);
        t.position = Vector3.Lerp(t.position, hedef, o);
        t.rotation = Quaternion.LookRotation(t.position - kafa.position);

        if (solEl == null)
        {
            Transform kok = kafa.root;
            Transform[] hepsi = kok.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < hepsi.Length; i++) if (hepsi[i].name == "Left Controller") { solEl = hepsi[i]; break; }
        }
        if (solEl == null || bilek == null) return;
        Vector3 k = solEl.position + solEl.up * 0.07f - solEl.forward * 0.06f;
        bilek.transform.position = k + Vector3.up * 0.10f;
        bilek.transform.rotation = Quaternion.LookRotation(bilek.transform.position - kafa.position);
    }

    /// Sol elinin üstüne (saatine) bakınca hedef listesi açılır; yeni hedefte kendiliğinden bir süre görünür.
    float BilekGorunur()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (solEl == null) return 0f;
        Vector3 y = solEl.position - o.kafa.position;
        return y.magnitude < 0.75f && Vector3.Angle(o.kafa.forward, y) < 30f ? 1f : 0f;
    }

    static void Sondur(CanvasGroup g, float hedef, float hiz)
    {
        g.alpha = Mathf.MoveTowards(g.alpha, hedef, hiz * Time.unscaledDeltaTime);
    }
}
