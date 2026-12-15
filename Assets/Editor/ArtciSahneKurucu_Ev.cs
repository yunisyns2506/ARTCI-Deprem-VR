// =====================================================================
//  ARTÇI — Level 2: EV (5 KATLI TÜRKİYE APARTMANI — GENİŞ 2+1 DAİRE)
//  Tam kapsamlı eğitim akışı (referans videolar + deprem sonrası):
//   1) Hazırlık: yüksek mobilyaları L-demirle sabitle (2), afet çantasını
//      hazırla (5 eşya), güvenli Hayat Üçgeni alanlarını tanı
//   2) Deprem (6.8): sabitlenmemiş dolaplar devrilir -> Hayat Üçgeni / masa altı
//   3) Tahliye: ocağı kapat, söndürücüyle yangını söndür, sigorta şalterini
//      indir -> merdivenden (asansör YOK!) in, mahalle parkı -> 2 soru
// =====================================================================

using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ArtciSahneKurucu
{
    const float EvKat = 3.0f;         // 1. kat daire taban yüksekliği
    const float EvYukseklik = 2.9f;   // ferah daire içi tavan yüksekliği
    const float EvDuvar = 0.15f;

    // ---------------- Duvar ve mobilya yardımcıları (diğer sahnelerde de kullanılır) ----------------
    static GameObject DuvarX(string ad, float x0, float x1, float z, float y0, float y1, string m, Transform g)
    {
        return Kutu(ad, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z), new Vector3(x1 - x0, y1 - y0, EvDuvar), m, g);
    }

    static GameObject DuvarZ(string ad, float z0, float z1, float x, float y0, float y1, string m, Transform g)
    {
        return Kutu(ad, new Vector3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(EvDuvar, y1 - y0, z1 - z0), m, g);
    }

    static void TavanYap(string ad, Vector3 merkez, float genislik, float derinlik, Transform g)
    {
        GameObject tavan = GameObject.CreatePrimitive(PrimitiveType.Plane);
        tavan.name = ad;
        tavan.transform.position = merkez;
        tavan.transform.rotation = Quaternion.Euler(180f, 0f, 0f);
        tavan.transform.localScale = new Vector3(genislik / 10f, 1f, derinlik / 10f);
        Renderer r = tavan.GetComponent<Renderer>();
        r.sharedMaterial = mat["Tavan"];
        r.shadowCastingMode = ShadowCastingMode.TwoSided;
        ColliderKaldir(tavan);
        tavan.transform.SetParent(g, true);
    }

    static GameObject BasitSandalye(string ad, Vector3 konum, float yAci, string renk, Transform g)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(g, true);
        Parca(kok, "Oturak", new Vector3(0f, 0.40f, 0.04f), new Vector3(0.42f, 0.13f, 0.48f), renk);
        Parca(kok, "Arkalik", new Vector3(0f, 0.72f, -0.2f), new Vector3(0.42f, 0.5f, 0.12f), renk);
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -0.17f : 0.17f;
            float z = (i < 2) ? -0.22f : 0.24f;
            Parca(kok, "Ayak_" + (i + 1), new Vector3(x, 0.17f, z), new Vector3(0.05f, 0.34f, 0.05f), "Ahsap_Koyu");
        }
        ModelUygula(kok, "Model_EvSandalyesi");
        Fizik(kok, 5f, true);
        return kok;
    }

    static GameObject SaglamMasa(string ad, Vector3 konum, float genislik, float derinlik, string renk, Transform g)
    {
        return SaglamMasa(ad, konum, genislik, derinlik, renk, g, null);
    }

    static GameObject SaglamMasa(string ad, Vector3 konum, float genislik, float derinlik, string renk, Transform g, string modelAdi)
    {
        GameObject masa = new GameObject(ad);
        masa.transform.position = konum;
        masa.transform.SetParent(g, true);
        float yx = genislik * 0.5f - 0.06f;
        float yz = derinlik * 0.5f - 0.06f;
        Parca(masa, "Tabla", new Vector3(0f, 0.765f, 0f), new Vector3(genislik, 0.05f, derinlik), renk);
        Parca(masa, "Ayak_1", new Vector3(-yx, 0.365f, -yz), new Vector3(0.08f, 0.73f, 0.08f), renk);
        Parca(masa, "Ayak_2", new Vector3(yx, 0.365f, -yz), new Vector3(0.08f, 0.73f, 0.08f), renk);
        Parca(masa, "Ayak_3", new Vector3(-yx, 0.365f, yz), new Vector3(0.08f, 0.73f, 0.08f), renk);
        Parca(masa, "Ayak_4", new Vector3(yx, 0.365f, yz), new Vector3(0.08f, 0.73f, 0.08f), renk);
        if (modelAdi != null) ModelUygula(masa, modelAdi);
        return masa;
    }

    static GameObject CamKiriklari(string ad, Vector3 merkez, Vector3 boyut, int adet, int tohum, Transform g)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.SetParent(g, true);
        System.Random r = new System.Random(tohum);
        for (int i = 0; i < adet; i++)
        {
            float x = merkez.x + ((float)r.NextDouble() - 0.5f) * boyut.x;
            float z = merkez.z + ((float)r.NextDouble() - 0.5f) * boyut.z;
            float s = 0.05f + (float)r.NextDouble() * 0.12f;
            GameObject p = Kutu("Kirik_" + i, new Vector3(x, merkez.y + 0.006f, z), new Vector3(s, 0.006f, s * 0.6f), "Cam_Kirigi", kok.transform);
            p.transform.rotation = Quaternion.Euler(0f, (float)r.NextDouble() * 180f, 0f);
            ColliderKaldir(p);
        }
        return kok;
    }

    // =================================================================
    static void EvSahnesiniKur()
    {
        float y0 = EvKat;
        float H = EvYukseklik;
        float y1 = y0 + H;

        Transform gIsik = Grup("--- ISIKLAR ---");
        Transform gBina = Grup("--- APARTMAN VE 2+1 DAIRE ---");
        Transform gAntre = Grup("--- ANTRE VE ISTASYONLAR ---");
        Transform gSalon = Grup("--- SALON ---");
        Transform gMutfak = Grup("--- MUTFAK ---");
        Transform gYatak = Grup("--- YATAK ODASI ---");
        Transform gMerdiven = Grup("--- APARTMAN MERDIVENI ---");
        Transform gDis = Grup("--- SOKAK VE PARK ---");
        Transform gBolge = Grup("--- BOLGELER ---");

        // ---------------- Işıklar ve akşamüstü atmosferi ----------------
        AtmosferKur(AtmosferTuru.Aksam, gIsik, new Vector3(0f, y0 + 1.5f, 0f), new Vector3(26f, 12f, 26f));
        Gunes(gIsik, 1.45f, new Color(1f, 0.72f, 0.48f), new Vector3(20f, 145f, 0f));
        Color icRenk = new Color(1f, 0.93f, 0.80f);
        Light holIsik = IcIsik("Antre_Isik", new Vector3(0f, y0 + 2.65f, 0f), gIsik, icRenk, 9f, 1.35f, true);
        Light salonIsik1 = IcIsik("Salon_Isik_1", new Vector3(-4.5f, y0 + 2.65f, 1.8f), gIsik, icRenk, 9f, 1.35f, true);
        Light salonIsik2 = IcIsik("Salon_Isik_2", new Vector3(-4.5f, y0 + 2.65f, -2.2f), gIsik, icRenk, 8f, 1.15f, true);
        Light mutfakIsik = IcIsik("Mutfak_Isik", new Vector3(4.5f, y0 + 2.65f, 2.8f), gIsik, new Color(1f, 0.96f, 0.88f), 7.5f, 1.25f, true);
        Light yatakIsik = IcIsik("YatakOdasi_Isik", new Vector3(4.5f, y0 + 2.65f, -2.2f), gIsik, icRenk, 7.5f, 1.15f, true);
        IcIsik("Sahanlik_Isik", new Vector3(0f, y0 + 2.55f, -6.6f), gIsik, new Color(1f, 0.95f, 0.85f), 7f, 1.0f, true);
        IcIsik("Merdiven_Alt_Isik", new Vector3(1.1f, 2.3f, -14.5f), gIsik, new Color(1f, 0.95f, 0.85f), 7f, 1.0f, false);

        // ---------------- 5 Katlı Apartman Gövdesi (14m x 10m 2+1 Daire) ----------------
        Kutu("ZeminKat_Govde", new Vector3(0f, (y0 - 0.1f) * 0.5f, 0f), new Vector3(14.3f, y0 - 0.1f, 10.3f), "Dis_Cephe_Krem", gBina);
        ZeminKatPencereleriKur("ZeminKat_Pencereler", -7.15f, 7.15f, -5.15f, 5.15f, y0, false, gBina);

        // 1. kat zeminleri: parke (salon, antre, yatak odası) + fayans (mutfak, giriş önü)
        zeminler.Add(Kutu("Zemin_Ev", new Vector3(0f, y0 - 0.05f, 0f), new Vector3(14.3f, 0.1f, 10.3f), "Zemin_Parke", gBina));
        Susle(Kutu("Zemin_Mutfak", new Vector3(4.5f, y0 + 0.002f, 2.75f), new Vector3(5.0f, 0.004f, 4.5f), "Zemin_Fayans", gBina));
        Susle(Kutu("Zemin_AntreGiris", new Vector3(0f, y0 + 0.002f, -3.5f), new Vector3(3.9f, 0.004f, 3.0f), "Zemin_Karo", gBina));

        // Kuzey dış duvarı (z = +5.075): salonda geniş pencere (-5.8 .. -3.2)
        DuvarX("Duvar_Kuzey_1", -7.15f, -5.8f, 5.075f, y0, y1, "Duvar_Ev", gBina);
        DuvarX("Duvar_Kuzey_PencAlt", -5.8f, -3.2f, 5.075f, y0, y0 + 0.75f, "Duvar_Ev", gBina);
        DuvarX("Duvar_Kuzey_PencUst", -5.8f, -3.2f, 5.075f, y0 + 2.45f, y1, "Duvar_Ev", gBina);
        DuvarX("Duvar_Kuzey_2", -3.2f, 2.0f, 5.075f, y0, y1, "Duvar_Ev", gBina);
        DuvarX("Duvar_Kuzey_Mutfak", 2.0f, 7.15f, 5.075f, y0, y1, "Duvar_Mutfak", gBina);
        PencereCerceveKur("Salon_Pencere_Kuzey", new Vector3(-4.5f, y0 + 1.6f, 5.075f), 2.6f, 1.7f, false, gBina);
        GameObject pencereCam = Kutu("Pencere_Cam_Kuzey", new Vector3(-4.5f, y0 + 1.6f, 5.075f), new Vector3(2.48f, 1.58f, 0.03f), "Cam", gBina);
        PerdeKur("Perde_Salon_Kuzey", new Vector3(-4.5f, y0 + 1.6f, 4.98f), 2.6f, 1.7f, 0f, "Perde_Krem", gSalon);
        KaloriferPetegiKur("Petek_Salon_Kuzey", new Vector3(-4.5f, y0 + 0.36f, 4.94f), 1.8f, 0f, gSalon);

        // Güney dış duvarı (z = -5.075): daire giriş kapısı (x: -0.5 .. +0.5)
        DuvarX("Duvar_Guney_1", -7.15f, -0.5f, -5.075f, y0, y1, "Duvar_Ev", gBina);
        DuvarX("Duvar_Guney_KapiUst", -0.5f, 0.5f, -5.075f, y0 + 2.1f, y1, "Duvar_Ev", gBina);
        DuvarX("Duvar_Guney_2", 0.5f, 7.15f, -5.075f, y0, y1, "Duvar_Ev", gBina);
        KapiKur("Giris_Kapisi", new Vector3(0f, y0, -5.075f), -1f, -90f, gBina);

        // Batı dış duvarı (x = -7.075): salonda ikinci geniş pencere (z: -3.2 .. -0.8)
        DuvarZ("Duvar_Bati_1", -5.15f, -3.2f, -7.075f, y0, y1, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Bati_PencAlt", -3.2f, -0.8f, -7.075f, y0, y0 + 0.75f, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Bati_PencUst", -3.2f, -0.8f, -7.075f, y0 + 2.45f, y1, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Bati_2", -0.8f, 5.15f, -7.075f, y0, y1, "Duvar_Ev", gBina);
        PencereCerceveKur("Salon_Pencere_Bati", new Vector3(-7.075f, y0 + 1.6f, -2.0f), 2.4f, 1.7f, true, gBina);
        Susle(Kutu("Pencere_Cam_Bati", new Vector3(-7.075f, y0 + 1.6f, -2.0f), new Vector3(0.03f, 1.58f, 2.28f), "Cam", gBina));
        PerdeKur("Perde_Salon_Bati", new Vector3(-6.98f, y0 + 1.6f, -2.0f), 2.4f, 1.7f, -90f, "Perde_Krem", gSalon);
        KaloriferPetegiKur("Petek_Salon_Bati", new Vector3(-6.94f, y0 + 0.36f, -2.0f), 1.6f, -90f, gSalon);

        // Doğu dış duvarı (x = +7.075): yatak odası ve mutfak pencereleri
        DuvarZ("Duvar_Dogu_1", -5.15f, -3.3f, 7.075f, y0, y1, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Dogu_YPencAlt", -3.3f, -1.5f, 7.075f, y0, y0 + 0.85f, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Dogu_YPencUst", -3.3f, -1.5f, 7.075f, y0 + 2.35f, y1, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Dogu_2", -1.5f, 1.8f, 7.075f, y0, y1, "Duvar_Ev", gBina);
        DuvarZ("Duvar_Dogu_MPencAlt", 1.8f, 3.4f, 7.075f, y0, y0 + 1.0f, "Duvar_Mutfak", gBina);
        DuvarZ("Duvar_Dogu_MPencUst", 1.8f, 3.4f, 7.075f, y0 + 2.3f, y1, "Duvar_Mutfak", gBina);
        DuvarZ("Duvar_Dogu_3", 3.4f, 5.15f, 7.075f, y0, y1, "Duvar_Mutfak", gBina);
        PencereCerceveKur("Yatak_Pencere", new Vector3(7.075f, y0 + 1.6f, -2.4f), 1.8f, 1.5f, true, gBina);
        Susle(Kutu("Yatak_Pencere_Cam", new Vector3(7.075f, y0 + 1.6f, -2.4f), new Vector3(0.03f, 1.38f, 1.68f), "Cam", gBina));
        PerdeKur("Perde_Yatak", new Vector3(6.98f, y0 + 1.6f, -2.4f), 1.8f, 1.5f, 90f, "Perde_Bordo", gYatak);
        KaloriferPetegiKur("Petek_Yatak", new Vector3(6.94f, y0 + 0.40f, -2.4f), 1.3f, 90f, gYatak);
        PencereCerceveKur("Mutfak_Pencere", new Vector3(7.075f, y0 + 1.65f, 2.6f), 1.6f, 1.3f, true, gBina);
        Susle(Kutu("Mutfak_Pencere_Cam", new Vector3(7.075f, y0 + 1.65f, 2.6f), new Vector3(0.03f, 1.18f, 1.48f), "Cam", gBina));
        KaloriferPetegiKur("Petek_Mutfak", new Vector3(6.94f, y0 + 0.45f, 2.6f), 1.1f, 90f, gMutfak);

        // İç bölme duvarları:
        // 1) Salon | Antre (x = -2.0; geniş 2.0 m geçit z: -1.8 .. +0.2)
        DuvarZ("IcDuvar_Salon_1", -5.0f, -1.8f, -2.0f, y0, y1, "Duvar_Ev", gBina);
        DuvarZ("IcDuvar_Salon_Ust", -1.8f, 0.2f, -2.0f, y0 + 2.3f, y1, "Duvar_Ev", gBina);
        DuvarZ("IcDuvar_Salon_2", 0.2f, 5.0f, -2.0f, y0, y1, "Duvar_Ev", gBina);
        KapiGecitKasaKur("Gecit_Salon", new Vector3(-2.0f, y0, -0.8f), 2.0f, 2.3f, true, gBina);

        // 2) Antre | Yatak Odası & Mutfak (x = +2.0; Yatak geçidi -2.9..-1.5, Mutfak geçidi +1.6..+3.0)
        DuvarZ("IcDuvar_Sag_1", -5.0f, -2.9f, 2.0f, y0, y1, "Duvar_Ev", gBina);
        DuvarZ("IcDuvar_Yatak_Ust", -2.9f, -1.5f, 2.0f, y0 + 2.2f, y1, "Duvar_Ev", gBina);
        DuvarZ("IcDuvar_Sag_2", -1.5f, 1.6f, 2.0f, y0, y1, "Duvar_Ev", gBina);
        DuvarZ("IcDuvar_Mutfak_Ust", 1.6f, 3.0f, 2.0f, y0 + 2.2f, y1, "Duvar_Ev", gBina);
        DuvarZ("IcDuvar_Sag_3", 3.0f, 5.0f, 2.0f, y0, y1, "Duvar_Ev", gBina);
        KapiGecitKasaKur("Gecit_YatakOdasi", new Vector3(2.0f, y0, -2.2f), 1.4f, 2.2f, true, gBina);
        KapiGecitKasaKur("Gecit_Mutfak", new Vector3(2.0f, y0, 2.3f), 1.4f, 2.2f, true, gBina);

        // 3) Yatak Odası | Mutfak (z = +0.5, x: 2.0 .. 7.0)
        DuvarX("IcDuvar_Mutfak_Yatak", 2.0f, 7.0f, 0.5f, y0, y1, "Duvar_Ev", gBina);

        // Tavan + üst katlar (2., 3., 4. kat -> 5 katlı Türk apartmanı)
        TavanYap("Tavan", new Vector3(0f, y1, 0f), 14.3f, 10.3f, gBina);
        UstKatlarKur("Ev_UstKatlar", -7.15f, 7.15f, -5.15f, 5.15f, y1 + 0.02f, 3, 3.0f, "Dis_Cephe_Krem", true, false, 22, gBina);

        // ---------------- ANTRE (Merkezi Hol + İstasyonlar) ----------------
        // Antre konsol masası: üstünde Afet Çantası ve L-Demir İstasyonu
        SaglamMasa("Antre_Konsol", new Vector3(0f, y0, 4.5f), 1.85f, 0.65f, "Ahsap_Acik", gAntre);
        TabloKur("Antre_Tablo", new Vector3(0f, y0 + 1.85f, 4.98f), 0.9f, 0.65f, 0f, "Mavi", gAntre);
        PrizKur("Priz_Antre", new Vector3(1.5f, y0 + 0.45f, 4.99f), 0f, gAntre);

        // Kapı yanında yangın söndürücü (VR'da yaklaşıp fiziksel tutma!), sigorta kutusu ve vestiyer
        SondurucuKur(new Vector3(-1.55f, y0 + 0.235f, -4.55f), 90f, gAntre);
        Susle(Kutu("Sondurucu_Levha", new Vector3(-1.91f, y0 + 1.45f, -4.55f), new Vector3(0.01f, 0.28f, 0.46f), "Kirmizi", gAntre));
        Yazi("Sondurucu_Levha_Yazi", "YANGIN\nSÖNDÜRÜCÜ", new Vector3(-1.89f, y0 + 1.45f, -4.55f), -90f, 0.007f, Color.white, gAntre);

        Kutu("Ayakkabilik", new Vector3(1.68f, y0 + 0.45f, -3.85f), new Vector3(0.4f, 0.9f, 0.95f), "Ahsap_Acik", gAntre);
        Kutu("Portmanto", new Vector3(1.88f, y0 + 1.55f, -3.85f), new Vector3(0.08f, 0.65f, 0.85f), "Ahsap_Koyu", gAntre);
        EkModel("Ayakkabilar_Dekor", "Model_Ayakkabi", new Vector3(1.28f, y0, -3.85f), -90f, gAntre);

        EtkilesimNesnesi eSalter = SigortaKutusuKur("Sigorta_Kutusu", new Vector3(1.15f, y0 + 1.48f, -4.98f), 180f, gAntre,
            holIsik, salonIsik1, salonIsik2, mutfakIsik, yatakIsik);

        EkModel("Cikis_Levhasi", "Model_AcilLamba", new Vector3(0f, y0 + 2.28f, -4.97f), 0f, gAntre);
        Yazi("Oda_Tabela_Salon", "SALON", new Vector3(-1.90f, y0 + 2.45f, -0.8f), -90f, 0.008f, Color.white, gAntre);
        Yazi("Oda_Tabela_Mutfak", "MUTFAK", new Vector3(1.90f, y0 + 2.38f, 2.3f), 90f, 0.008f, Color.white, gAntre);
        Yazi("Oda_Tabela_Yatak", "YATAK ODASI", new Vector3(1.90f, y0 + 2.38f, -2.2f), 90f, 0.008f, Color.white, gAntre);

        // ---------------- SALON (5m x 10m ferah oturma + yemek alanı) ----------------
        // Yemek bölümü (kuzey)
        SaglamMasa("YemekMasasi_Saglam", new Vector3(-4.8f, y0, 2.5f), 2.05f, 1.15f, "Ahsap_Koyu", gSalon, "Model_YemekMasasi");
        BasitSandalye("Sandalye_1", new Vector3(-5.8f, y0, 1.7f), 20f, "Ahsap_Acik", gSalon);
        BasitSandalye("Sandalye_2", new Vector3(-3.8f, y0, 1.7f), -20f, "Ahsap_Acik", gSalon);
        BasitSandalye("Sandalye_3", new Vector3(-5.25f, y0, 3.3f), 180f, "Ahsap_Acik", gSalon);
        BasitSandalye("Sandalye_4", new Vector3(-4.35f, y0, 3.3f), 180f, "Ahsap_Acik", gSalon);

        // Oturma bölümü (güney): L düzeni koltuk, orta sehpa, halı, TV ünitesi
        Susle(Kutu("Salon_Halisi", new Vector3(-4.6f, y0 + 0.005f, -2.1f), new Vector3(3.2f, 0.01f, 2.5f), "Hali", gSalon));
        GameObject koltuk1 = new GameObject("Koltuk_Ana");
        koltuk1.transform.position = new Vector3(-6.25f, y0, -2.1f);
        koltuk1.transform.SetParent(gSalon, true);
        Parca(koltuk1, "Oturak", new Vector3(0f, 0.22f, 0f), new Vector3(0.92f, 0.44f, 2.18f), "Koltuk_Kumas");
        Parca(koltuk1, "Arkalik", new Vector3(-0.38f, 0.49f, 0f), new Vector3(0.18f, 0.58f, 2.18f), "Koltuk_Kumas");
        ModelUygula(koltuk1, "Model_Koltuk", 90f);

        GameObject koltuk2 = new GameObject("Koltuk_Yan");
        koltuk2.transform.position = new Vector3(-4.4f, y0, -4.35f);
        koltuk2.transform.SetParent(gSalon, true);
        Parca(koltuk2, "Oturak", new Vector3(0f, 0.22f, 0f), new Vector3(2.18f, 0.44f, 0.92f), "Koltuk_Kumas");
        Parca(koltuk2, "Arkalik", new Vector3(0f, 0.49f, -0.38f), new Vector3(2.18f, 0.58f, 0.18f), "Koltuk_Kumas");
        ModelUygula(koltuk2, "Model_Koltuk", 0f);

        OrtaSehpaKur("Orta_Sehpa", new Vector3(-4.25f, y0, -2.1f), 0f, gSalon);
        ModelUygula(Kutu("TV_Unitesi", new Vector3(-2.45f, y0 + 0.34f, -3.3f), new Vector3(0.52f, 0.68f, 2.44f), "Ahsap_Koyu", gSalon), "Model_TvUnitesi", -90f);
        GameObject tv = Kutu("Televizyon", new Vector3(-2.45f, y0 + 1.01f, -3.3f), new Vector3(0.06f, 0.65f, 1.1f), "Siyah", gSalon);
        ModelUygula(tv, "Model_Televizyon", -90f, true);
        Fizik(tv, 10f, true);

        TabloKur("Salon_Tablo_1", new Vector3(-6.98f, y0 + 1.75f, 1.8f), 1.1f, 0.75f, -90f, "Turuncu", gSalon);
        PrizKur("Priz_Salon", new Vector3(-2.09f, y0 + 0.4f, -4.6f), 90f, gSalon);

        GameObject avizeAski = Susle(Kutu("Avize_Aski", new Vector3(-4.6f, y0 + 2.8f, -2.1f), new Vector3(0.02f, 0.2f, 0.02f), "Metal_Koyu", gSalon));
        GameObject avize = Kure("Avize", new Vector3(-4.6f, y0 + 2.55f, -2.1f), 0.4f, "Beyaz", gSalon);
        if (ModelUygula(avize, "Model_Avize", 0f, true)) Object.DestroyImmediate(avizeAski);
        Fizik(avize, 3f, false);

        // Sabitlenmemiş yüksek kitaplık (L-demirle sabitlenmezse depremde devrilir!)
        GameObject kitaplik = new GameObject("Kitaplik_Sabitlenmemis");
        kitaplik.transform.position = new Vector3(-2.42f, y0, 3.2f);
        kitaplik.transform.SetParent(gSalon, true);
        Parca(kitaplik, "Govde", new Vector3(0f, 1.03f, 0f), new Vector3(0.58f, 2.06f, 1.37f), "Ahsap_Acik");
        ModelUygula(kitaplik, "Model_Kitaplik", -90f);
        Rigidbody kitaplikRb = Fizik(kitaplik, 35f, true);
        kitaplikRb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        // ---------------- MUTFAK (5m x 4.5m ayrı mutfak) ----------------
        GameObject tezgah = Kutu("Tezgah", new Vector3(4.55f, y0 + 0.43f, 4.69f), new Vector3(3.5f, 0.86f, 0.62f), "Beyaz", gMutfak);
        if (EkModel("Mutfak_Ocakli", "Model_MutfakTezgahi", new Vector3(4.305f, y0, 4.69f), 180f, gMutfak) != null)
        {
            tezgah.GetComponent<Renderer>().enabled = false;
            EkModel("Mutfak_Dolabi_Sol", "Model_MutfakDolabi_Dar", new Vector3(3.15f, y0, 4.69f), 180f, gMutfak);
            EkModel("Mutfak_Dolabi_Sag", "Model_MutfakDolabi_Genis", new Vector3(5.705f, y0, 4.69f), 180f, gMutfak);
        }
        GameObject kor = new GameObject("Ocak_Gozleri_Yanik");
        kor.transform.SetParent(gMutfak, true);
        float[,] goz = { { 4.65f, 4.57f }, { 4.93f, 4.57f }, { 4.65f, 4.84f }, { 4.93f, 4.84f } };
        for (int i = 0; i < 4; i++)
            Susle(Silindir("Goz_" + (i + 1), new Vector3(goz[i, 0], y0 + 0.863f, goz[i, 1]), 0.16f, 0.004f, "Ocak_Kor", kor.transform));
        ModelUygula(Susle(Silindir("Tava", new Vector3(4.65f, y0 + 0.892f, 4.57f), 0.3f, 0.05f, "Metal_Koyu", gMutfak)), "Model_Tava", -90f);
        Susle(Silindir("Yag_Sisesi_Devrik", new Vector3(5.6f, y0 + 0.895f, 4.62f), 0.07f, 0.26f, "Sari", gMutfak)).transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        GameObject dugme = Silindir("Ocak_Dugmesi", new Vector3(4.79f, y0 + 0.78f, 4.36f), 0.05f, 0.03f, "Kirmizi", gMutfak);
        dugme.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ColliderKaldir(dugme);
        BoxCollider dc = dugme.AddComponent<BoxCollider>();
        dc.size = new Vector3(2.2f, 1.2f, 2.2f);

        GameObject buzdolabi = Kutu("Buzdolabi", new Vector3(6.48f, y0 + 0.95f, 1.25f), new Vector3(0.7f, 1.9f, 0.7f), "Beyaz", gMutfak);
        ModelUygula(buzdolabi, "Model_Buzdolabi", -90f, true);
        Fizik(buzdolabi, 70f, true);
        Kutu("UstRaf", new Vector3(4.55f, y0 + 1.78f, 4.85f), new Vector3(2.2f, 0.03f, 0.3f), "Ahsap_Acik", gMutfak);
        for (int i = 0; i < 4; i++)
        {
            GameObject tabak = Silindir("Tabak_" + (i + 1), new Vector3(3.8f + i * 0.45f, y0 + 1.83f, 4.85f), 0.24f, 0.03f, "Beyaz", gMutfak);
            ColliderKaldir(tabak);
            tabak.AddComponent<BoxCollider>();
            Fizik(tabak, 0.5f, true);
        }

        Yangin yangin = YanginKur("Yangin_Tava", new Vector3(4.65f, y0 + 0.89f, 4.57f), gMutfak);
        Yangin yanginFirin = YanginKur("Yangin_Firin", new Vector3(4.79f, y0 + 0.3f, 4.28f), gMutfak);
        Yangin yanginYag = YanginKur("Yangin_YagSisesi", new Vector3(5.6f, y0 + 0.87f, 4.62f), gMutfak);
        Yangin[] yanginlar = { yangin, yanginFirin, yanginYag };

        // ---------------- YATAK ODASI (5m x 5.5m ayrı yatak odası) ----------------
        GameObject yatak = new GameObject("Yatak");
        yatak.transform.position = new Vector3(5.6f, y0, -3.75f);
        yatak.transform.SetParent(gYatak, true);
        Parca(yatak, "Baza", new Vector3(0f, 0.2f, 0f), new Vector3(1.85f, 0.4f, 1.98f), "Ahsap_Koyu");
        Parca(yatak, "Silte", new Vector3(0f, 0.43f, 0f), new Vector3(1.8f, 0.12f, 1.95f), "Beyaz");
        Parca(yatak, "BasUcu", new Vector3(0f, 0.43f, -0.96f), new Vector3(1.9f, 0.86f, 0.06f), "Ahsap_Koyu");
        ModelUygula(yatak, "Model_Yatak", 0f);

        ModelUygula(Kutu("Komodin", new Vector3(4.1f, y0 + 0.275f, -4.65f), new Vector3(0.55f, 0.55f, 0.45f), "Ahsap_Acik", gYatak), "Model_Komodin");
        EkModel("Yatak_Abajur", "Model_MasaLambasi", new Vector3(4.22f, y0 + 0.55f, -4.72f), -90f, gYatak);
        SaglamMasa("Yatak_CalismaMasasi", new Vector3(6.2f, y0, -0.35f), 1.13f, 0.71f, "Ahsap_Acik", gYatak, "Model_CalismaMasasi");
        EkModel("Telefon_Masa", "Model_Telefon", new Vector3(5.85f, y0 + 0.8f, -0.35f), 160f, gYatak);
        Susle(Kutu("Yatak_Halisi", new Vector3(4.5f, y0 + 0.005f, -2.0f), new Vector3(2.2f, 0.01f, 1.8f), "Hali", gYatak));
        TabloKur("Yatak_Tablo", new Vector3(5.6f, y0 + 1.65f, -4.98f), 1.0f, 0.65f, 180f, "Yesil", gYatak);

        // Sabitlenmemiş yüksek gardırop (L-demirle sabitlenmezse depremde devrilir!)
        GameObject gardirop = new GameObject("Gardirop_Sabitlenmemis");
        gardirop.transform.position = new Vector3(4.2f, y0, 0.02f);
        gardirop.transform.SetParent(gYatak, true);
        Parca(gardirop, "Govde", new Vector3(0f, 1.1f, 0f), new Vector3(1.88f, 2.2f, 0.62f), "Ahsap_Koyu");
        ModelUygula(gardirop, "Model_Gardirop", 180f, true);
        Rigidbody gardiropRb = Fizik(gardirop, 50f, true);
        gardiropRb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        // ---------------- 5 Fiziksel Afet Çantası Eşyası (Odalara dağılmış) ----------------
        CantaEsyasiKur("Esya_Su", "Su Şişesi", new Vector3(3.15f, y0 + 0.87f, 4.55f), "su", "Cam", gMutfak);
        CantaEsyasiKur("Esya_Konserve", "Konserve Gıda", new Vector3(6.05f, y0 + 0.87f, 4.55f), "konserve", "Turuncu", gMutfak);
        CantaEsyasiKur("Esya_Fener", "El Feneri", new Vector3(3.98f, y0 + 0.56f, -4.55f), "fener", "Sari", gYatak);
        CantaEsyasiKur("Esya_Ilac", "İlk Yardım İlacı", new Vector3(6.35f, y0 + 0.80f, -0.35f), "ilac", "Beyaz", gYatak);
        CantaEsyasiKur("Esya_Telsiz", "Acil Telsiz", new Vector3(-4.25f, y0 + 0.44f, -2.1f), "telsiz", "Metal_Koyu", gSalon);

        // ---------------- Apartman Kat Sahanlığı, Asansör ve Merdiven ----------------
        // Sahanlık: x -2.2 .. +2.4, z -5.15 .. -8.15
        zeminler.Add(Kutu("Apartman_Sahanlik", new Vector3(0.1f, y0 - 0.1f, -6.65f), new Vector3(4.6f, 0.2f, 3.0f), "Zemin_Karo", gMerdiven));
        DuvarZ("Sahanlik_Duvar_Bati", -8.15f, -5.15f, -2.15f, y0, y1, "Duvar", gMerdiven);
        DuvarX("Sahanlik_Duvar_Guney_Sol", -2.15f, -0.25f, -8.15f, y0, y1, "Duvar", gMerdiven);
        Kutu("Sahanlik_ZeminAlt", new Vector3(-1.2f, (y0 - 0.1f) * 0.5f, -6.65f), new Vector3(1.9f, y0 - 0.1f, 3.0f), "Dis_Cephe_Krem", gMerdiven);

        // Asansör (kat sahanlığında batı duvarda)
        GameObject asansorButonu = Kutu("Asansor_Cagir_Butonu", new Vector3(-2.03f, y0 + 1.2f, -5.8f), new Vector3(0.06f, 0.62f, 0.28f), "Metal_Gri", gMerdiven);
        if (EkModel("Asansor_Model", "Model_Asansor", new Vector3(-2.07f, y0, -6.65f), 90f, gMerdiven) != null)
            asansorButonu.GetComponent<Renderer>().enabled = false;
        Yazi("Asansor_Yazi", "ASANSÖR", new Vector3(-2.01f, y0 + 2.58f, -6.65f), -90f, 0.008f, Color.white, gMerdiven);

        // Merdiven kovası: x -0.25 .. +2.4 (orta x = 1.075), z -8.15 .. -16.65
        float mx = 1.075f;
        float run = 7.0f;
        float uzunluk = Mathf.Sqrt(run * run + y0 * y0);
        float aci = -Mathf.Atan2(y0, run) * Mathf.Rad2Deg;
        zeminler.Add(EgikKutu("Merdiven_Rampa", new Vector3(mx, y0 * 0.5f - 0.1f, -8.15f - run * 0.5f),
            new Vector3(2.48f, 0.2f, uzunluk), new Vector3(aci, 0f, 0f), "Beton", gMerdiven));
        for (int i = 0; i < 14; i++)
        {
            float t = (i + 0.5f) / 14f;
            Susle(Kutu("Basamak_" + (i + 1), new Vector3(mx, y0 * (1f - t) - 0.03f, -8.15f - t * run),
                new Vector3(2.44f, 0.16f, run / 14f + 0.04f), "Mermer", gMerdiven));
        }
        Susle(EgikKutu("Korkuluk_Sol", new Vector3(-0.08f, y0 * 0.5f + 0.9f, -8.15f - run * 0.5f), new Vector3(0.05f, 0.05f, uzunluk), new Vector3(aci, 0f, 0f), "Metal_Koyu", gMerdiven));
        Susle(EgikKutu("Korkuluk_Sag", new Vector3(2.22f, y0 * 0.5f + 0.9f, -8.15f - run * 0.5f), new Vector3(0.05f, 0.05f, uzunluk), new Vector3(aci, 0f, 0f), "Metal_Koyu", gMerdiven));

        zeminler.Add(Kutu("Apartman_Giris_Holu", new Vector3(mx, -0.05f, -15.9f), new Vector3(2.7f, 0.1f, 1.8f), "Zemin_Karo", gMerdiven));
        DuvarZ("Merdiven_Duvar_Bati", -16.725f, -8.075f, -0.25f, 0f, y1 + 0.1f, "Dis_Cephe_Krem", gMerdiven);
        DuvarZ("Merdiven_Duvar_Dogu", -16.725f, -5.075f, 2.4f, 0f, y1 + 0.1f, "Dis_Cephe_Krem", gMerdiven);
        DuvarX("Apartman_Cikis_Sol", -0.32f, 0.575f, -16.65f, 0f, y1 + 0.1f, "Dis_Cephe_Krem", gMerdiven);
        DuvarX("Apartman_Cikis_Sag", 1.575f, 2.47f, -16.65f, 0f, y1 + 0.1f, "Dis_Cephe_Krem", gMerdiven);
        DuvarX("Apartman_Cikis_Ust", 0.575f, 1.575f, -16.65f, 2.1f, y1 + 0.1f, "Dis_Cephe_Krem", gMerdiven);
        KapiKur("Apartman_Giris_Kapisi", new Vector3(mx, 0f, -16.65f), -1f, -90f, gMerdiven);
        EkModel("Bina_Cikis_Levhasi", "Model_AcilLamba", new Vector3(mx, 2.28f, -16.55f), 0f, gMerdiven);
        Susle(Kutu("Apartman_Sacak", new Vector3(mx, 2.5f, -17.25f), new Vector3(2.7f, 0.15f, 1.1f), "Beton", gMerdiven));
        TavanYap("Sahanlik_Tavan", new Vector3(0.1f, y1, -6.65f), 4.65f, 3.1f, gMerdiven);
        Susle(Kutu("Sahanlik_Cati", new Vector3(0.1f, y1 + 0.15f, -6.65f), new Vector3(4.7f, 0.3f, 3.2f), "Beton", gMerdiven));
        TavanYap("Merdiven_Tavan", new Vector3(mx, y1, -12.4f), 2.8f, 8.7f, gMerdiven);
        Susle(Kutu("Merdiven_Cati", new Vector3(mx, y1 + 0.15f, -12.4f), new Vector3(2.9f, 0.3f, 8.8f), "Beton", gMerdiven));

        // ---------------- Sokak, Mahalle Parkı ve 5 Katlı Çevre Apartmanlar ----------------
        zeminler.Add(Kutu("Zemin_Dis_Cim", new Vector3(0f, -0.08f, -20f), new Vector3(62f, 0.1f, 58f), "Cim", gDis));
        zeminler.Add(Kutu("Kaldirim", new Vector3(0f, 0.005f, -18.3f), new Vector3(40f, 0.04f, 3.2f), "Yol_Tasi", gDis));
        zeminler.Add(Kutu("Sokak_Asfalt", new Vector3(0f, -0.015f, -22.5f), new Vector3(48f, 0.04f, 6.2f), "Asfalt", gDis));
        zeminler.Add(Kutu("Park_Yolu", new Vector3(mx, 0.005f, -22.5f), new Vector3(2.2f, 0.02f, 12f), "Yol_Tasi", gDis));

        ToplanmaAlaniGorseli(new Vector3(mx, 0.01f, -28.5f), 4.6f, 180f, gDis);
        ModelUygula(Kutu("Park_Araba_1", new Vector3(-5.5f, 0.6f, -20.8f), new Vector3(1.8f, 1.2f, 4f), "Mavi", gDis), "Model_Araba", 90f);
        ModelUygula(Kutu("Park_Araba_2", new Vector3(8.5f, 0.6f, -24.2f), new Vector3(1.8f, 1.2f, 4f), "Kirmizi", gDis), "Model_Araba2", -90f);
        ModelUygula(Silindir("Sokak_Direk_1", new Vector3(-2.5f, 1.935f, -19.5f), 0.12f, 3.87f, "Metal_Koyu", gDis), "Model_SokakLambasi");
        ModelUygula(Silindir("Sokak_Direk_2", new Vector3(6.5f, 1.935f, -19.5f), 0.12f, 3.87f, "Metal_Koyu", gDis), "Model_SokakLambasi");

        float[,] agac = { { -7.5f, -26.5f }, { 9.5f, -26.5f }, { -10.5f, -12f }, { 12.5f, -12f }, { -5f, 13f }, { 6f, 13f } };
        for (int i = 0; i < agac.GetLength(0); i++)
            Agac("Agac_" + (i + 1), new Vector3(agac[i, 0], 0f, agac[i, 1]), gDis);

        DisApartmanKur("Komsu_Apartman_Kuzey", new Vector3(-4f, 0f, 18.5f), 14f, 9f, 5, "Dis_Cephe", 180f, false, 201, gDis);
        DisApartmanKur("Komsu_Apartman_Bati", new Vector3(-17.5f, 0f, -1f), 11f, 9f, 5, "Dis_Cephe_Gri", 90f, false, 202, gDis);
        DisApartmanKur("Komsu_Apartman_Dogu", new Vector3(17.5f, 0f, -1f), 11f, 9f, 4, "Dis_Cephe_Krem", -90f, false, 203, gDis);
        DisApartmanKur("Komsu_Apartman_Karsi", new Vector3(-10f, 0f, -35.5f), 13f, 9f, 5, "Dis_Cephe_Krem", 0f, false, 204, gDis);

        // ---------------- Görünür Yarı Saydam Güvenli Bölgeler (Hayat Üçgeni + Masa Altı) ----------------
        GuvenliBolgeGorselliKur("GuvenliBolge_HayatUcgeni_Koltuk", new Vector3(-5.30f, y0 + 0.45f, -2.1f), new Vector3(0.90f, 0.9f, 1.8f), true, gBolge);
        GuvenliBolgeGorselliKur("GuvenliBolge_YemekMasasiAlti", new Vector3(-4.8f, y0 + 0.39f, 2.5f), new Vector3(1.85f, 0.76f, 1.0f), false, gBolge);
        GuvenliBolgeGorselliKur("GuvenliBolge_HayatUcgeni_Yatak", new Vector3(3.95f, y0 + 0.45f, -3.4f), new Vector3(0.95f, 0.9f, 1.5f), true, gBolge);
        BolgeYap("Kapi_Disi_SarsintidaYasak", BolgeTuru.CikisKoridoru, new Vector3(0.1f, y0 * 0.5f + 1.3f, -10.8f), new Vector3(4.8f, y0 + 2.9f, 11.4f), gBolge);
        Bolge toplanma = BolgeYap("ToplanmaAlani", BolgeTuru.ToplanmaAlani, new Vector3(mx, 1.25f, -28.5f), new Vector3(4.6f, 2.5f, 4.6f), gBolge);

        // Cam kırıkları sadece kırılan salon kuzey penceresi önünde (etrafından dolaşılabilir)
        HasarBolgesi camPencere = HasarBolgesiYap("Hasar_PencereOnu", HasarTuru.CamKirigi, new Vector3(-4.5f, y0 + 0.15f, 4.5f), new Vector3(2.6f, 0.4f, 0.9f), 8f, gBolge);
        camPencere.gorsel = CamKiriklari("CamKiriklari_Pencere", new Vector3(-4.5f, y0, 4.55f), new Vector3(2.4f, 0f, 0.8f), 28, 7, gBolge);

        // ---------------- Oyun Sistemleri ve Eğitim Görevleri ----------------
        Kurulum k = SistemleriKur(2, new Vector3(0f, y0, -2.2f), 0f);
        OyunYoneticisi oyun = k.oyun;
        oyun.hazirlikMesaji = "Hazırlık (2+1 Ev): Duvardaki görevlere bak — yüksek dolapları L-demirle sabitle, afet çantasını 5 eşyayla doldur, güvenli alanları gör.";
        oyun.depremMesaji = "6.8 DEPREM! Parlayan Hayat Üçgeni alanına (koltuk/yatak yanı) ya da yemek masası altına girip ÇÖK (C)!";
        oyun.tahliyeMesaji = "Sarsıntı bitti, mutfakta yangın çıktı! Ocağı kapat, söndürücüyle yangını söndür, şalteri indir ve merdivenden çık.";
        oyun.hazirlikSuresi = 90f;
        oyun.tahliyeSuresi = 180f;
        oyun.toplanmaAlani = toplanma;
        oyun.tahliyedeAcilacaklar = new HasarBolgesi[] { camPencere };
        oyun.rastgeleYanginAdaylari = yanginlar;
        oyun.tahliyedeGizlenecekler = new GameObject[] { pencereCam };
        oyun.baslangicNoktalari = new Transform[]
        {
            Nokta("Baslangic_1", new Vector3(0f, y0, -2.2f), 0f, k.sistem),
        };

        // Görevler: 2 hazırlık (isteğe bağlı sıra 1) + 3 tahliye (zorunlu sıra 2, 3, 4)
        Gorev gSabitle = GorevEkle(k.sistem, "Yüksek dolapları L-demirle sabitle", 1, false, 150,
            "Kitaplık ve gardırobu L-demirle duvara sabitledin",
            "Depremden önce yüksek dolap, kitaplık ve gardıropları mutlaka L-demir ile duvara sabitle.");
        Gorev gCanta = GorevEkle(k.sistem, "Afet çantasını hazırla", 1, false, 150,
            "Afet çantasına su, konserve, ilaç, fener ve telsizi yerleştirdin",
            "Afet çantasında su, bozulmayan gıda, ilk yardım malzemesi, el feneri ve radyo/telsiz hazır bulunmalıdır.");
        Gorev gOcak = GorevEkle(k.sistem, "Mutfakta ocağı kapat", 2, true, 100,
            "Yangına müdahaleden önce ocağı kapattın",
            "Yangına müdahale etmeden önce ateşin kaynağını (ocak/gaz) kapat; yoksa yangın tekrar alevlenir.");
        Gorev gYangin = GorevEkle(k.sistem, "Yangını söndürücüyle söndür", 3, true, 150,
            "Yangını söndürücüyle, alevin dibine sıkarak söndürdün",
            "Söndürücüye yaklaşıp elinle tut, pimini çek, hortumu alevin dibine tut ve tetiğe bas.");
        Gorev gSalter = GorevEkle(k.sistem, "Elektrik şalterini kapat", 4, true, 100,
            "Evden çıkmadan sigorta kutusundan ana şalteri indirdin",
            "Deprem sonrası evi terk ederken yangın riskine karşı elektrik şalterini ve gaz/su vanalarını kapat.");
        oyun.gorevler = new Gorev[] { gSabitle, gCanta, gOcak, gYangin, gSalter };
        for (int i = 0; i < yanginlar.Length; i++) yanginlar[i].sondurmeGorevi = gYangin;

        // Antre duvarında büyük diegetik GÖREVLER panosu (2. videodaki gibi)
        GorevPanosuKur("Duvar_Gorev_Panosu", new Vector3(-1.90f, y0 + 1.65f, 2.3f), -90f, gAntre,
            gSabitle, gCanta, gOcak, gYangin, gSalter);

        // L-Demir İstasyonu (antre konsolunda) + 2 sabitleme yuvası (Kitaplık & Gardırop)
        SabitlemeGorevYoneticisi sabYonet = SabitlemeYoneticisiKur(k.sistem, gSabitle, 2);
        LDemirIstasyonuKur(new Vector3(0.45f, y0 + 0.79f, 4.5f), 0f, 2, sabYonet, gAntre);
        SabitlemeYuvasiKur("Kitaplık", new Vector3(-2.12f, y0 + 2.08f, 3.2f), -90f, kitaplikRb, sabYonet, gSalon);
        SabitlemeYuvasiKur("Gardırop", new Vector3(4.2f, y0 + 2.22f, 0.36f), 180f, gardiropRb, sabYonet, gYatak);

        // Afet Çantası İstasyonu (antre konsolunda)
        AfetCantasiKur(new Vector3(-0.45f, y0 + 0.79f, 4.5f), 0f, gCanta, 5, gAntre);

        // Ocak düğmesi
        EtkilesimNesnesi eDugme = Etkilesim(dugme, "Ocağı kapat", true, true);
        for (int i = 0; i < yanginlar.Length; i++) Bagla(eDugme, yanginlar[i].KaynagiKapat);
        Bagla(eDugme, gOcak.Tamamla);
        UnityEventTools.AddBoolPersistentListener(eDugme.secildiginde, kor.SetActive, false);

        // Sigorta şalteri
        Bagla(eSalter, gSalter.Tamamla);

        // Sahanlık asansör cezası
        CezaNesnesi asansorCeza = asansorButonu.AddComponent<CezaNesnesi>();
        asansorCeza.puanCezasi = 100;
        asansorCeza.uyari = "Depremden sonra ASANSÖR KULLANILMAZ! Merdivenden in.";
        asansorCeza.karneOlayi = "Deprem sonrası asansörü kullanmaya çalıştın";
        asansorCeza.afadOnerisi = "Deprem ve yangında asansör kullanılmaz; her zaman merdiveni kullan.";
        EtkilesimNesnesi eAsansor = Etkilesim(asansorButonu, "Asansörü çağır", false, false);
        Bagla(eAsansor, asansorCeza.Uygula);

        oyun.soruPaneli = SoruPaneliKur(k.sistem,
            Soru("Yangın büyüdü ve söndürücü yetmiyor. Ne yaparsın?",
                "Kapıyı kapatıp evi terk eder, 112'yi ararım",
                "Tavanın üstüne su dökerim",
                "Pencereleri açıp havalandırırım", 0,
                "Kontrol edemediğin yangında odanın kapısını kapat, binayı terk et ve 112'yi ara. Yağ yangınına su dökülmez."),
            Soru("Söndürücüyü nereye doğru sıkmalısın?",
                "Alevlerin en üst kısmına",
                "Dumanın içine",
                "Alevin dibine, yani yanan maddeye", 2,
                "Söndürücü alevin tabanına, yanan maddeye doğru sıkılır ve yavaşça süpürülür."));
        DepremiBagla(k);
    }
}
