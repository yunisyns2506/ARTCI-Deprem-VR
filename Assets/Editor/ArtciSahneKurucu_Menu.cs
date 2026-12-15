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

        AtmosferKur(AtmosferTuru.Gunduz, gIsik, new Vector3(0f, 3f, 2f), new Vector3(36f, 18f, 36f));
        Gunes(gIsik, 1.75f, new Color(1f, 0.94f, 0.84f), new Vector3(35f, -40f, 0f));

        // ---------------- Çevre: çok katlı Türk apartmanlarıyla çevrili mahalle parkı ----------------
        zeminler.Add(Kutu("Zemin_Park", new Vector3(0f, -0.06f, 4f), new Vector3(54f, 0.1f, 54f), "Cim", gPark));
        Susle(Kutu("Yol", new Vector3(0f, -0.005f, 0f), new Vector3(2f, 0.02f, 12f), "Yol_Tasi", gPark));
        ToplanmaAlaniGorseli(new Vector3(-6f, 0f, 6f), 4f, 0f, gPark);
        DisApartmanKur("Bina_1", new Vector3(-13f, 0f, 17f), 11f, 9f, 5, "Dis_Cephe_Krem", 180f, false, 401, gPark);
        DisApartmanKur("Bina_2", new Vector3(0f, 0f, 22f), 13f, 9f, 4, "Dis_Cephe", 180f, false, 402, gPark);
        DisApartmanKur("Bina_3", new Vector3(13f, 0f, 17f), 11f, 9f, 5, "Dis_Cephe_Gri", 180f, false, 403, gPark);
        DisApartmanKur("Bina_4", new Vector3(18f, 0f, 4f), 10f, 8f, 4, "Dis_Cephe_Krem", -90f, false, 404, gPark);
        float[,] agac = { { -4f, -3f }, { 5f, -2f }, { 7f, 7f }, { -9f, 1f }, { 9f, 12f } };
        for (int i = 0; i < agac.GetLength(0); i++)
            Agac("Agac_" + (i + 1), new Vector3(agac[i, 0], 0f, agac[i, 1]), gPark);

        // ---------------- Başlık ----------------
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
            "Sol çubuk: yürü\n" +
            "Sağ çubuk: ışınlan / dön\n" +
            "Çömelmek için gerçekten eğil\n\n" +
            "MASAÜSTÜ\n" +
            "WASD yürü, sağ tık bak\n" +
            "Sol tık seç, E al, F kullan\n" +
            "Q bırak, C eğil, Esc menü",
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

        SaglamMasa("Fener_Masasi", new Vector3(6.6f, 0f, 2.4f), 1.0f, 0.6f, "Ahsap_Acik", gAlistirma);
        alistirma.fener = FenerKur(new Vector3(6.6f, 0.82f, 2.4f), 0f, gAlistirma);
        Yazi("Fener_Etiket", "EL FENERİ", new Vector3(6.6f, 1.05f, 2.4f), 0f, 0.006f, Color.white, gAlistirma);

        SaglamMasa("Egilme_Masasi", new Vector3(9.4f, 0f, 2.4f), 1.4f, 0.8f, "Kirmizi", gAlistirma);
        alistirma.masaAlti = BolgeYap("Egilme_Masasi_Alti", BolgeTuru.GuvenliBolge, new Vector3(9.4f, 0.37f, 2.4f), new Vector3(1.24f, 0.72f, 0.64f), gAlistirma);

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
    }
}
