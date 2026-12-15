// =====================================================================
//  ARTÇI — Level 3: APARTMAN (GECE)
//  Gece yarısı 1. kattaki odanda uyanırsın. Deprem -> masa altı.
//  Elektrikler kesilir: 1) feneri al  2) koridordaki tekerlekli sandalyedeki
//  komşuna yardım et (asansör YOK, dumanda eğil) -> merdivenden in ->
//  toplanma alanı (komşun yanında olmalı) -> hasar tespiti ve 112 soruları
// =====================================================================

using UnityEditor.Events;
using UnityEngine;

public static partial class ArtciSahneKurucu
{
    const float Kat = 3f;          // 1. katın zemin yüksekliği
    const float KatH = 2.7f;       // kat içi yükseklik

    static void ApartmanSahnesiniKur()
    {
        Transform gIsik = Grup("--- ISIKLAR ---");
        Transform gBina = Grup("--- APARTMAN ---");
        Transform gOda = Grup("--- YATAK ODASI ---");
        Transform gKoridor = Grup("--- KAT KORIDORU ---");
        Transform gMerdiven = Grup("--- MERDIVEN ---");
        Transform gDis = Grup("--- SOKAK ---");
        Transform gBolge = Grup("--- BOLGELER ---");

        float y0 = Kat;
        float y1 = Kat + KatH;

        // ---------------- Işıklar ve gece atmosferi ----------------
        AtmosferKur(AtmosferTuru.Gece, gIsik, new Vector3(0f, Kat + 1.5f, 1f), new Vector3(24f, 14f, 28f));
        Gunes(gIsik, 0.22f, new Color(0.55f, 0.65f, 0.95f), new Vector3(35f, 150f, 0f)).shadows = LightShadows.None;  // ay ışığı
        Light abajur = IcIsik("Abajur_Isigi", new Vector3(-3.4f, Kat + 1.1f, 4.75f), gIsik, new Color(1f, 0.76f, 0.48f), 5.5f, 1.35f, true);
        Light koridorLamba = IcIsik("Koridor_Lambasi", new Vector3(0f, Kat + 2.5f, -1.5f), gIsik, new Color(1f, 0.94f, 0.82f), 9f, 1.0f, true);
        IcIsik("Acil_Cikis_Isigi", new Vector3(5.6f, Kat + 2.2f, -1.5f), gIsik, new Color(0.25f, 1f, 0.42f), 5.5f, 0.8f, false);
        IcIsik("Merdiven_Acil_Isik_1", new Vector3(7.3f, Kat + 1.8f, -1.5f), gIsik, new Color(0.88f, 0.94f, 1f), 6.5f, 0.42f, false);
        IcIsik("Merdiven_Acil_Isik_2", new Vector3(7.3f, 2.3f, 6.5f), gIsik, new Color(0.88f, 0.94f, 1f), 6.5f, 0.55f, false);
        Light sokak1 = IcIsik("Sokak_Lambasi_1", new Vector3(4f, 3.27f, 13f), gIsik, new Color(1f, 0.78f, 0.45f), 16f, 2.4f, false);
        sokak1.shadows = LightShadows.Soft;
        IcIsik("Sokak_Lambasi_2", new Vector3(11f, 3.27f, 17f), gIsik, new Color(1f, 0.78f, 0.45f), 16f, 2.0f, false);

        // ---------------- Bina gövdesi ----------------
        zeminler.Add(Kutu("Zemin_Sokak", new Vector3(3f, -0.06f, 8f), new Vector3(40f, 0.1f, 34f), "Asfalt", gDis));
        // Zemin kat: kapalı kutu (girilmez), pencereli cephe, üstünde 1. kat döşemesi
        DuvarX("ZeminKat_On", -6.15f, 6.15f, -3.075f, 0f, Kat, "Dis_Cephe", gBina);
        DuvarX("ZeminKat_Arka", -6.15f, 6.15f, 5.075f, 0f, Kat, "Dis_Cephe", gBina);
        DuvarZ("ZeminKat_Sol", -3.15f, 5.15f, -6.075f, 0f, Kat, "Dis_Cephe", gBina);
        ZeminKatPencereleriKur("ZeminKat_Pencereler", -6.15f, 6.15f, -3.15f, 5.15f, Kat, true, gBina);
        GameObject doseme = Kutu("Doseme_1Kat", new Vector3(0f, Kat - 0.1f, 1f), new Vector3(12.3f, 0.2f, 8.3f), "Zemin_Parke", gBina);
        zeminler.Add(doseme);
        Susle(Kutu("Koridor_Karo", new Vector3(0f, Kat + 0.002f, -1.5f), new Vector3(12f, 0.004f, 3f), "Zemin_Karo", gBina));

        // 1. kat dış duvarları
        DuvarX("Kat_On", -6.15f, 6.15f, -3.075f, y0, y1 + 0.3f, "Duvar", gBina);
        DuvarX("Kat_Arka_1", -6.15f, -4.3f, 5.075f, y0, y1 + 0.3f, "Duvar", gBina);
        DuvarX("Kat_Arka_PencereAlti", -4.3f, -2.7f, 5.075f, y0, y0 + 0.9f, "Duvar", gBina);
        DuvarX("Kat_Arka_PencereUstu", -4.3f, -2.7f, 5.075f, y0 + 2.1f, y1 + 0.3f, "Duvar", gBina);
        DuvarX("Kat_Arka_2", -2.7f, 6.15f, 5.075f, y0, y1 + 0.3f, "Duvar", gBina);
        PencereCerceveKur("Oda_Pencere_Dograma", new Vector3(-3.5f, y0 + 1.5f, 5.075f), 1.6f, 1.2f, false, gBina);
        Kutu("Oda_Penceresi", new Vector3(-3.5f, y0 + 1.5f, 5.075f), new Vector3(1.5f, 1.1f, 0.03f), "Cam", gBina);
        PerdeKur("Oda_Perde", new Vector3(-3.5f, y0 + 1.5f, 4.98f), 1.6f, 1.2f, 0f, "Perde_Bordo", gOda);
        KaloriferPetegiKur("Oda_Petek", new Vector3(-3.5f, y0 + 0.42f, 4.94f), 1.2f, 0f, gOda);
        TabloKur("Oda_Tablo", new Vector3(-0.09f, y0 + 1.65f, 2.5f), 0.9f, 0.65f, 90f, "Mavi", gOda);
        PrizKur("Oda_Priz", new Vector3(-2.6f, y0 + 0.4f, 4.99f), 0f, gOda);
        DuvarZ("Kat_Sol", -3.15f, 5.15f, -6.075f, y0, y1 + 0.3f, "Duvar", gBina);
        DuvarZ("Kat_Sag_Daire", 0f, 5.15f, 6.075f, y0, y1 + 0.3f, "Duvar", gBina);
        // Koridorun doğu ucu (z -3..0) merdivene açılır.

        // İç duvarlar: koridor | odalar (z = 0), oda kapısı x -3.5..-2.5, komşu kapısı x 2.5..3.5
        DuvarX("IcDuvar_1", -6f, -3.5f, 0f, y0, y1, "Duvar", gBina);
        DuvarX("IcDuvar_OdaKapiUstu", -3.5f, -2.5f, 0f, y0 + 2.1f, y1, "Duvar", gBina);
        DuvarX("IcDuvar_2", -2.5f, 2.5f, 0f, y0, y1, "Duvar", gBina);
        DuvarX("IcDuvar_KomsuKapiUstu", 2.5f, 3.5f, 0f, y0 + 2.1f, y1, "Duvar", gBina);
        DuvarX("IcDuvar_3", 3.5f, 6f, 0f, y0, y1, "Duvar", gBina);
        DuvarZ("IcDuvar_Daireler", 0f, 5f, 0f, y0, y1, "Duvar", gBina);
        Yazi("Kapi_No_1", "DAİRE 3", new Vector3(-3f, y0 + 2.3f, -0.09f), 0f, 0.008f, Color.white, gKoridor);
        Yazi("Kapi_No_2", "DAİRE 4", new Vector3(3f, y0 + 2.3f, -0.09f), 0f, 0.008f, Color.white, gKoridor);
        TavanYap("Tavan_1Kat", new Vector3(0f, y1, 1f), 12.3f, 8.3f, gBina);
        // 2., 3., 4. katlar + çatı -> 5 katlı gece Türk apartmanı
        UstKatlarKur("Apartman_UstKatlar", -6.15f, 6.15f, -3.15f, 5.15f, y1 + 0.05f, 3, 3.0f, "Dis_Cephe", true, true, 33, gBina);

        // Asansör (koridorun batı ucu, ön duvarda)
        GameObject asansorKapi = Kutu("Asansor_Kapisi", new Vector3(-4.6f, y0 + 1.05f, -2.98f), new Vector3(1.1f, 2.1f, 0.05f), "Krom", gKoridor);
        GameObject asansorCerceve = Kutu("Asansor_Cerceve", new Vector3(-4.6f, y0 + 1.1f, -3.0f), new Vector3(1.3f, 2.25f, 0.03f), "Metal_Koyu", gKoridor);
        GameObject asansorButonu = Kutu("Asansor_Cagir_Butonu", new Vector3(-3.75f, y0 + 1.15f, -2.97f), new Vector3(0.12f, 0.18f, 0.04f), "Metal_Gri", gKoridor);
        if (EkModel("Asansor_Model", "Model_Asansor", new Vector3(-4.6f, y0, -3.0f), 0f, gKoridor) != null)
        {
            asansorKapi.GetComponent<Renderer>().enabled = false;
            asansorCerceve.GetComponent<Renderer>().enabled = false;
            asansorButonu.GetComponent<Renderer>().enabled = false;          // modelin kendi düğmeleri var
            asansorButonu.transform.position = new Vector3(-5.45f, y0 + 1.2f, -2.96f);
            asansorButonu.transform.localScale = new Vector3(0.28f, 0.62f, 0.06f);
        }
        KapiKur("Oda_Kapisi", new Vector3(-3f, y0, 0f), 1f, 90f, gBina);
        KapiKur("Komsu_Kapisi", new Vector3(3f, y0, 0f), 1f, 90f, gBina);
        KapiKur("Bina_Kapisi", new Vector3(7.3f, 0f, 9.075f), 1f, 90f, gMerdiven);
        Yazi("Asansor_Yazi", "ASANSÖR", new Vector3(-4.6f, y0 + 2.62f, -2.94f), 180f, 0.008f, Color.white, gKoridor);

        // ---------------- Yatak odası ----------------
        GameObject yatak = new GameObject("Yatak");
        yatak.transform.position = new Vector3(-4.88f, y0, 3.98f);
        yatak.transform.SetParent(gOda, true);
        Parca(yatak, "Baza", new Vector3(0f, 0.2f, 0f), new Vector3(1.85f, 0.4f, 1.98f), "Ahsap_Koyu");
        Parca(yatak, "Silte", new Vector3(0f, 0.43f, 0f), new Vector3(1.8f, 0.12f, 1.95f), "Beyaz");
        Parca(yatak, "Yastik", new Vector3(0f, 0.54f, 0.7f), new Vector3(1.6f, 0.12f, 0.35f), "Beyaz");
        Parca(yatak, "BasUcu", new Vector3(0f, 0.43f, 0.96f), new Vector3(1.9f, 0.86f, 0.06f), "Ahsap_Koyu");
        ModelUygula(yatak, "Model_Yatak", 180f);
        ModelUygula(Kutu("Komodin", new Vector3(-3.42f, y0 + 0.275f, 4.7f), new Vector3(0.55f, 0.55f, 0.45f), "Ahsap_Acik", gOda), "Model_Komodin");
        if (EkModel("Abajur", "Model_MasaLambasi", new Vector3(-3.17f, y0 + 0.55f, 4.75f), 90f, gOda) == null)
            Susle(Silindir("Abajur", new Vector3(-3.32f, y0 + 0.7f, 4.7f), 0.22f, 0.25f, "Beyaz", gOda));
        ElAleti fener = FenerKur(new Vector3(-3.54f, y0 + 0.59f, 4.64f), 160f, gOda);

        SaglamMasa("CalismaMasasi_Saglam", new Vector3(-1.1f, y0, 4.6f), 1.13f, 0.71f, "Ahsap_Acik", gOda, "Model_CalismaMasasi");
        GameObject gardirop = new GameObject("Gardirop_Sabitlenmemis");
        gardirop.transform.position = new Vector3(-5.65f, y0, 1.3f);
        gardirop.transform.SetParent(gOda, true);
        Parca(gardirop, "Govde", new Vector3(0f, 1.1f, 0f), new Vector3(0.62f, 2.2f, 1.88f), "Ahsap_Koyu");
        ModelUygula(gardirop, "Model_Gardirop", 90f, true);
        Rigidbody gardiropRb = Fizik(gardirop, 50f, true);
        gardiropRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        Susle(Kutu("Oda_Halisi", new Vector3(-3.3f, y0 + 0.005f, 2.3f), new Vector3(2.4f, 0.01f, 1.8f), "Hali", gOda));
        EkModel("Telefon", "Model_Telefon", new Vector3(-0.85f, y0 + 0.8f, 4.5f), 160f, gOda);
        // Sandalye çalışma masasının biraz yanına çekili ki depremde masa altına giriş kolay olsun
        BasitSandalye("Oda_Sandalyesi", new Vector3(-0.35f, y0, 3.85f), -35f, "Siyah", gOda);

        // Komşu dairesi (karanlık, kapısı açık)
        ModelUygula(Kutu("Komsu_Koltuk", new Vector3(4.5f, y0 + 0.35f, 4.5f), new Vector3(2f, 0.7f, 0.9f), "Koltuk_Kumas", gBina), "Model_Koltuk", 180f);

        // ---------------- Komşu: tekerlekli sandalyede ----------------
        GameObject komsuKok = new GameObject("Komsu_TekerlekliSandalye");
        komsuKok.transform.position = new Vector3(3f, y0, -1.1f);
        komsuKok.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        komsuKok.transform.SetParent(gKoridor, true);
        GameObject sandalyeParca = new GameObject("TekerlekliSandalye");
        sandalyeParca.transform.SetParent(komsuKok.transform, false);
        GameObject kisiParca = new GameObject("YasliKadin");
        kisiParca.transform.SetParent(komsuKok.transform, false);
        Susle(Parca(sandalyeParca, "Oturak", new Vector3(0f, 0.5f, 0f), new Vector3(0.48f, 0.06f, 0.46f), "Siyah"));
        Susle(Parca(sandalyeParca, "Sirtlik", new Vector3(0f, 0.8f, -0.22f), new Vector3(0.48f, 0.55f, 0.04f), "Siyah"));
        Susle(ParcaSilindir(sandalyeParca, "Teker_Sol", new Vector3(-0.28f, 0.3f, -0.05f), 0.6f, 0.04f, new Vector3(0f, 0f, 90f), "Metal_Koyu"));
        Susle(ParcaSilindir(sandalyeParca, "Teker_Sag", new Vector3(0.28f, 0.3f, -0.05f), 0.6f, 0.04f, new Vector3(0f, 0f, 90f), "Metal_Koyu"));
        Susle(ParcaSilindir(sandalyeParca, "OnTeker_1", new Vector3(-0.2f, 0.07f, 0.25f), 0.14f, 0.03f, new Vector3(0f, 0f, 90f), "Metal_Koyu"));
        Susle(ParcaSilindir(sandalyeParca, "OnTeker_2", new Vector3(0.2f, 0.07f, 0.25f), 0.14f, 0.03f, new Vector3(0f, 0f, 90f), "Metal_Koyu"));
        Susle(Parca(kisiParca, "Govde", new Vector3(0f, 0.85f, -0.05f), new Vector3(0.4f, 0.55f, 0.25f), "Mor_Hirka"));
        Susle(Parca(kisiParca, "Bacaklar", new Vector3(0f, 0.58f, 0.18f), new Vector3(0.36f, 0.14f, 0.4f), "Lacivert_Kumas"));
        Susle(Parca(kisiParca, "Ayaklar", new Vector3(0f, 0.28f, 0.36f), new Vector3(0.32f, 0.42f, 0.1f), "Lacivert_Kumas"));
        GameObject kafa = Kure("Kafa", Vector3.zero, 0.22f, "Ten", kisiParca.transform);
        kafa.transform.localPosition = new Vector3(0f, 1.27f, -0.04f);
        Susle(kafa);
        GameObject sac = Kure("Sac", Vector3.zero, 0.23f, "Beyaz", kisiParca.transform);
        sac.transform.localPosition = new Vector3(0f, 1.31f, -0.07f);
        Susle(sac);
        ModelUygula(sandalyeParca, "Model_TekerlekliSandalye");
        // Oturan kadının oturma yeri, sandalye modelinin ölçüsüne göre hazırlandı: aynı noktaya konur.
        Transform sandalyeModel = sandalyeParca.transform.Find("Model_TekerlekliSandalye");
        if (sandalyeModel != null)
        {
            Renderer[] kisiKutular = kisiParca.GetComponentsInChildren<Renderer>();
            GameObject kadin = EkModel("YasliKadin_Model", "Model_YasliKadin", sandalyeModel.position, -90f, kisiParca.transform);
            for (int i = 0; kadin != null && i < kisiKutular.Length; i++) kisiKutular[i].enabled = false;
        }
        BoxCollider kc = komsuKok.AddComponent<BoxCollider>();
        kc.size = new Vector3(0.82f, 1.4f, 1.09f);   // gerçek tekerlekli sandalye ölçüsü
        kc.center = new Vector3(0f, 0.7f, 0f);
        Rigidbody krb = komsuKok.AddComponent<Rigidbody>();
        krb.isKinematic = true;
        Komsu komsu = komsuKok.AddComponent<Komsu>();
        GameObject komsuYazi = Yazi("Komsu_Yardim_Yazisi", "\"Yardım edin!\"", new Vector3(3f, y0 + 1.75f, -1.1f), 35f, 0.008f, new Color(1f, 0.9f, 0.6f), gKoridor);

        // ---------------- Duman (deprem sonrası koridorda) ----------------
        HasarBolgesi duman = HasarBolgesiYap("Hasar_Duman_Koridor", HasarTuru.Duman, new Vector3(0f, y0 + 1.35f, -1.5f), new Vector3(12f, 2.7f, 3f), 7f, gBolge);
        duman.dumanYuksekligi = 1.25f;
        GameObject dumanGorsel = new GameObject("Duman_Gorsel");
        dumanGorsel.transform.SetParent(gKoridor, true);
        Susle(Kutu("Duman_Katmani", new Vector3(0f, y0 + 2.05f, -1.5f), new Vector3(12f, 1.3f, 2.95f), "Duman", dumanGorsel.transform));
        ParticleSystem dumanPs = Parcacik("Duman_Parcaciklari", dumanGorsel.transform, Vector3.zero, ParcacikMat("Duman", false),
            new Color(0.2f, 0.2f, 0.22f, 0.5f), new Color(0.3f, 0.3f, 0.32f, 1f), 5f, 0.25f, 1.4f, 10f, 70f, 2.5f, true);
        dumanPs.transform.position = new Vector3(1.5f, y0 + 1.4f, -1.5f);
        var dumanAna = dumanPs.main;
        dumanAna.playOnAwake = true;   // görsel açılınca kendiliğinden başlasın
        duman.gorsel = dumanGorsel;

        // ---------------- Merdiven (doğu ucunda, kapalı merdiven boşluğu) ----------------
        float mx = 7.3f;
        zeminler.Add(Kutu("Merdiven_Sahanlik", new Vector3(mx, Kat - 0.1f, -1.5f), new Vector3(2.6f, 0.2f, 3f), "Beton", gMerdiven));
        float uzunluk = Mathf.Sqrt(7f * 7f + Kat * Kat);
        float aci = Mathf.Atan2(Kat, 7f) * Mathf.Rad2Deg;
        GameObject rampa = EgikKutu("Merdiven_Rampa", new Vector3(mx, Kat * 0.5f - 0.1f, 3.5f), new Vector3(2.4f, 0.2f, uzunluk), new Vector3(aci, 0f, 0f), "Beton", gMerdiven);
        zeminler.Add(rampa);
        for (int i = 0; i < 14; i++)
        {
            float z = 0.25f + i * 0.5f;
            float yuzey = Kat - (z / 7f) * Kat;
            Susle(Kutu("Basamak_" + (i + 1), new Vector3(mx, yuzey - 0.02f, z), new Vector3(2.38f, 0.16f, 0.5f), "Beton", gMerdiven));
        }
        DuvarZ("Merdiven_Duvar_Bati", 0f, 9.15f, 5.95f, 0f, 6.2f, "Beton", gMerdiven);
        DuvarZ("Merdiven_Duvar_Dogu", -3.15f, 9.15f, 8.65f, 0f, 6.2f, "Beton", gMerdiven);
        DuvarX("Merdiven_Duvar_Guney", 5.95f, 8.65f, -3.075f, 0f, 6.2f, "Beton", gMerdiven);
        DuvarX("Merdiven_Kuzey_1", 5.95f, 6.8f, 9.075f, 0f, 6.2f, "Beton", gMerdiven);
        DuvarX("Merdiven_Kuzey_KapiUstu", 6.8f, 7.8f, 9.075f, 2.1f, 6.2f, "Beton", gMerdiven);
        DuvarX("Merdiven_Kuzey_2", 7.8f, 8.65f, 9.075f, 0f, 6.2f, "Beton", gMerdiven);
        Susle(Kutu("Korkuluk", new Vector3(8.45f, Kat * 0.5f + 0.9f, 3.5f), new Vector3(0.05f, 0.05f, uzunluk), "Metal_Gri", gMerdiven)).transform.rotation = Quaternion.Euler(aci, 0f, 0f);
        Kutu("Cikis_Levhasi_Kat", new Vector3(5.85f, Kat + 2.3f, -1.5f), new Vector3(0.03f, 0.25f, 0.8f), "Isikli_Yesil", gKoridor);
        Yazi("Cikis_Levhasi_Kat_Yazi", "ÇIKIŞ  >", new Vector3(5.83f, Kat + 2.3f, -1.5f), 90f, 0.016f, Color.white, gKoridor);
        Kutu("Merdiven_Levhasi", new Vector3(mx, Kat + 2.4f, -3.0f), new Vector3(1f, 0.25f, 0.03f), "Isikli_Yesil", gMerdiven);
        Yazi("Merdiven_Levhasi_Yazi", "MERDİVEN", new Vector3(mx, Kat + 2.4f, -2.975f), 180f, 0.014f, Color.white, gMerdiven);
        if (EkModel("Bina_Cikis_Levhasi", "Model_AcilLamba", new Vector3(mx, 2.3f, 8.97f), 180f, gMerdiven) == null)
        {
            Kutu("Bina_Cikis_Levhasi", new Vector3(mx, 2.4f, 9.0f), new Vector3(0.8f, 0.25f, 0.03f), "Isikli_Yesil", gMerdiven);
            Yazi("Bina_Cikis_Levhasi_Yazi", "ÇIKIŞ", new Vector3(mx, 2.4f, 8.975f), 0f, 0.016f, Color.white, gMerdiven);
        }

        // ---------------- Sokak (gece mahallesi, çok katlı komşu apartmanlar) ----------------
        zeminler.Add(Kutu("Kaldirim_BinaOnu", new Vector3(3f, 0.005f, 10.5f), new Vector3(32f, 0.03f, 2.8f), "Yol_Tasi", gDis));
        ToplanmaAlaniGorseli(new Vector3(mx, 0f, 16f), 4.4f, 0f, gDis);
        DisApartmanKur("Karsi_Apartman_1", new Vector3(-6f, 0f, 22f), 12f, 9f, 5, "Dis_Cephe_Gri", 180f, true, 301, gDis);
        DisApartmanKur("Karsi_Apartman_2", new Vector3(9f, 0f, 27f), 13f, 9f, 5, "Dis_Cephe_Krem", 180f, true, 302, gDis);
        DisApartmanKur("Yan_Apartman_Sol", new Vector3(-16f, 0f, 5f), 11f, 9f, 5, "Dis_Cephe", 90f, true, 303, gDis);
        DisApartmanKur("Yan_Apartman_Sag", new Vector3(20f, 0f, 9f), 11f, 9f, 4, "Dis_Cephe_Krem", -90f, true, 304, gDis);
        ModelUygula(Kutu("Park_Araba_1", new Vector3(1f, 0.6f, 11f), new Vector3(1.8f, 1.2f, 4f), "Mavi", gDis), "Model_Araba");
        ModelUygula(Kutu("Park_Araba_2", new Vector3(14f, 0.6f, 12f), new Vector3(1.8f, 1.2f, 4f), "Kirmizi", gDis), "Model_Araba2", 180f);
        ModelUygula(Silindir("Sokak_Direk_1", new Vector3(4f, 1.935f, 13f), 0.12f, 3.87f, "Metal_Koyu", gDis), "Model_SokakLambasi");
        ModelUygula(Silindir("Sokak_Direk_2", new Vector3(11f, 1.935f, 17f), 0.12f, 3.87f, "Metal_Koyu", gDis), "Model_SokakLambasi");
        Agac("Agac_1", new Vector3(-5.5f, 0f, 12.5f), gDis);
        Agac("Agac_2", new Vector3(13f, 0f, 20f), gDis);
        // Bina cephesinde X şeklinde çatlaklar (hasar tespiti sorusu için)
        GameObject c1 = Susle(Kutu("Catlak_X_1", new Vector3(6.5f, 4.2f, 9.16f), new Vector3(2.2f, 0.05f, 0.02f), "Siyah", gDis));
        c1.transform.rotation = Quaternion.Euler(0f, 0f, 35f);
        GameObject c2 = Susle(Kutu("Catlak_X_2", new Vector3(6.5f, 4.2f, 9.16f), new Vector3(2.2f, 0.05f, 0.02f), "Siyah", gDis));
        c2.transform.rotation = Quaternion.Euler(0f, 0f, -35f);

        // ---------------- Bölgeler (görünür Hayat Üçgeni + çalışma masası altı) ----------------
        GuvenliBolgeGorselliKur("GuvenliBolge_CalismaMasasiAlti", new Vector3(-1.1f, y0 + 0.39f, 4.6f), new Vector3(1.05f, 0.76f, 0.65f), false, gBolge);
        GuvenliBolgeGorselliKur("GuvenliBolge_HayatUcgeni_Yatak", new Vector3(-3.45f, y0 + 0.45f, 3.65f), new Vector3(0.95f, 0.9f, 1.45f), true, gBolge);
        BolgeYap("Merdiven_SarsintidaYasak", BolgeTuru.CikisKoridoru, new Vector3(mx, 3f, 3f), new Vector3(2.6f, 6f, 12f), gBolge);
        Bolge toplanma = BolgeYap("ToplanmaAlani", BolgeTuru.ToplanmaAlani, new Vector3(mx, 1.25f, 16f), new Vector3(4.4f, 2.5f, 4.4f), gBolge);

        // ---------------- Oyun sistemleri ----------------
        Kurulum k = SistemleriKur(3, new Vector3(-3.6f, y0, 2.6f), 20f);
        OyunYoneticisi oyun = k.oyun;
        oyun.hazirlikMesaji = "Gece yarısı (5 katlı apartman): Masadan L-demirle gardırobu sabitleyebilirsin. Güvenli alanlara bak!";
        oyun.depremMesaji = "DEPREM! Parlayan Hayat Üçgeni (yatak yanı) ya da çalışma masası altına girip ÇÖK (C). Merdivene koşma!";
        oyun.tahliyeMesaji = "Elektrikler kesildi, koridor dumanlı! Komodinden feneri al, komşuna yardım et, eğilerek merdivenden in.";
        oyun.artciVar = true;
        oyun.artciEnErken = 20f;
        oyun.artciEnGec = 40f;
        oyun.hazirlikSuresi = 18f;
        oyun.tahliyeSuresi = 180f;
        oyun.toplanmaAlani = toplanma;
        oyun.komsu = komsu;
        oyun.tahliyedeAcilacaklar = new HasarBolgesi[] { duman };
        oyun.tahliyedeGizlenecekler = new GameObject[] { abajur.gameObject, koridorLamba.gameObject };
        oyun.tahliyedeGorunecekler = new GameObject[] { komsuYazi };
        oyun.baslangicNoktalari = new Transform[]
        {
            Nokta("Baslangic_1", new Vector3(-3.6f, y0, 2.6f), 20f, k.sistem),
            Nokta("Baslangic_2", new Vector3(-4.0f, y0, 1.4f), 45f, k.sistem),
        };

        Gorev gSabitle = GorevEkle(k.sistem, "Gardırobu L-demirle sabitle", 1, false, 100,
            "Yatak odasındaki gardırobu L-demirle sabitledin",
            "Yatak odasındaki gardıroplar uyurken devrilmemesi için duvara sabitlenmelidir.");
        Gorev gFener = GorevEkle(k.sistem, "El fenerini fiziksel olarak al", 1, false, 100,
            "Karanlıkta önce el fenerini aldın",
            "Elektrik kesilebilir; yatağının yanında el feneri bulundur ve karanlıkta onu kullan.");
        Gorev gKomsu = GorevEkle(k.sistem, "Komşuna yardım et ve birlikte in", 2, true, 200,
            "Tekerlekli sandalyedeki komşunu yalnız bırakmadın",
            "Engelli, yaşlı ve çocuklara yardım et; asansör kullanmadan birlikte merdivenden tahliye ol.");
        oyun.gorevler = new Gorev[] { gSabitle, gFener, gKomsu };
        fener.almaGorevi = gFener;
        komsu.yardimGorevi = gKomsu;

        SabitlemeGorevYoneticisi aptSab = SabitlemeYoneticisiKur(k.sistem, gSabitle, 1);
        LDemirIstasyonuKur(new Vector3(-1.35f, y0 + 0.79f, 4.55f), 0f, 1, aptSab, gOda);
        SabitlemeYuvasiKur("Gardırop", new Vector3(-5.95f, y0 + 2.22f, 1.3f), 90f, gardiropRb, aptSab, gOda);
        GorevPanosuKur("Oda_Gorev_Panosu", new Vector3(-1.45f, y0 + 1.65f, 0.11f), 180f, gOda, gSabitle, gFener, gKomsu);

        EtkilesimNesnesi eKomsu = Etkilesim(komsuKok, "Komşuna yardım et", true, true);
        Bagla(eKomsu, komsu.YardimEt);
        UnityEventTools.AddBoolPersistentListener(eKomsu.secildiginde, komsuYazi.SetActive, false);

        CezaNesnesi asansorCeza = asansorButonu.AddComponent<CezaNesnesi>();
        asansorCeza.puanCezasi = 100;
        asansorCeza.uyari = "Depremden sonra ASANSÖR KULLANILMAZ! Elektrik kesilir, içinde mahsur kalırsın. Merdiveni kullan.";
        asansorCeza.karneOlayi = "Deprem sonrası asansörü kullanmaya çalıştın";
        asansorCeza.afadOnerisi = "Deprem ve yangında asansör kullanılmaz; her zaman merdiveni kullan.";
        EtkilesimNesnesi eAsansor = Etkilesim(asansorButonu, "Asansörü çağır", false, false);
        Bagla(eAsansor, asansorCeza.Uygula);

        oyun.soruPaneli = SoruPaneliKur(k.sistem,
            Soru("Binanın duvarlarında X şeklinde çatlaklar var. Eşyalarını almak için içeri girer misin?",
                "Evet, hızlıca girip çıkarım",
                "Hayır, yetkililer hasar tespiti yapıp izin verene kadar girmem",
                "Sadece zemin kata girerim", 1,
                "Hasarlı binaya, yetkililer hasar tespiti yapıp güvenli demeden girilmez; artçı sarsıntılar binayı yıkabilir."),
            Soru("Artçı sarsıntılar sürüyor. Toplanma alanında nerede beklersin?",
                "Binanın hemen dibinde, duvara yaslanarak",
                "Binalardan, direklerden ve elektrik tellerinden uzakta, açık alanda",
                "Arabamın içinde, binanın yanında", 1,
                "Artçılarda yıkılabilecek bina, direk ve tellerden uzak, açık bir alanda bekle."));
        oyun.telefonPaneli = TelefonPaneliKur(k.sistem);
        DepremiBagla(k);
    }
}
