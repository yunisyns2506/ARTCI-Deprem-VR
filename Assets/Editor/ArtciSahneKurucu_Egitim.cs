// =====================================================================
//  ARTÇI — Eğitim simülasyonu kurucuları ve Türk evi/okulu iç detayları
//  (Duvar görev panosu, L-demir sabitleme istasyonu/yuvası, Afet çantası
//   ve 5 acil durum eşyası, görünür yarı saydam Hayat Üçgeni bölgeleri,
//   kalorifer peteği, perde, duvar prizi, çerçeveli tablo, orta sehpa)
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class ArtciSahneKurucu
{
    static readonly List<GameObject> fizikselTutulabilirler = new List<GameObject>();

    // =================================================================
    //  1) Görünür yarı saydam Güvenli Bölge / Hayat Üçgeni
    // =================================================================
    static Bolge GuvenliBolgeGorselliKur(string ad, Vector3 merkez, Vector3 boyut, bool comelmeGerekli, Transform grup)
    {
        Bolge b = BolgeYap(ad, BolgeTuru.GuvenliBolge, merkez, boyut, grup);
        b.comelmeGerekli = comelmeGerekli;

        // Yarı saydam hacim göstergesi (1. videodaki gibi)
        GameObject hacim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hacim.name = "Alan_Gorseli";
        hacim.transform.SetParent(b.transform, false);
        hacim.transform.localPosition = Vector3.zero;
        hacim.transform.localScale = boyut;
        ColliderKaldir(hacim);
        Renderer r = hacim.GetComponent<Renderer>();
        r.sharedMaterial = mat["Guvenli_Hacim"];
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GuvenliAlanGorseli gorsel = b.gameObject.AddComponent<GuvenliAlanGorseli>();
        gorsel.bolge = b;
        gorsel.hacimRenderer = r;
        return b;
    }

    // =================================================================
    //  3) L-Demir Sabitleme İstasyonu & Yuvaları (1. ve 2. video)
    // =================================================================
    static SabitlemeGorevYoneticisi SabitlemeYoneticisiKur(Transform sistemGrubu, Gorev gorev, int toplamYuva)
    {
        GameObject g = new GameObject("SabitlemeGorevYoneticisi");
        g.transform.SetParent(sistemGrubu, false);
        SabitlemeGorevYoneticisi y = g.AddComponent<SabitlemeGorevYoneticisi>();
        y.gorev = gorev;
        y.toplamYuva = toplamYuva;
        return y;
    }

    /// Tepsi içinde fiziksel tutulabilir çelik L-demir aparatları oluşturur.
    static void LDemirIstasyonuKur(Vector3 konum, float yAci, int adet, SabitlemeGorevYoneticisi yonetici, Transform grup)
    {
        GameObject kok = new GameObject("LDemir_Istasyonu");
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        // Metal tepsi
        Susle(Parca(kok, "Tepsi", new Vector3(0f, 0.015f, 0f), new Vector3(0.46f, 0.03f, 0.28f), "Metal_Koyu"));

        for (int i = 0; i < adet; i++)
        {
            float lx = (i - (adet - 1) * 0.5f) * 0.12f;
            GameObject d = new GameObject("LDemir_" + (i + 1));
            d.transform.SetParent(kok.transform, false);
            d.transform.localPosition = new Vector3(lx, 0.06f, 0f);
            d.transform.SetParent(grup, true);

            // L biçimli çelik köşebent + vida delikleri
            Susle(Parca(d, "Kol_Yatay", new Vector3(0f, -0.025f, 0f), new Vector3(0.035f, 0.01f, 0.11f), "Krom"));
            Susle(Parca(d, "Kol_Dikey", new Vector3(0f, 0.02f, -0.05f), new Vector3(0.035f, 0.09f, 0.01f), "Krom"));
            Susle(Parca(d, "Vida_1", new Vector3(0f, 0.04f, -0.056f), new Vector3(0.014f, 0.014f, 0.008f), "Metal_Koyu"));
            Susle(Parca(d, "Vida_2", new Vector3(0f, -0.018f, 0.025f), new Vector3(0.014f, 0.008f, 0.014f), "Metal_Koyu"));

            GameObject tutma = new GameObject("TutmaNoktasi");
            tutma.transform.SetParent(d.transform, false);
            tutma.transform.localPosition = Vector3.zero;

            BoxCollider bc = d.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.08f, 0.12f, 0.14f);
            Rigidbody rb = d.AddComponent<Rigidbody>();
            rb.mass = 0.25f;
            d.AddComponent<LDemirAparati>();
            fizikselTutulabilirler.Add(d);
        }

        GameObject sayac = Yazi("LDemir_Sayac", "L-DEMİRLER  0 / " + adet,
            konum + Vector3.up * 0.28f, yAci, 0.0055f, new Color(0.95f, 0.9f, 0.65f), grup);
        if (yonetici != null) yonetici.sayacYazisi = sayac.GetComponent<TMPro.TextMeshPro>();
    }

    /// Yüksek dolap/kitaplık üst duvar birleşimine parlak yeşil L-demir sabitleme yuvası koyar.
    static SabitlemeYuvasi SabitlemeYuvasiKur(string mobilyaAdi, Vector3 konum, float yAci, Rigidbody mobilyaRb,
        SabitlemeGorevYoneticisi yonetici, Transform grup)
    {
        GameObject kok = new GameObject("SabitlemeYuvasi_" + mobilyaAdi);
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        // Parlak yeşil hedef şerit (2. videodaki gibi)
        GameObject hedef = Susle(Parca(kok, "Hedef_Serit", Vector3.zero, new Vector3(0.32f, 0.055f, 0.045f), "Isikli_Yesil"));

        // Takıldığında belirecek metal L-demir
        GameObject takili = new GameObject("Takili_LDemir");
        takili.transform.SetParent(kok.transform, false);
        Susle(Parca(takili, "Kol_Yatay", new Vector3(0f, -0.02f, 0.05f), new Vector3(0.05f, 0.012f, 0.13f), "Krom"));
        Susle(Parca(takili, "Kol_Dikey", new Vector3(0f, 0.04f, -0.01f), new Vector3(0.05f, 0.12f, 0.012f), "Krom"));
        Susle(Parca(takili, "Vida_1", new Vector3(0f, 0.06f, 0f), new Vector3(0.018f, 0.018f, 0.01f), "Metal_Koyu"));
        Susle(Parca(takili, "Vida_2", new Vector3(0f, -0.01f, 0.08f), new Vector3(0.018f, 0.01f, 0.018f), "Metal_Koyu"));

        BoxCollider bc = kok.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.42f, 0.24f, 0.24f);
        bc.isTrigger = false;   // masaüstü ışını da görebilsin

        SabitlemeYuvasi yuva = kok.AddComponent<SabitlemeYuvasi>();
        yuva.mobilyaAdi = mobilyaAdi;
        yuva.sabitlenecekMobilya = mobilyaRb;
        yuva.hedefGorsel = hedef;
        yuva.takiliDemirGorsel = takili;
        yuva.yonetici = yonetici;
        return yuva;
    }

    // =================================================================
    //  5) Yaşanmış Türk Evi / Okulu İç Detayları
    // =================================================================
    /// Pencere altı beyaz döküm/panel kalorifer peteği.
    static void KaloriferPetegiKur(string ad, Vector3 merkez, float genislik, float yAci, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = merkez;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);
        Susle(Parca(kok, "Govde", Vector3.zero, new Vector3(genislik, 0.56f, 0.08f), "Beyaz"));
        Susle(Parca(kok, "UstIzgara", new Vector3(0f, 0.285f, 0f), new Vector3(genislik + 0.01f, 0.015f, 0.09f), "Metal_Gri"));
        Susle(ParcaSilindir(kok, "Vana", new Vector3(genislik * 0.5f + 0.03f, 0.22f, 0f), 0.04f, 0.05f, new Vector3(0f, 0f, 90f), "Beyaz"));
    }

    /// Pencere kenarlarına korniş + çift kanat kumaş perde.
    static void PerdeKur(string ad, Vector3 pencereMerkez, float pencereGenislik, float yukseklik, float yAci, string kumasMat, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = pencereMerkez;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        float ustY = yukseklik * 0.5f + 0.22f;
        float kanatH = yukseklik + 0.65f;
        float kanatY = ustY - kanatH * 0.5f;
        Susle(Parca(kok, "Kornis", new Vector3(0f, ustY, -0.09f), new Vector3(pencereGenislik + 0.65f, 0.03f, 0.04f), "Metal_Koyu"));
        Susle(Parca(kok, "Perde_Sol", new Vector3(-pencereGenislik * 0.5f - 0.14f, kanatY, -0.09f), new Vector3(0.36f, kanatH, 0.05f), kumasMat));
        Susle(Parca(kok, "Perde_Sag", new Vector3(pencereGenislik * 0.5f + 0.14f, kanatY, -0.09f), new Vector3(0.36f, kanatH, 0.05f), kumasMat));
    }

    /// Duvar elektrik prizi.
    static void PrizKur(string ad, Vector3 konum, float yAci, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);
        Susle(Parca(kok, "Plaka", Vector3.zero, new Vector3(0.085f, 0.085f, 0.015f), "Beyaz"));
        Susle(Parca(kok, "Yuva", new Vector3(0f, 0f, -0.008f), new Vector3(0.045f, 0.045f, 0.006f), "Metal_Gri"));
    }

    /// Çerçeveli duvar tablosu.
    static void TabloKur(string ad, Vector3 konum, float gen, float yuk, float yAci, string icMat, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);
        Susle(Parca(kok, "Cerceve", Vector3.zero, new Vector3(gen, yuk, 0.03f), "Ahsap_Koyu"));
        Susle(Parca(kok, "Resim", new Vector3(0f, 0f, -0.012f), new Vector3(gen - 0.08f, yuk - 0.08f, 0.012f), icMat));
    }

    /// Salon orta sehpası.
    static void OrtaSehpaKur(string ad, Vector3 tabanKonum, float yAci, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = tabanKonum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);
        Parca(kok, "Tabla", new Vector3(0f, 0.42f, 0f), new Vector3(1.1f, 0.04f, 0.62f), "Ahsap_Acik");
        Parca(kok, "Ayak_1", new Vector3(-0.48f, 0.2f, -0.24f), new Vector3(0.04f, 0.4f, 0.04f), "Metal_Koyu");
        Parca(kok, "Ayak_2", new Vector3(0.48f, 0.2f, -0.24f), new Vector3(0.04f, 0.4f, 0.04f), "Metal_Koyu");
        Parca(kok, "Ayak_3", new Vector3(-0.48f, 0.2f, 0.24f), new Vector3(0.04f, 0.4f, 0.04f), "Metal_Koyu");
        Parca(kok, "Ayak_4", new Vector3(0.48f, 0.2f, 0.24f), new Vector3(0.04f, 0.4f, 0.04f), "Metal_Koyu");
    }

    /// Duvar içi kapı geçiş kasası (odalar arası açık/kapılı gerçekçi geçitler).
    static void KapiGecitKasaKur(string ad, Vector3 tabanMerkez, float genislik, float yukseklik, bool zEkseniBoyunca, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = tabanMerkez;
        kok.transform.rotation = Quaternion.Euler(0f, zEkseniBoyunca ? 90f : 0f, 0f);
        kok.transform.SetParent(grup, true);
        float yg = genislik * 0.5f;
        Susle(Parca(kok, "Sol", new Vector3(-yg + 0.03f, yukseklik * 0.5f, 0f), new Vector3(0.06f, yukseklik, 0.20f), "Ahsap_Koyu"));
        Susle(Parca(kok, "Sag", new Vector3(yg - 0.03f, yukseklik * 0.5f, 0f), new Vector3(0.06f, yukseklik, 0.20f), "Ahsap_Koyu"));
        Susle(Parca(kok, "Ust", new Vector3(0f, yukseklik - 0.03f, 0f), new Vector3(genislik + 0.06f, 0.06f, 0.20f), "Ahsap_Koyu"));
    }
}
