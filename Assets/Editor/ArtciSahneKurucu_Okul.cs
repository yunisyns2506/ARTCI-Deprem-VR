// =====================================================================
//  ARTÇI — Level 1: OKUL (3 KATLI TÜRKİYE OKULU — 1. KAT SINIF)
//  Hazırlık (tehlike avı) -> Deprem (masa altı) -> Tahliye (koridor,
//  merdiven, okul girişi, okul bahçesi) -> Toplanma alanında 2 soru
// =====================================================================

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    // ---- Ölçüler (metre) ----
    const float OkulKat = 3.4f;          // 1. katın zemin yüksekliği (zemin kat üstünde)
    const float SinifGenislik = 9f;      // X: -4.5 .. 4.5
    const float SinifDerinlik = 7f;      // Z: -3.5 .. 3.5   (tahta +Z duvarında)
    const float Yukseklik = 3.2f;        // kat içi yükseklik
    const float Duvar = 0.15f;
    const float KoridorX0 = 4.65f;
    const float KoridorX1 = 7.15f;
    const float KoridorOrta = 5.9f;

    static void OkulSahnesiniKur()
    {
        float y0 = OkulKat;

        Transform gIsik = Grup("--- ISIKLAR ---");
        Transform gBina = Grup("--- BINA ---");
        Transform gMobilya = Grup("--- SINIF MOBILYASI ---");
        Transform gTehlike = Grup("--- TEHLIKE NESNELERI ---");
        Transform gTuzak = Grup("--- TUZAK NESNELER (zararsiz) ---");
        Transform gKoridor = Grup("--- KORIDOR VE MERDIVEN ---");
        Transform gBahce = Grup("--- OKUL BAHCESI ---");
        Transform gBolge = Grup("--- BOLGELER ---");

        // ---------------- Işıklar ve atmosfer ----------------
        AtmosferKur(AtmosferTuru.Gunduz, gIsik, new Vector3(0.5f, y0 + 1.6f, 0f), new Vector3(24f, 12f, 28f));
        Gunes(gIsik, 1.85f, new Color(1f, 0.96f, 0.88f), new Vector3(38f, 65f, 0f));
        Color icRenk = new Color(1f, 0.97f, 0.92f);
        IcIsik("Sinif_Isik_1", new Vector3(-2.2f, y0 + 2.85f, 0f), gIsik, icRenk, 8.5f, 1.35f, true);
        IcIsik("Sinif_Isik_2", new Vector3(2.2f, y0 + 2.85f, 0f), gIsik, icRenk, 8.5f, 1.35f, true);
        IcIsik("Koridor_Isik", new Vector3(KoridorOrta, y0 + 2.85f, 0f), gIsik, icRenk, 8f, 1.15f, true);
        IcIsik("Merdiven_Isik_1", new Vector3(KoridorOrta, y0 + 1.9f, -6.5f), gIsik, icRenk, 7f, 0.95f, true);
        IcIsik("Merdiven_Isik_2", new Vector3(KoridorOrta, 2.5f, -11.5f), gIsik, icRenk, 7f, 0.95f, false);

        OkulBinayiKur(gBina, y0);
        OkulMobilyayiKur(gMobilya, y0);
        Rigidbody dolapRb = OkulTehlikeleriKur(gTehlike, y0);
        OkulTuzaklariKur(gTuzak, y0);
        OkulKoridorVeMerdiveniKur(gKoridor, y0);
        OkulBahceyiKur(gBahce);

        // Görünür yarı saydam güvenli bölgeler (öğretmen masası altı + sağlam masa yanı Hayat Üçgeni)
        GuvenliBolgeGorselliKur("GuvenliBolge_OgretmenMasasiAlti",
            new Vector3(-2.5f, y0 + 0.39f, 2.12f), new Vector3(1.1f, 0.76f, 0.95f), false, gBolge);
        GuvenliBolgeGorselliKur("GuvenliBolge_HayatUcgeni_MasaYani",
            new Vector3(-2.5f, y0 + 0.45f, 3.02f), new Vector3(1.4f, 0.9f, 0.75f), true, gBolge);
        BolgeYap("Koridor_SarsintidaYasak", BolgeTuru.CikisKoridoru,
            new Vector3(KoridorOrta, y0 * 0.5f + 1.5f, -4.5f), new Vector3(2.6f, y0 + 3.2f, 16.5f), gBolge);
        Bolge toplanma = BolgeYap("ToplanmaAlani", BolgeTuru.ToplanmaAlani,
            new Vector3(KoridorOrta, 1.25f, -20.5f), new Vector3(4.6f, 2.5f, 4.6f), gBolge);

        // Oyuncu ve sistemler
        Kurulum k = SistemleriKur(1, new Vector3(1.25f, y0, -3.0f), 0f);
        OyunYoneticisi oyun = k.oyun;
        oyun.hazirlikMesaji = "Hazırlık (1. kat sınıf): Öğretmen masasından L-demir alıp yüksek dolabı duvara sabitle ve tehlikeli eşyaları işaretle!";
        oyun.depremMesaji = "DEPREM! Parlayan güvenli alana (öğretmen masası altı veya yanı) girip ÇÖK-KAPAN-TUTUN (C)!";
        oyun.tahliyeMesaji = "Sarsıntı bitti. Koşmadan koridordan merdivene in, okul bahçesindeki toplanma alanına git.";
        oyun.hazirlikSuresi = 55f;
        oyun.tahliyeSuresi = 75f;
        oyun.toplanmaAlani = toplanma;
        oyun.secilebilirNesneler = secilebilirler.ToArray();

        Gorev gDolapSabitle = GorevEkle(k.sistem, "Yüksek sınıf dolabını L-demirle sabitle", 1, false, 150,
            "Sınıftaki yüksek çelik dolabı L-demirle duvara sabitledin",
            "Sınıflardaki yüksek dolaplar deprem öncesi L-demir ile duvara sabitlenmelidir.");
        oyun.gorevler = new Gorev[] { gDolapSabitle };
        SabitlemeGorevYoneticisi okulSab = SabitlemeYoneticisiKur(k.sistem, gDolapSabitle, 1);
        LDemirIstasyonuKur(new Vector3(-1.95f, y0 + 0.79f, 2.1f), 0f, 1, okulSab, gMobilya);
        SabitlemeYuvasiKur("Sınıf Dolabı", new Vector3(4.42f, y0 + 1.82f, 1.6f), -90f, dolapRb, okulSab, gTehlike);
        GorevPanosuKur("Sinif_Gorev_Panosu", new Vector3(-2.35f, y0 + 1.85f, 3.46f), 0f, gBina, gDolapSabitle);
        oyun.baslangicNoktalari = new Transform[]
        {
            Nokta("Baslangic_1", new Vector3(1.25f, y0, -3.0f), 0f, k.sistem),
            Nokta("Baslangic_2", new Vector3(-3.6f, y0, -2.6f), 30f, k.sistem),
            Nokta("Baslangic_3", new Vector3(3.6f, y0, -0.9f), -40f, k.sistem),
        };
        oyun.soruPaneli = SoruPaneliKur(k.sistem,
            Soru("Toplanma alanındasın. Çantanı sınıfta unuttun. Ne yaparsın?",
                "Öğretmenimin yanından ayrılmam, içeri girmem",
                "Koşup hızlıca alırım",
                "Bir arkadaşımla birlikte gidip alırım", 0,
                "Bina kontrol edilmeden içeri girilmez; artçı sarsıntılar olabilir. Toplanma alanında kal."),
            Soru("Artçı sarsıntı başladı, bahçedesin. Ne yaparsın?",
                "Binaya geri koşarım",
                "Binalardan, ağaçlardan ve direklerden uzakta çöküp başımı korurum",
                "Ağacın altına sığınırım", 1,
                "Açık alanda bina, ağaç, direk ve elektrik tellerinden uzak dur; çök ve başını koru."));
        DepremiBagla(k);
    }

    // =================================================================
    //  Bina: 3 katlı Türkiye okulu (zemin kat + 1. kat oynanabilir + 2. kat)
    // =================================================================
    static void OkulBinayiKur(Transform grup, float y0)
    {
        float y = y0 + Yukseklik * 0.5f;
        float solX = -SinifGenislik * 0.5f - Duvar * 0.5f;        // -4.575
        float sagX = SinifGenislik * 0.5f + Duvar * 0.5f;         //  4.575
        float arkaZ = SinifDerinlik * 0.5f + Duvar * 0.5f;        //  3.575 (tahta duvarı)
        float onZ = -arkaZ;                                       // -3.575
        float disX = KoridorX1 + Duvar * 0.5f;                    //  7.225

        // Zemin kat (kapalı dış gövde + pencereler + beton subasman)
        Kutu("ZeminKat_Govde", new Vector3(1.325f, (y0 - 0.1f) * 0.5f, 0f), new Vector3(11.95f, y0 - 0.1f, 7.3f), "Dis_Cephe_Okul", grup);
        ZeminKatPencereleriKur("ZeminKat_Pencereler", -4.65f, 7.3f, -3.65f, 3.65f, y0, false, grup);

        // 1. kat zeminleri
        zeminler.Add(Kutu("Zemin_Sinif", new Vector3(0f, y0 - 0.05f, 0f), new Vector3(9.3f, 0.1f, 7.3f), "Zemin_Parke", grup));
        zeminler.Add(Kutu("Zemin_Koridor", new Vector3(KoridorOrta, y0 - 0.05f, 0f), new Vector3(2.65f, 0.1f, 7.3f), "Zemin_Karo", grup));

        // Tahta duvarı (+Z): sınıf ve koridor boyunca tek parça
        Kutu("Duvar_Tahta", new Vector3(1.325f, y, arkaZ), new Vector3(11.95f, Yukseklik, Duvar), "Duvar", grup);

        // Arka duvar (-Z): sınıf kısmı (koridor ucu z = -3.5'te merdivene açılır)
        Kutu("Duvar_Arka", new Vector3(0f, y, onZ), new Vector3(9.3f, Yukseklik, Duvar), "Duvar", grup);

        // Sol duvar (pencereli): alt bant, üst bant ve pencere araları
        Kutu("Duvar_Sol_Alt", new Vector3(solX, y0 + 0.45f, 0f), new Vector3(Duvar, 0.9f, 7f), "Duvar", grup);
        Kutu("Duvar_Sol_Ust", new Vector3(solX, y0 + 2.8f, 0f), new Vector3(Duvar, 0.8f, 7f), "Duvar", grup);
        Kutu("Duvar_Sol_Ara_1", new Vector3(solX, y0 + 1.65f, -3.225f), new Vector3(Duvar, 1.5f, 0.55f), "Duvar", grup);
        Kutu("Duvar_Sol_Ara_2", new Vector3(solX, y0 + 1.65f, -1.1f), new Vector3(Duvar, 1.5f, 0.7f), "Duvar", grup);
        Kutu("Duvar_Sol_Ara_3", new Vector3(solX, y0 + 1.65f, 1.1f), new Vector3(Duvar, 1.5f, 0.7f), "Duvar", grup);
        Kutu("Duvar_Sol_Ara_4", new Vector3(solX, y0 + 1.65f, 3.225f), new Vector3(Duvar, 1.5f, 0.55f), "Duvar", grup);

        // Sağ duvar (sınıf ile koridor arası): 1 m genişliğinde sınıf kapısı boşluğu (z: -2.9 .. -1.9)
        Kutu("Duvar_Sag_Arka", new Vector3(sagX, y, -3.2f), new Vector3(Duvar, Yukseklik, 0.6f), "Duvar", grup);
        Kutu("Duvar_Sag_On", new Vector3(sagX, y, 0.8f), new Vector3(Duvar, Yukseklik, 5.4f), "Duvar", grup);
        Kutu("Duvar_Sag_KapiUstu", new Vector3(sagX, y0 + 2.65f, -2.4f), new Vector3(Duvar, 1.1f, 1.0f), "Duvar", grup);

        // Koridorun dış duvarı
        Kutu("Duvar_Koridor_Dis", new Vector3(disX, y, 0f), new Vector3(Duvar, Yukseklik, 7f), "Duvar", grup);

        // Betonarme tavan kirişleri ve kolon çıkıntıları (gerçekçi Türk okulu iç mekanı)
        Susle(Kutu("Tavan_Kiris_1", new Vector3(0f, y0 + Yukseklik - 0.14f, 1.1f), new Vector3(9f, 0.28f, 0.28f), "Tavan", grup));
        Susle(Kutu("Tavan_Kiris_2", new Vector3(0f, y0 + Yukseklik - 0.14f, -1.1f), new Vector3(9f, 0.28f, 0.28f), "Tavan", grup));

        // Süpürgelikler
        Susle(Kutu("Supurgelik_Tahta", new Vector3(0f, y0 + 0.05f, 3.49f), new Vector3(9f, 0.1f, 0.02f), "Duvar_Alt", grup));
        Susle(Kutu("Supurgelik_Arka", new Vector3(0f, y0 + 0.05f, -3.49f), new Vector3(9f, 0.1f, 0.02f), "Duvar_Alt", grup));
        Susle(Kutu("Supurgelik_Sol", new Vector3(-4.49f, y0 + 0.05f, 0f), new Vector3(0.02f, 0.1f, 7f), "Duvar_Alt", grup));

        // Sınıf kapısı: kasa + koridora doğru açık duran kanat
        Kutu("SinifKapisi_Kasa_1", new Vector3(sagX, y0 + 1.05f, -2.87f), new Vector3(0.19f, 2.1f, 0.06f), "Ahsap_Koyu", grup);
        Kutu("SinifKapisi_Kasa_2", new Vector3(sagX, y0 + 1.05f, -1.93f), new Vector3(0.19f, 2.1f, 0.06f), "Ahsap_Koyu", grup);
        Kutu("SinifKapisi_Kasa_Ust", new Vector3(sagX, y0 + 2.07f, -2.4f), new Vector3(0.19f, 0.06f, 1.0f), "Ahsap_Koyu", grup);
        GameObject kanat = Kutu("SinifKapisi_Kanat", new Vector3(5.12f, y0 + 1.02f, -1.88f), new Vector3(0.9f, 2.04f, 0.045f), "Ahsap_Acik", grup);
        GameObject kanatModel = EkModel("SinifKapisi_Model", "Model_OfisKapisi", new Vector3(4.67f, y0, -1.88f), 180f, grup);
        if (kanatModel != null) kanat.GetComponent<Renderer>().enabled = false;
        else Kutu("SinifKapisi_Kol", new Vector3(5.45f, y0 + 1.0f, -1.93f), new Vector3(0.12f, 0.03f, 0.05f), "Metal_Gri", kanat.transform);

        // 1. kat tavanı
        TavanYap("Tavan", new Vector3(1.325f, y0 + Yukseklik, 0f), 11.95f, 7.3f, grup);

        // 2. kat (üst kat + çatı parapeti -> toplam 3 katlı gerçekçi okul binası)
        UstKatlarKur("Okul_UstKat", -4.65f, 7.3f, -3.65f, 3.65f, y0 + Yukseklik + 0.02f, 1, 3.4f, "Dis_Cephe_Okul", false, false, 11, grup);

        // Yazı tahtası
        if (!ModelUygula(Kutu("YaziTahtasi", new Vector3(0.8f, y0 + 1.65f, 3.47f), new Vector3(3.6f, 1.2f, 0.04f), "Tahta_Yesil", grup), "Model_YaziTahtasi", 180f))
        {
            Kutu("YaziTahtasi_Cerceve_Ust", new Vector3(0.8f, y0 + 2.28f, 3.465f), new Vector3(3.7f, 0.06f, 0.06f), "Ahsap_Koyu", grup);
            Kutu("YaziTahtasi_Cerceve_Alt", new Vector3(0.8f, y0 + 1.02f, 3.44f), new Vector3(3.7f, 0.05f, 0.11f), "Ahsap_Koyu", grup);
            Kutu("YaziTahtasi_Silgi", new Vector3(1.9f, y0 + 1.07f, 3.42f), new Vector3(0.14f, 0.04f, 0.06f), "Siyah", grup);
        }

        // Duvar saati ve afişler (süs)
        if (EkModel("DuvarSaati", "Model_DuvarSaati", new Vector3(3.6f, y0 + 2.35f, 3.497f), 180f, grup) == null)
        {
            GameObject saat = Silindir("DuvarSaati", new Vector3(3.6f, y0 + 2.5f, 3.48f), 0.36f, 0.04f, "Beyaz", grup);
            saat.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
        TabloKur("Afis_Arka", new Vector3(-0.6f, y0 + 1.6f, -3.48f), 1.3f, 0.85f, 180f, "Turuncu", grup);
        PrizKur("Sinif_Priz", new Vector3(3.6f, y0 + 0.45f, 3.49f), 0f, grup);
    }

    // =================================================================
    //  Sınıf mobilyası: öğretmen masası, sıralar, sandalyeler
    // =================================================================
    static void OkulMobilyayiKur(Transform grup, float y0)
    {
        // --- Öğretmen masası: SAĞLAM ve sabit. Altına hem +Z tarafından rahatça girilir. ---
        GameObject masa = new GameObject("OgretmenMasasi_Saglam");
        masa.transform.position = new Vector3(-2.5f, y0, 2.1f);
        masa.transform.SetParent(grup, true);
        Parca(masa, "Tabla", new Vector3(0f, 0.765f, 0f), new Vector3(2.0f, 0.05f, 0.95f), "Metal_Gri");
        Parca(masa, "Cekmece_Sol", new Vector3(-0.74f, 0.37f, 0f), new Vector3(0.46f, 0.74f, 0.9f), "Metal_Gri");
        Parca(masa, "Cekmece_Sag", new Vector3(0.74f, 0.37f, 0f), new Vector3(0.46f, 0.74f, 0.9f), "Metal_Gri");
        Parca(masa, "On_Panel", new Vector3(0f, 0.45f, -0.44f), new Vector3(1.02f, 0.58f, 0.03f), "Metal_Gri");
        ModelUygula(masa, "Model_OgretmenMasasi");

        GameObject siraPrefab = OkulSiraPrefabiOlustur();
        GameObject sandalyePrefab = OkulSandalyePrefabiOlustur();

        // Öğretmen sandalyesi (masa altının girişini kapatmasın diye biraz yana çekili)
        GameObject os = (GameObject)PrefabUtility.InstantiatePrefab(sandalyePrefab);
        os.name = "OgretmenSandalyesi";
        os.transform.position = new Vector3(-0.95f, y0, 2.95f);
        os.transform.rotation = Quaternion.Euler(0f, 205f, 0f);
        os.transform.SetParent(grup, true);
        sarsilacaklar.Add(os.GetComponent<Rigidbody>());

        // 3 x 3 öğrenci sırası, her birinin arkasında sandalyesi
        float[] sutunlar = { -2.5f, 0f, 2.5f };
        float[] satirlar = { 0.9f, -0.5f, -1.9f };
        int no = 1;
        for (int s = 0; s < satirlar.Length; s++)
        {
            for (int k = 0; k < sutunlar.Length; k++)
            {
                GameObject sira = (GameObject)PrefabUtility.InstantiatePrefab(siraPrefab);
                sira.name = "OgrenciSirasi_" + no;
                sira.transform.position = new Vector3(sutunlar[k], y0, satirlar[s]);
                sira.transform.SetParent(grup, true);
                sarsilacaklar.Add(sira.GetComponent<Rigidbody>());

                GameObject sandalye = (GameObject)PrefabUtility.InstantiatePrefab(sandalyePrefab);
                sandalye.name = "Sandalye_" + no;
                sandalye.transform.position = new Vector3(sutunlar[k], y0, satirlar[s] - 0.66f);
                sandalye.transform.SetParent(grup, true);
                sarsilacaklar.Add(sandalye.GetComponent<Rigidbody>());
                no++;
            }
        }
    }

    static GameObject OkulSiraPrefabiOlustur()
    {
        GameObject kok = new GameObject("OgrenciSirasi");
        Parca(kok, "Tabla", new Vector3(0f, 0.86f, 0f), new Vector3(0.71f, 0.04f, 0.55f), "Ahsap_Acik");
        Parca(kok, "Goz", new Vector3(0f, 0.77f, 0f), new Vector3(0.64f, 0.14f, 0.46f), "Metal_Koyu");
        Parca(kok, "Ayak_1", new Vector3(-0.33f, 0.35f, -0.24f), new Vector3(0.04f, 0.70f, 0.04f), "Metal_Gri");
        Parca(kok, "Ayak_2", new Vector3(0.33f, 0.35f, -0.24f), new Vector3(0.04f, 0.70f, 0.04f), "Metal_Gri");
        Parca(kok, "Ayak_3", new Vector3(-0.33f, 0.35f, 0.24f), new Vector3(0.04f, 0.70f, 0.04f), "Metal_Gri");
        Parca(kok, "Ayak_4", new Vector3(0.33f, 0.35f, 0.24f), new Vector3(0.04f, 0.70f, 0.04f), "Metal_Gri");
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 14f;
        ModelUygula(kok, "Model_OgrenciSirasi");
        return PrefabOlarakKaydet(kok, "OgrenciSirasi");
    }

    static GameObject OkulSandalyePrefabiOlustur()
    {
        GameObject kok = new GameObject("Sandalye");
        Parca(kok, "Oturak", new Vector3(0f, 0.47f, 0.06f), new Vector3(0.46f, 0.05f, 0.48f), "Mavi");
        Parca(kok, "Arkalik", new Vector3(0f, 0.76f, -0.2f), new Vector3(0.46f, 0.50f, 0.06f), "Mavi");
        Parca(kok, "Ayak_1", new Vector3(-0.265f, 0.22f, -0.31f), new Vector3(0.04f, 0.44f, 0.04f), "Metal_Gri");
        Parca(kok, "Ayak_2", new Vector3(0.265f, 0.22f, -0.31f), new Vector3(0.04f, 0.44f, 0.04f), "Metal_Gri");
        Parca(kok, "Ayak_3", new Vector3(-0.265f, 0.22f, 0.31f), new Vector3(0.04f, 0.44f, 0.04f), "Metal_Gri");
        Parca(kok, "Ayak_4", new Vector3(0.265f, 0.22f, 0.31f), new Vector3(0.04f, 0.44f, 0.04f), "Metal_Gri");
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 5f;
        ModelUygula(kok, "Model_Sandalye");
        return PrefabOlarakKaydet(kok, "Sandalye");
    }

    static GameObject PrefabOlarakKaydet(GameObject kok, string ad)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(kok, "Assets/Prefabs/" + ad + ".prefab");
        Object.DestroyImmediate(kok);
        return prefab;
    }

    // =================================================================
    //  Tehlike nesneleri
    // =================================================================
    static Rigidbody OkulTehlikeleriKur(Transform grup, float y0)
    {
        // 1) Sabitlenmemiş yüksek dolap
        GameObject dolap = new GameObject("Tehlike_SabitlenmemisDolap");
        dolap.transform.position = new Vector3(4.2f, y0, 1.6f);
        dolap.transform.SetParent(grup, true);
        Parca(dolap, "Govde", new Vector3(0f, 0.88f, 0f), new Vector3(0.49f, 1.76f, 1.14f), "Metal_Gri");
        Susle(Parca(dolap, "Kapak_1", new Vector3(-0.28f, 1.0f, -0.27f), new Vector3(0.02f, 1.9f, 0.5f), "Metal_Koyu"));
        Susle(Parca(dolap, "Kapak_2", new Vector3(-0.28f, 1.0f, 0.27f), new Vector3(0.02f, 1.9f, 0.5f), "Metal_Koyu"));
        Susle(Parca(dolap, "Kulp_1", new Vector3(-0.3f, 1.05f, -0.05f), new Vector3(0.02f, 0.16f, 0.02f), "Beyaz"));
        Susle(Parca(dolap, "Kulp_2", new Vector3(-0.3f, 1.05f, 0.05f), new Vector3(0.02f, 0.16f, 0.02f), "Beyaz"));
        Rigidbody dolapRb = Fizik(dolap, 60f, true);
        dolapRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        ModelUygula(dolap, "Model_Dolap", -90f);
        Tehlike(dolap, true, "Sabitlenmemiş yüksek dolap depremde devrilir.");

        // 2) Dolabın üstündeki ağır koliler
        GameObject koli1 = Kutu("Tehlike_DolapUstuKoli_1", new Vector3(4.2f, y0 + 1.94f, 1.335f), new Vector3(0.39f, 0.34f, 0.51f), "Mantar_Pano", grup);
        ModelUygula(koli1, "Model_Koli");
        Fizik(koli1, 9f, true);
        Tehlike(koli1, true, "Yüksekteki ağır eşyalar depremde aşağı düşer.");
        GameObject koli2 = Kutu("Tehlike_DolapUstuKoli_2", new Vector3(4.2f, y0 + 1.94f, 1.865f), new Vector3(0.39f, 0.34f, 0.51f), "Mantar_Pano", grup);
        ModelUygula(koli2, "Model_Koli", 180f);
        Fizik(koli2, 7f, true);
        Tehlike(koli2, true, "Yüksekteki ağır eşyalar depremde aşağı düşer.");

        // 3) Arka duvardaki açık raf ve üstündeki ağır kutular
        Kutu("Raf_Duvar", new Vector3(-2.0f, y0 + 1.9f, -3.28f), new Vector3(1.8f, 0.04f, 0.42f), "Ahsap_Koyu", grup);
        Kutu("Raf_Destek_1", new Vector3(-2.7f, y0 + 1.78f, -3.4f), new Vector3(0.04f, 0.2f, 0.18f), "Metal_Koyu", grup);
        Kutu("Raf_Destek_2", new Vector3(-1.3f, y0 + 1.78f, -3.4f), new Vector3(0.04f, 0.2f, 0.18f), "Metal_Koyu", grup);
        string[] kutuRenk = { "Kirmizi", "Sari", "Yesil" };
        for (int i = 0; i < 3; i++)
        {
            GameObject k = Kutu("Tehlike_RaftakiAgirKutu_" + (i + 1),
                new Vector3(-2.57f + i * 0.57f, y0 + 2.095f, -3.28f), new Vector3(0.51f, 0.34f, 0.39f), kutuRenk[i], grup);
            ModelUygula(k, "Model_Koli", i == 1 ? -90f : 90f);
            Fizik(k, 8f, true);
            Tehlike(k, true, "Açık raftaki ağır kutular başa düşebilir.");
        }

        // 4) PVC pencereler + cam (seçilebilir tehlike)
        float[] pencereZ = { -2.2f, 0f, 2.2f };
        float px = -SinifGenislik * 0.5f - Duvar * 0.5f;
        for (int i = 0; i < pencereZ.Length; i++)
        {
            float z = pencereZ[i];
            string ad = "Pencere_" + (i + 1);
            PencereCerceveKur(ad + "_Dograma", new Vector3(px, y0 + 1.65f, z), 1.5f, 1.5f, true, grup);
            KaloriferPetegiKur("Sinif_Petek_" + (i + 1), new Vector3(-4.44f, y0 + 0.44f, z), 1.15f, -90f, grup);
            GameObject cam = Kutu("Tehlike_" + ad + "_Cam", new Vector3(px, y0 + 1.65f, z), new Vector3(0.03f, 1.38f, 1.38f), "Cam", grup);
            Tehlike(cam, true, "Camlar kırılabilir; pencerelerden uzak dur.");
        }

        // 5) Tavandan sarkan lambalar
        float[,] lambaYer = { { -2.2f, 1.4f }, { 2.2f, 1.4f }, { -2.2f, -1.4f }, { 2.2f, -1.4f } };
        for (int i = 0; i < 4; i++)
        {
            float lx = lambaYer[i, 0];
            float lz = lambaYer[i, 1];
            Kutu("Lamba_Aski_" + (i + 1) + "a", new Vector3(lx - 0.45f, y0 + 3.04f, lz), new Vector3(0.015f, 0.32f, 0.015f), "Metal_Koyu", grup);
            Kutu("Lamba_Aski_" + (i + 1) + "b", new Vector3(lx + 0.45f, y0 + 3.04f, lz), new Vector3(0.015f, 0.32f, 0.015f), "Metal_Koyu", grup);
            GameObject lamba = Kutu("Tehlike_TavanLambasi_" + (i + 1), new Vector3(lx, y0 + 2.84f, lz), new Vector3(1.2f, 0.07f, 0.22f), "Beyaz", grup);
            Fizik(lamba, 4f, false);
            ModelUygula(lamba, "Model_TavanLambasi", 0f, true);
            Tehlike(lamba, true, "Asılı lambalar depremde düşebilir.");
        }

        // 6) Tavana asılı projeksiyon cihazı
        GameObject projeksiyonAski = Kutu("Projeksiyon_Aski", new Vector3(0.8f, y0 + 3.0f, 0.9f), new Vector3(0.04f, 0.4f, 0.04f), "Metal_Koyu", grup);
        GameObject projeksiyon = Kutu("Tehlike_Projeksiyon", new Vector3(0.8f, y0 + 2.66f, 0.9f), new Vector3(0.36f, 0.14f, 0.3f), "Siyah", grup);
        Fizik(projeksiyon, 5f, false);
        if (ModelUygula(projeksiyon, "Model_Projeksiyon")) Object.DestroyImmediate(projeksiyonAski);
        Tehlike(projeksiyon, true, "Tavana asılı ağır cihazlar düşebilir.");
        return dolapRb;
    }

    // =================================================================
    //  Tuzak nesneler
    // =================================================================
    static void OkulTuzaklariKur(Transform grup, float y0)
    {
        GameObject kitaplik = new GameObject("Tuzak_SabitlenmisKitaplik");
        kitaplik.transform.position = new Vector3(3.2f, y0, -3.2f);
        kitaplik.transform.SetParent(grup, true);
        Parca(kitaplik, "Govde", new Vector3(0f, 0.51f, 0f), new Vector3(1.37f, 1.02f, 0.58f), "Ahsap_Acik");
        Susle(Parca(kitaplik, "Duvar_Baglantisi_1", new Vector3(-0.6f, 1.13f, -0.17f), new Vector3(0.1f, 0.06f, 0.1f), "Metal_Koyu"));
        Susle(Parca(kitaplik, "Duvar_Baglantisi_2", new Vector3(0.6f, 1.13f, -0.17f), new Vector3(0.1f, 0.06f, 0.1f), "Metal_Koyu"));
        string[] kitapRenk = { "Kirmizi", "Mavi", "Sari", "Yesil", "Turuncu", "Mavi", "Kirmizi" };
        for (int i = 0; i < kitapRenk.Length; i++)
            Susle(Parca(kitaplik, "Kitap_" + (i + 1), new Vector3(-0.42f + i * 0.07f, 1.22f, 0.02f), new Vector3(0.05f, 0.24f, 0.17f), kitapRenk[i]));
        ModelUygula(kitaplik, "Model_AlcakKitaplik");
        Tehlike(kitaplik, false, "Bu kitaplık alçak ve duvara sabitlenmiş; tehlikeli değil.");

        GameObject canta = new GameObject("Tuzak_SirtCantasi");
        canta.transform.position = new Vector3(-1.75f, y0, -0.65f);
        canta.transform.SetParent(grup, true);
        Parca(canta, "Govde", new Vector3(0f, 0.21f, 0f), new Vector3(0.3f, 0.42f, 0.2f), "Lacivert_Kumas");
        Susle(Parca(canta, "Cep", new Vector3(0f, 0.15f, -0.11f), new Vector3(0.22f, 0.18f, 0.04f), "Turuncu"));
        ModelUygula(canta, "Model_SirtCantasi");
        Tehlike(canta, false, "Yerdeki çanta kimseye zarar vermez.");

        GameObject cop = Silindir("Tuzak_CopKutusu", new Vector3(4.15f, y0 + 0.21f, -1.35f), 0.32f, 0.42f, "Metal_Koyu", grup);
        ModelUygula(cop, "Model_CopKutusu", -90f, true);
        Tehlike(cop, false, "Hafif ve yerde duran çöp kutusu tehlikeli değil.");

        GameObject bitki = new GameObject("Tuzak_SaksiBitkisi");
        bitki.transform.position = new Vector3(-4.05f, y0, 3.0f);
        bitki.transform.SetParent(grup, true);
        GameObject saksi = Silindir("Saksi", Vector3.zero, 0.36f, 0.36f, "Turuncu", bitki.transform);
        saksi.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        GameObject yaprak = Kure("Yapraklar", Vector3.zero, 0.6f, "Agac_Yaprak", bitki.transform);
        yaprak.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        Susle(yaprak);
        ModelUygula(bitki, "Model_Saksi");
        Tehlike(bitki, false, "Yerde duran saksı devrilse de zarar vermez.");
    }

    // =================================================================
    //  1. Kat Koridoru ve Zemin Kata İnen Okul Merdiveni
    // =================================================================
    static void OkulKoridorVeMerdiveniKur(Transform grup, float y0)
    {
        // Dış duvar boyunca öğrenci dolapları
        if (ModelBul("Model_OkulDolabi") != null)
        {
            for (int i = 0; i < 2; i++)
                ModelUygula(Kutu("Koridor_Dolabi_" + (i + 1), new Vector3(6.96f, y0 + 1.0f, 1.25f + i * 1.5f), new Vector3(0.36f, 2.0f, 1.49f), "Mavi", grup), "Model_OkulDolabi", -90f);
        }

        // Duyuru panosu
        Kutu("DuyuruPanosu", new Vector3(7.14f, y0 + 1.6f, -0.9f), new Vector3(0.02f, 0.9f, 1.4f), "Mantar_Pano", grup);
        Susle(Kutu("DuyuruPanosu_Kagit_1", new Vector3(7.125f, y0 + 1.7f, -1.2f), new Vector3(0.01f, 0.3f, 0.22f), "Beyaz", grup));
        Susle(Kutu("DuyuruPanosu_Kagit_2", new Vector3(7.125f, y0 + 1.55f, -0.7f), new Vector3(0.01f, 0.3f, 0.22f), "Sari", grup));

        // Yangın söndürücü (duvarda süs) + alarm
        EkModel("YanginSondurucu", "Model_YanginSondurucu", new Vector3(7.02f, y0 + 0.7f, -2.6f), 0f, grup);
        Susle(Kutu("YanginSondurucu_Levha", new Vector3(7.14f, y0 + 1.75f, -2.6f), new Vector3(0.01f, 0.25f, 0.25f), "Kirmizi", grup));
        EkModel("YanginAlarmi", "Model_YanginAlarmi", new Vector3(7.148f, y0 + 1.3f, -2.1f), -90f, grup);

        // Koridor sınıf tabelaları (9-A bizim sınıf, 9-B komşu kapalı sınıf kapısı)
        Yazi("Sinif_Tabela_9A", "9 - A", new Vector3(4.66f, y0 + 2.28f, -2.4f), -90f, 0.009f, Color.white, grup);
        Susle(Kutu("Komsu_Sinif_Kapi_9B", new Vector3(4.64f, y0 + 1.05f, 2.2f), new Vector3(0.06f, 2.1f, 0.95f), "Ahsap_Koyu", grup));
        Yazi("Sinif_Tabela_9B", "9 - B", new Vector3(4.66f, y0 + 2.28f, 2.2f), -90f, 0.009f, Color.white, grup);

        // Koridor sonu acil çıkış levhası (merdiven başına bakar)
        EkModel("Kat_CikisLevhasi", "Model_AcilLamba", new Vector3(KoridorOrta, y0 + 2.55f, -3.55f), 0f, grup);

        // ---------------- Okul Merdiven Kovası (z = -3.65 .. -13.0) ----------------
        // Rampa: z = -3.65 (y = 3.4) -> z = -11.05 (y = 0)  (yatay 7.4 m, açı ~24.7°)
        float run = 7.4f;
        float uzunluk = Mathf.Sqrt(run * run + y0 * y0);
        float aci = -Mathf.Atan2(y0, run) * Mathf.Rad2Deg;   // -Z yönüne doğru iner
        GameObject rampa = EgikKutu("Okul_Merdiven_Rampa", new Vector3(KoridorOrta, y0 * 0.5f - 0.1f, -3.65f - run * 0.5f),
            new Vector3(2.45f, 0.2f, uzunluk), new Vector3(aci, 0f, 0f), "Beton", grup);
        zeminler.Add(rampa);

        // Görsel beton basamaklar (16 basamak)
        for (int i = 0; i < 16; i++)
        {
            float t = (i + 0.5f) / 16f;
            float bz = -3.65f - t * run;
            float by = y0 * (1f - t);
            Susle(Kutu("Okul_Basamak_" + (i + 1), new Vector3(KoridorOrta, by - 0.04f, bz), new Vector3(2.42f, 0.16f, run / 16f + 0.04f), "Mermer", grup));
        }

        // Merdiven korkulukları (iki yanda)
        Susle(EgikKutu("Okul_Korkuluk_Sol", new Vector3(4.78f, y0 * 0.5f + 0.92f, -3.65f - run * 0.5f), new Vector3(0.05f, 0.05f, uzunluk), new Vector3(aci, 0f, 0f), "Metal_Koyu", grup));
        Susle(EgikKutu("Okul_Korkuluk_Sag", new Vector3(7.02f, y0 * 0.5f + 0.92f, -3.65f - run * 0.5f), new Vector3(0.05f, 0.05f, uzunluk), new Vector3(aci, 0f, 0f), "Metal_Koyu", grup));

        // Zemin kat giriş holü (z = -11.05 .. -13.05)
        zeminler.Add(Kutu("Okul_Giris_Holu", new Vector3(KoridorOrta, -0.05f, -12.05f), new Vector3(2.65f, 0.1f, 2.2f), "Zemin_Karo", grup));

        // Merdiven kovası yan duvarları ve çatısı
        float ustY = y0 + Yukseklik + 0.05f;
        DuvarZ("Merdiven_Duvar_Bati", -13.15f, -3.575f, 4.575f, 0f, ustY, "Dis_Cephe_Okul", grup);
        DuvarZ("Merdiven_Duvar_Dogu", -13.15f, -3.575f, 7.225f, 0f, ustY, "Dis_Cephe_Okul", grup);
        TavanYap("Merdiven_Tavan", new Vector3(KoridorOrta, ustY, -8.35f), 2.8f, 9.6f, grup);
        Susle(Kutu("Merdiven_Cati", new Vector3(KoridorOrta, ustY + 0.15f, -8.35f), new Vector3(2.9f, 0.3f, 9.75f), "Beton", grup));

        // Okul zemin kat çıkış duvarı (z = -13.075, kapı boşluğu x: 5.2 .. 6.6, y: 0 .. 2.2)
        DuvarX("Okul_Cikis_Sol", 4.5f, 5.2f, -13.075f, 0f, ustY, "Dis_Cephe_Okul", grup);
        DuvarX("Okul_Cikis_Sag", 6.6f, 7.3f, -13.075f, 0f, ustY, "Dis_Cephe_Okul", grup);
        DuvarX("Okul_Cikis_Ust", 5.2f, 6.6f, -13.075f, 2.2f, ustY, "Dis_Cephe_Okul", grup);

        // Bahçeye açık çift kanat okul giriş kapısı + acil çıkış lambası + giriş saçağı + tabela
        Kutu("CikisKapisi_Kanat_Sol", new Vector3(5.22f, 1.08f, -13.45f), new Vector3(0.05f, 2.16f, 0.7f), "Metal_Koyu", grup);
        Kutu("CikisKapisi_Kanat_Sag", new Vector3(6.58f, 1.08f, -13.45f), new Vector3(0.05f, 2.16f, 0.7f), "Metal_Koyu", grup);
        EkModel("CikisLevhasi", "Model_AcilLamba", new Vector3(KoridorOrta, 2.34f, -12.97f), 0f, grup);
        Susle(Kutu("Okul_Giris_Sacak", new Vector3(KoridorOrta, 2.55f, -13.65f), new Vector3(3.0f, 0.16f, 1.2f), "Beton", grup));
        Susle(Kutu("Okul_Tabela_Arka", new Vector3(KoridorOrta, 3.05f, -13.18f), new Vector3(2.5f, 0.45f, 0.05f), "Kirmizi", grup));
        Yazi("Okul_Tabela_Yazi", "CUMHURİYET ANADOLU LİSESİ", new Vector3(KoridorOrta, 3.05f, -13.22f), 180f, 0.013f, Color.white, grup);
    }

    // =================================================================
    //  Okul Bahçesi, Çevre Duvarı ve Komşu Türk Apartmanları
    // =================================================================
    static void OkulBahceyiKur(Transform grup)
    {
        // Bahçe zemini (asfalt/beton okul bahçesi + çim kenar şeritleri)
        zeminler.Add(Kutu("Zemin_Bahce_Cim", new Vector3(2f, -0.07f, -15f), new Vector3(56f, 0.1f, 54f), "Cim", grup));
        zeminler.Add(Kutu("Okul_Bahce_Asfalt", new Vector3(3.5f, -0.01f, -19.5f), new Vector3(24f, 0.04f, 19f), "Asfalt", grup));
        zeminler.Add(Kutu("Bahce_Yolu", new Vector3(KoridorOrta, 0.012f, -16.5f), new Vector3(2.4f, 0.02f, 7f), "Yol_Tasi", grup));

        // Toplanma alanı (binadan güvenli açıklıkta)
        ToplanmaAlaniGorseli(new Vector3(KoridorOrta, 0.015f, -20.5f), 4.6f, 180f, grup);

        // Okul bahçe duvarı ve demir korkuluklar
        OkulBahceDuvariKur(-9.5f, 16.5f, -29.5f, 7.5f, grup);

        // Ağaçlar (bahçe çevresinde, pencerelerden yaprakları görünecek şekilde)
        float[,] agac = { { -7.5f, -2f }, { -7.8f, 3.5f }, { -6.5f, -14f }, { -6.5f, -25f }, { 13.5f, -14f }, { 13.5f, -24f }, { 0.5f, -26.5f }, { 13.5f, -2f } };
        for (int i = 0; i < agac.GetLength(0); i++)
            Agac("Agac_" + (i + 1), new Vector3(agac[i, 0], 0f, agac[i, 1]), grup);

        // Bahçe bankları ve bayrak direği
        Kutu("Bank_Oturak", new Vector3(11.5f, 0.45f, -17.5f), new Vector3(0.5f, 0.06f, 1.6f), "Ahsap_Acik", grup);
        Kutu("Bank_Ayak_1", new Vector3(11.5f, 0.21f, -18.1f), new Vector3(0.44f, 0.42f, 0.06f), "Metal_Koyu", grup);
        Kutu("Bank_Ayak_2", new Vector3(11.5f, 0.21f, -16.9f), new Vector3(0.44f, 0.42f, 0.06f), "Metal_Koyu", grup);
        Silindir("BayrakDiregi", new Vector3(10.2f, 3.5f, -14.5f), 0.09f, 7f, "Metal_Gri", grup);
        Susle(Kutu("Bayrak", new Vector3(10.9f, 6.45f, -14.5f), new Vector3(1.3f, 0.85f, 0.02f), "Kirmizi", grup));

        // Çevredeki gerçekçi çok katlı Türkiye apartmanları (bahçe duvarının arkasında)
        DisApartmanKur("Cevre_Apartman_1", new Vector3(-18.5f, 0f, -4f), 11f, 9f, 5, "Dis_Cephe_Krem", 90f, false, 101, grup);
        DisApartmanKur("Cevre_Apartman_2", new Vector3(-18.5f, 0f, -20f), 12f, 9f, 4, "Dis_Cephe_Gri", 90f, false, 102, grup);
        DisApartmanKur("Cevre_Apartman_3", new Vector3(4f, 0f, -38f), 14f, 9f, 5, "Dis_Cephe", 0f, false, 103, grup);
        DisApartmanKur("Cevre_Apartman_4", new Vector3(24.5f, 0f, -16f), 11f, 9f, 5, "Dis_Cephe_Krem", -90f, false, 104, grup);
    }
}
