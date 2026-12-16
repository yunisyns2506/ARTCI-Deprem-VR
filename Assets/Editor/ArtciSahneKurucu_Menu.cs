// =====================================================================
//  ARTÇI — ANA MENÜ
//  Level seçimi (kilitli/açık + yıldızlar), zorluk, oyun modu,
//  Deprem Karnesi ve ilerlemeyi sıfırlama.
// =====================================================================

using UnityEngine;

public static partial class ArtciSahneKurucu
{
    static void MenuSahnesiniKur()
    {
        Transform gIsik = Grup("--- ISIKLAR ---");
        Transform gPark = Grup("--- PARK ---");
        Transform gMenu = Grup("--- MENU ---");

        KatAyarla(0f, 3f);
        yuzeyler.Clear();
        disbukeyler.Clear();
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Scenes/Veri")) UnityEditor.AssetDatabase.CreateFolder("Assets/Scenes", "Veri");
        ArtciYapi.DosyaBaslat("Assets/Scenes/Veri/Menu_Aglar.asset");

        // ---------------- Çevre: apartmanların arasında mahalle parkı ----------------
        Material cim = Yuzey("Cimen", "Doku_Cim", 2.2f, new Color(0.62f, 0.66f, 0.55f), 1f, 0.5f), tas = Yuzey("OkulTas", "Doku_Kaldirim", 1.8f, new Color(0.80f, 0.80f, 0.80f), 1f, 0.7f);
        ZeminYap("Zemin_Park", cim, -60f, 60f, -50f, 60f, -0.03f, gPark);
        ZeminYap("Yol", tas, -3.2f, 3.2f, -14f, 6f, 0f, gPark);
        ZeminYap("Yol_Alistirma", tas, 3.2f, 12f, -3f, 6f, 0f, gPark);
        ZeminYap("Yol_Toplanma", tas, -13f, -3.2f, 1.5f, 11f, 0f, gPark);
        ToplanmaAlaniYap(new Vector3(-8.4f, 0f, 6.4f), 3.2f, Vector3.right, gPark);
        Color[] br = { new Color(0.94f, 0.87f, 0.74f), new Color(0.93f, 0.93f, 0.91f), new Color(0.84f, 0.62f, 0.42f), new Color(0.62f, 0.70f, 0.78f), new Color(0.88f, 0.78f, 0.60f) };
        float[,] bn = { { -26f, 30f, 180f, 5f }, { -8f, 33f, 180f, 4f }, { 10f, 32f, 180f, 5f }, { 28f, 30f, 180f, 6f }, { 36f, 6f, -90f, 5f }, { -36f, 6f, 90f, 5f }, { -14f, -32f, 0f, 5f }, { 12f, -33f, 0f, 4f } };
        for (int i = 0; i < bn.GetLength(0); i++) KomsuBina("Bina_" + i, new Vector3(bn[i, 0], 0f, bn[i, 1]), bn[i, 2], 15f, 11f, (int)bn[i, 3], Cephe("K" + i % 5, br[i % 5]), 400 + i, gPark);
        float[,] agac = { { -5.5f, -4f }, { 5.8f, -6f }, { 4.6f, 10f }, { -14f, 0f }, { 14f, 10f }, { -3.5f, 14f }, { -17f, 15f }, { 17f, -3f }, { 22f, 18f } };
        for (int i = 0; i < agac.GetLength(0); i++) EkModel("Agac_" + i, AgacModeli(i), new Vector3(agac[i, 0], 0f, agac[i, 1]), i * 67f, gPark).transform.localScale = Vector3.one * (0.80f + (i * 37 % 10) * 0.035f);
        for (int i = 0; i < 3; i++) EkModel("SokakLambasi_" + i, "Model_SokakLambasi", new Vector3(-3.6f, 0f, -10f + i * 9f), 90f, gPark);
        // Park bankları
        ArtciYapi bk = new ArtciYapi("Banklar", gPark, false);
        Material ah = Yuzey("ManavTahta", "Doku_Mese", 1.2f, new Color(0.72f, 0.56f, 0.38f), 0.7f, 0.6f), dm = Duz("CitDemiri", new Color(0.075f, 0.095f, 0.085f), 0.45f, 0.3f);
        foreach (Vector3 o in new[] { new Vector3(3.0f, 0f, -3.6f), new Vector3(3.0f, 0f, -8.2f) })
        {
            for (int i = 0; i < 4; i++) bk.Kutu(ah, o + new Vector3(-0.42f + i * 0.11f, 0.42f, -0.85f), o + new Vector3(-0.33f + i * 0.11f, 0.46f, 0.85f), 0.006f);
            for (int i = 0; i < 3; i++) bk.Kutu(ah, o + new Vector3(0.06f + i * 0.03f, 0.56f + i * 0.13f, -0.85f), o + new Vector3(0.09f + i * 0.03f, 0.66f + i * 0.13f, 0.85f), 0.006f);
            foreach (float z in new[] { -0.65f, 0.65f }) bk.Boru(dm, 0.02f, 8, ArtciYapi.Yuvarla(0.05f, o + new Vector3(-0.40f, 0f, z), o + new Vector3(-0.38f, 0.41f, z), o + new Vector3(0.05f, 0.40f, z), o + new Vector3(0.17f, 0.95f, z)));
            foreach (float z in new[] { -0.65f, 0.65f }) bk.Boru(dm, 0.02f, 8, o + new Vector3(0.02f, 0.40f, z), o + new Vector3(0.10f, 0f, z));
            bk.Carpisma(o + new Vector3(-0.15f, 0.25f, 0f), new Vector3(0.6f, 0.5f, 1.7f));
        }
        bk.Bitir();

        // ---------------- Başlık ----------------
        GameObject bz = new GameObject("BaslikZemini");
        bz.transform.SetParent(gMenu, false);
        PanelArka("Arka", bz.transform, new Vector3(0f, 2.62f, 2.6f), new Vector2(1.9f, 0.66f));
        Yazi("Baslik", "ARTÇI", new Vector3(0f, 2.78f, 2.6f), 0f, 0.04f, new Color(1f, 0.55f, 0.2f), gMenu);
        Yazi("AltBaslik", "Deprem ve Sonrası", new Vector3(0f, 2.43f, 2.6f), 0f, 0.016f, Color.white, gMenu);

        // ---------------- Ana panel ----------------
        GameObject kok = new GameObject("AnaMenu");
        kok.transform.position = new Vector3(0f, 1.55f, 2.4f);
        kok.transform.SetParent(gMenu, true);
        AnaMenuYoneticisi menu = kok.AddComponent<AnaMenuYoneticisi>();

        GameObject ana = new GameObject("AnaPanel");
        ana.transform.SetParent(kok.transform, false);
        menu.anaPanel = ana;
        PanelArka("Arka", ana.transform, Vector3.zero, new Vector2(1.9f, 1.32f));

        Vector2 levelBoyut = new Vector2(0.86f, 0.22f);
        Vector3[] levelYer =
        {
            new Vector3(-0.45f, 0.46f, 0f), new Vector3(0.45f, 0.46f, 0f),
            new Vector3(-0.45f, 0.2f, 0f), new Vector3(0.45f, 0.2f, 0f),
        };
        menu.levelButonlari = new EtkilesimNesnesi[4];
        for (int i = 0; i < 4; i++)
        {
            EtkilesimNesnesi b = Buton("Level_" + (i + 1), Ilerleme.LevelBasliklari[i + 1].ToUpper(), ana.transform, levelYer[i], levelBoyut, RenkTuruncu, 0.0095f);
            BaglaSayi(b, menu.LevelSec, i + 1);
            menu.levelButonlari[i] = b;
        }

        Vector2 kucuk = new Vector2(0.86f, 0.13f);
        menu.zorlukButonu = Buton("Zorluk", "ZORLUK: NORMAL", ana.transform, new Vector3(-0.45f, -0.03f, 0f), kucuk, RenkMavi, 0.009f);
        menu.modButonu = Buton("Mod", "MOD: VR GÖZLÜK", ana.transform, new Vector3(0.45f, -0.03f, 0f), kucuk, RenkMavi, 0.009f);
        menu.karneButonu = Buton("Karne", "DEPREM KARNESİ", ana.transform, new Vector3(-0.45f, -0.19f, 0f), kucuk, RenkYesil, 0.009f);
        menu.sifirlaButonu = Buton("Sifirla", "İLERLEMEYİ SIFIRLA", ana.transform, new Vector3(0.45f, -0.19f, 0f), kucuk, RenkGri, 0.009f);
        EtkilesimNesnesi alistirmaButonu = Buton("Alistirma", "ALIŞTIRMA (ilk kez oynayanlar)", ana.transform, new Vector3(-0.45f, -0.35f, 0f), kucuk, RenkTuruncu, 0.0075f);
        EtkilesimNesnesi cik = Buton("Cikis", "ÇIKIŞ", ana.transform, new Vector3(0.45f, -0.35f, 0f), kucuk, RenkKirmizi, 0.009f);
        Bagla(menu.zorlukButonu, menu.ZorlukDegistir);
        Bagla(menu.modButonu, menu.ModDegistir);
        Bagla(menu.karneButonu, menu.KarneAc);
        Bagla(menu.sifirlaButonu, menu.Sifirla);
        Bagla(cik, menu.Cik);
        menu.bilgiYazisi = YerelYazi("Bilgi", "", ana.transform, new Vector3(0f, -0.52f, 0f), 0.0065f, new Color(0.85f, 0.88f, 0.95f), TextAnchor.MiddleCenter);

        // ---------------- Karne paneli ----------------
        GameObject karne = new GameObject("KarnePaneli");
        karne.transform.SetParent(kok.transform, false);
        menu.karnePaneli = karne;
        PanelArka("Arka", karne.transform, new Vector3(0f, 0.05f, 0f), new Vector2(2.1f, 1.65f));
        menu.karneYazisi = YerelYazi("KarneYazisi", "DEPREM KARNESİ", karne.transform, new Vector3(-0.98f, 0.82f, 0f), 0.0055f, Color.white, TextAnchor.UpperLeft);
        EtkilesimNesnesi geri = Buton("Geri", "GERİ", karne.transform, new Vector3(0f, -0.66f, 0f), new Vector2(0.4f, 0.11f), RenkMavi, 0.009f);
        Bagla(geri, menu.KarneKapat);
        karne.SetActive(false);   // editörde de ana panelin üstüne binmesin

        // ---------------- Nasıl oynanır (sağda) ----------------
        GameObject yardim = new GameObject("NasilOynanir");
        yardim.transform.position = new Vector3(1.85f, 1.55f, 2.0f);
        yardim.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
        yardim.transform.SetParent(gMenu, true);
        PanelArka("Arka", yardim.transform, Vector3.zero, new Vector2(1.0f, 1.0f));
        YerelYazi("Yazi",
            "NASIL OYNANIR?\n\n" +
            "VR GÖZLÜK\n" +
            "Yan tuş (kavrama): seç / tut\n" +
            "Tetik: tuttuğun aleti kullan\n" +
            "X: yakındakilere seslen\n" +
            "Sol çubuk: yürü\n" +
            "Sağ çubuk: ışınlan / dön\n" +
            "Çömelmek için gerçekten eğil\n\n" +
            "MASAÜSTÜ\n" +
            "WASD yürü, fareyle bak\n" +
            "E al / aç / tutun, sol tık kullan\n" +
            "F seslen, C eğil, Q bırak",
            yardim.transform, new Vector3(0f, 0.44f, 0f), 0.0068f, Color.white, TextAnchor.UpperCenter);

        GameObject ekip = new GameObject("Ekip");
        ekip.transform.position = new Vector3(-1.85f, 1.55f, 2.0f);
        ekip.transform.rotation = Quaternion.Euler(0f, -35f, 0f);
        ekip.transform.SetParent(gMenu, true);
        PanelArka("Arka", ekip.transform, Vector3.zero, new Vector2(1.0f, 1.0f));
        YerelYazi("Yazi",
            "GRUP 6\n\n" +
            "Yunis Teymurlu\n" +
            "Sabri Duruk\n" +
            "Batouchan Rıza\n\n" +
            "Sanal Gerçeklik Dersi\n" +
            "Uludağ Üniversitesi\n" +
            "Bilgisayar Mühendisliği",
            ekip.transform, new Vector3(0f, 0.4f, 0f), 0.0078f, Color.white, TextAnchor.UpperCenter);

        // ---------------- Alıştırma alanı (sağda) ----------------
        Transform gAlistirma = Grup("--- ALISTIRMA ---");
        GameObject alistirmaKok = new GameObject("AlistirmaYoneticisi");
        alistirmaKok.transform.SetParent(gAlistirma, false);
        AlistirmaYoneticisi alistirma = alistirmaKok.AddComponent<AlistirmaYoneticisi>();
        alistirma.baslangicNoktasi = Nokta("Alistirma_Baslangic", new Vector3(8f, 0f, -1.2f), 0f, gAlistirma);
        alistirma.menuNoktasi = Nokta("Menu_Noktasi", Vector3.zero, 0f, gAlistirma);

        Susle(Silindir("Hedef_Daire", new Vector3(8f, 0.012f, 0.9f), 1.6f, 0.02f, "Yesil", gAlistirma));
        alistirma.hedefDaire = Nokta("Hedef_Daire_Merkez", new Vector3(8f, 0f, 0.9f), 0f, gAlistirma);
        alistirma.daireYaricapi = 0.8f;

        GameObject kmd = SabitEsya("Model_Komodin", new Vector3(6.4f, 0f, 2.4f), 180f, gAlistirma);
        float kust = 0f;
        foreach (Renderer rr in kmd.GetComponentsInChildren<Renderer>()) kust = Mathf.Max(kust, rr.bounds.max.y);
        alistirma.fener = FenerKur(new Vector3(6.4f, kust + 0.03f, 2.4f), 0f, gAlistirma);
        Yazi("Fener_Etiket", "EL FENERİ", new Vector3(6.4f, kust + 0.3f, 2.4f), 0f, 0.006f, Color.white, gAlistirma);

        SabitEsya("Model_YemekMasasi", new Vector3(9.9f, 0f, 2.4f), 0f, gAlistirma);
        alistirma.masaAlti = BolgeYap("Egilme_Masasi_Alti", BolgeTuru.GuvenliBolge, new Vector3(9.9f, 0.37f, 2.4f), new Vector3(1.4f, 0.72f, 0.75f), gAlistirma);

        Kutu("Buton_Ayagi", new Vector3(8f, 0.5f, 3.4f), new Vector3(0.35f, 1.0f, 0.35f), "Metal_Gri", gAlistirma);
        GameObject butonYeri = new GameObject("Buton_Yeri");
        butonYeri.transform.position = new Vector3(8f, 1.12f, 3.35f);
        butonYeri.transform.SetParent(gAlistirma, true);
        EtkilesimNesnesi bas = Buton("Alistirma_Butonu", "BAS", butonYeri.transform, Vector3.zero, new Vector2(0.3f, 0.16f), RenkYesil, 0.012f);
        Bagla(bas, alistirma.ButonaBasildi);

        GameObject tabela = new GameObject("Alistirma_Tabelasi");
        tabela.transform.position = new Vector3(8f, 2.05f, 4.6f);
        tabela.transform.SetParent(gAlistirma, true);
        PanelArka("Arka", tabela.transform, Vector3.zero, new Vector2(2.1f, 1.15f));
        alistirma.tabela = YerelYazi("Yonerge", "ALIŞTIRMA ALANI", tabela.transform, new Vector3(0f, 0.5f, 0f), 0.0085f, Color.white, TextAnchor.UpperCenter);
        EtkilesimNesnesi geriDon = Buton("Menuye_Don", "MENÜYE DÖN", tabela.transform, new Vector3(0f, -0.72f, 0f), new Vector2(0.6f, 0.14f), RenkMavi, 0.01f);
        Bagla(geriDon, alistirma.MenuyeDon);
        GameObject tamam = Yazi("Tamam_Yazisi", "TEBRİKLER!", new Vector3(8f, 2.95f, 4.6f), 0f, 0.03f, new Color(0.45f, 0.95f, 0.5f), gAlistirma);
        tamam.SetActive(false);
        alistirma.tamamIsareti = tamam;

        Bagla(alistirmaButonu, alistirma.Baslat);

        SistemleriKur(0, Vector3.zero, 0f);

        GunduzIsigi(gIsik, 24f);
        YansimaKur("Yansima_Park", new Vector3(-30f, -0.5f, -26f), new Vector3(30f, 14f, 26f), 1f, gIsik);
        SondaHacmi(gIsik, "SondaHacmi_Park", new Vector3(0f, 2f, 1f), new Vector3(34f, 4.5f, 30f), 1, 2);
        SondaHacmi(gIsik, "SondaHacmi_Dis", new Vector3(0f, 9f, 0f), new Vector3(120f, 20f, 90f), 2, 3);
        IsikHaritasiAyari();
    }
}
