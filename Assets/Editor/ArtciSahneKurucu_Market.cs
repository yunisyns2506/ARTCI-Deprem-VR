// =====================================================================
//  ARTÇI — Level 3: MARKET (mahalle süpermarketi)
//  "Raflardan uzaklaş, kalabalığa uyma, öbür çıkışı bul."
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Bosluk = ArtciYapi.Bosluk;

public static partial class ArtciSahneKurucu
{
    static readonly float[] MRaf = { -8.6f, -5.8f, -3.0f, -0.2f, 2.6f };
    static readonly int[] MSol = { 4, 1, 3, 2, 5 }, MSag = { 0, 3, 2, 4, 5 };

    static void MarketSahnesiniKur()
    {
        KatAyarla(0f, 3.6f);
        yuzeyler.Clear();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Veri")) AssetDatabase.CreateFolder("Assets/Scenes", "Veri");
        disbukeyler.Clear();
        ArtciYapi.DosyaBaslat("Assets/Scenes/Veri/Market_Aglar.asset");
        Transform gBina = Grup("--- BINA ---"), gDis = Grup("--- DIS CEVRE ---"), gEsya = Grup("--- ESYALAR ---"), gKisi = Grup("--- KISILER ---");
        Transform gEfekt = Grup("--- EFEKTLER ---"), gIsik = Grup("--- ISIKLAR ---"), gBolge = Grup("--- BOLGELER ---");

        Kurulum k = SistemleriKur(3, new Vector3(-4.4f, 0.02f, -1.4f), 0f);
        OyunYoneticisi oyun = k.oyun;
        oyun.hazirlikSuresi = 90f;
        oyun.hazirlikOynama = 20f;
        oyun.sureGizli = true;
        oyun.tahliyeSuresi = 240f;
        oyun.disariKacmakYasak = false;
        oyun.artciVar = true;
        oyun.artciEnErken = 60f;
        oyun.artciEnGec = 85f;
        oyun.hazirlikMesaji = "Alışveriştesin. İstediğini sepetine koy; bu arada acil çıkışın yerini öğren.";
        oyun.depremMesaji = "DEPREM! Uzun rafların arasından çık, dondurma dolabının yanına çök!";
        oyun.tahliyeMesaji = "Elektrik kesildi, ön kapı sıkıştı. Seslere kulak ver, arka çıkıştan çık.";
        k.deprem.enAzSure = 15f;
        k.deprem.enCokSure = 18f;
        k.deprem.oncuSure = 3.5f;
        k.deprem.saniyedeHasar = 3.5f;

        GameObject so = new GameObject("MarketSenaryosu");
        so.transform.SetParent(k.sistem, false);
        MarketSenaryosu s = so.AddComponent<MarketSenaryosu>();
        s.seslenme = so.AddComponent<Seslenme>();
        s.oyun = oyun;
        s.gCikis = GorevEkle(k.sistem, "Yeşil acil çıkış levhasını bul", 1, false, "Deprem olmadan ikinci çıkışı öğrendin", "Kalabalık yerlere girince ana kapıdan başka bir çıkış daha öğren.");
        s.gKalabalik = GorevEkle(k.sistem, "Ön kapıya yığılanlara arka çıkışı söyle", 1, false, "Kalabalığı arka çıkışa yönlendirdin", "Herkes geldiği kapıya yığılır. Sakin bir sesle boş çıkışı göster.");
        s.gSikisan = GorevEkle(k.sistem, "Rafın altında kalana yardım çağır", 1, false, "Yardım çağırıp rafı birlikte kaldırdınız", "Ağır eşyayı tek başına kaldırma; en az iki kişi, aynı anda kaldırın.");
        s.gCocuk = GorevEkle(k.sistem, "Kaybolan çocuğu bul", 1, false, "Kaybolan Ali'yi bulup yanına aldın", "Çocuklar korkunca saklanır. Sakin bir sesle seslen, dinle, yanından ayırma.");
        s.gCikis.hazirlikta = true;
        UrunDeposuKur(so);
        oyun.gorevler = new[] { s.gCikis, s.gKalabalik, s.gSikisan, s.gCocuk };

        MarketMimari(s, gBina);
        MarketRaflar(s, gEsya);
        MarketEsya(s, gEsya, gBolge);
        MarketCevre(gDis);

        // ---------------- Kişiler ----------------
        s.gorevli = InsanKoy("Male_Adult_06", "Murat (görevli)", new Vector3(4.6f, 0f, 5.6f), 180f, gKisi);
        s.kasiyer = InsanKoy("Female_Adult_12", "Kasiyer", new Vector3(2.15f, 0f, -5.75f), -90f, gKisi);
        s.anne = InsanKoy("Female_Adult_17", "Ayşe", new Vector3(1.3f, 0f, -0.9f), 90f, gKisi);
        s.cocuk = InsanKoy("Male_Child_01", "Ali", new Vector3(1.5f, 0f, -1.9f), 60f, gKisi);
        s.cocuk.GetComponent<CapsuleCollider>().radius = 0.14f;
        s.sikisan = InsanKoy("Male_Adult_16", "Hasan Amca", new Vector3(-1.45f, 0f, 4.95f), 180f, gKisi);
        s.cakmakci = InsanKoy("Male_Adult_10", "Emre", new Vector3(-1.5f, 0f, 1.2f), 90f, gKisi);
        s.kalabalik = new[]
        {
            InsanKoy("Male_Adult_04", "Kerem", new Vector3(-9.9f, 0f, 0.4f), 90f, gKisi), InsanKoy("Female_Adult_01", "Elif", new Vector3(-9.8f, 0f, 3.1f), 90f, gKisi),
            InsanKoy("Male_Adult_17", "Arda", new Vector3(-1.1f, 0f, -5.2f), 90f, gKisi), InsanKoy("Female_Adult_08", "Zeynep", new Vector3(-0.2f, 0f, -3.8f), 60f, gKisi)
        };

        ToplanmaAlaniYap(new Vector3(22f, 0f, 3f), 3.4f, Vector3.left, gBolge);
        s.toplanma = BolgeYap("ToplanmaAlani", BolgeTuru.ToplanmaAlani, new Vector3(22f, 1.2f, 3f), new Vector3(12f, 3f, 12f), gBolge);

        List<Vector3> yn = new List<Vector3>();
        foreach (float x in new[] { -10.1f, -7.2f, -4.4f, -1.6f, 1.2f, 3.9f }) { yn.Add(new Vector3(x, 0f, -3.5f)); yn.Add(new Vector3(x, 0f, 5.7f)); yn.Add(new Vector3(x, 0f, 1f)); }
        yn.AddRange(new[] { new Vector3(-6f, 0f, -6.2f), new Vector3(-5.6f, 0f, -4.2f), new Vector3(3.9f, 0f, -6.6f), new Vector3(8.9f, 0f, -2.4f), new Vector3(8.9f, 0f, 1f), new Vector3(8.9f, 0f, 5.6f), new Vector3(6.6f, 0f, 5.6f), new Vector3(8f, 0f, 6.6f),
            new Vector3(8f, 0f, 7.2f), new Vector3(8.9f, 0f, -4.4f), new Vector3(10.4f, 0f, -4.4f), new Vector3(6.6f, 0f, -4.4f), new Vector3(0.3f, 0f, -7.2f), new Vector3(-2.4f, 0f, -7.2f), new Vector3(5.2f, 0f, 3.7f), new Vector3(5.2f, 0f, -2.6f) });
        s.yolNoktalari = yn.ToArray();

        MarketDepremIzleri(k, s, gEfekt);
        DepremiBagla(k);
        MarketIsigi(s, gIsik);
    }

    // =================================================================
    static void MarketMimari(MarketSenaryosu s, Transform g)
    {
        Material ic = Boya("MarketIc", new Color(0.93f, 0.93f, 0.90f)), cep = Cephe("Market", new Color(0.90f, 0.88f, 0.83f)), sup = Yuzey("OkulSupurgelik", "Doku_Granit", 2.3f, new Color(0.34f, 0.33f, 0.32f), 0.2f, 0.9f);
        Material alu = Duz("AluminyumKoyu", new Color(0.13f, 0.14f, 0.15f), 0.55f, 0.6f), depo = Boya("DepoIc", new Color(0.78f, 0.77f, 0.73f)), silme = Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f);
        Material seramik = Yuzey("MarketSeramik", "Doku_Granit", 2.4f, new Color(0.84f, 0.83f, 0.80f), 0.15f, 1.05f), beton = BetonY();
        const float T = 3.6f, U = 4.4f;
        ArtciYapi d = new ArtciYapi("Duvarlar", g, true);
        Bosluk[] vit = { new Bosluk(-11.4f, -7.6f, 0.25f, 2.9f), new Bosluk(-7.0f, -5.0f, 0f, 2.45f), new Bosluk(-4.4f, -0.4f, 0.25f, 2.9f), new Bosluk(0.2f, 4.2f, 0.25f, 2.9f) };
        Bosluk dk = new Bosluk(7.2f, 8.8f, 0f, 2.3f), ck = new Bosluk(11.0f, 12.0f, 0f, 2.15f);
        d.Duvar(true, -12f, 12f, -8.15f, 0.30f, 0f, U, cep, ic, silme, vit);
        d.Duvar(false, -8f, 8f, -12.15f, 0.30f, 0f, U, cep, ic, ic);
        d.Duvar(false, -8f, 8f, 12.15f, 0.30f, 0f, U, ic, cep, ic);
        d.Duvar(true, -12.3f, 4f, 8.15f, 0.30f, 0f, U, ic, cep, ic);
        d.Duvar(true, 4f, 12f, 8.15f, 0.30f, 0f, U, ic, depo, ic, dk);
        d.Duvar(false, 8.3f, 14.3f, 3.85f, 0.30f, 0f, U, cep, depo, ic);
        d.Duvar(false, 8.0f, 14.3f, 12.15f, 0.30f, 0f, U, depo, cep, silme, ck);
        d.Duvar(true, 3.7f, 12.3f, 14.15f, 0.30f, 0f, U, depo, cep, ic);
        d.Bitir();
        ArtciYapi kb = new ArtciYapi("Koseler", g, false);
        foreach (Vector3 p in new[] { new Vector3(-12.15f, 0f, -8.15f), new Vector3(12.15f, 0f, -8.15f) }) kb.Kutu(cep, p + new Vector3(-0.155f, 0f, -0.155f), p + new Vector3(0.155f, U, 0.155f));
        kb.Kutu(silme, new Vector3(-12.45f, U - 0.05f, -8.45f), new Vector3(12.45f, U + 0.12f, 8.45f), 0.02f);
        kb.Kutu(silme, new Vector3(3.55f, U - 0.04f, 8.2f), new Vector3(12.45f, U + 0.11f, 14.45f), 0.02f);
        kb.Supurgelik(sup, null, true, 4f, 12f, 8f, -1, 0f, T, false, dk);
        kb.Supurgelik(sup, null, false, -8f, 8f, 12f, -1, 0f, T, false);
        kb.Bitir();

        ZeminYap("Zemin_Market", seramik, -12f, 12f, -8f, 8f, 0f, g);
        ZeminYap("Zemin_Depo", beton, 4f, 12f, 8f, 14f, 0f, g);
        Material tv = Yuzey("AsmaTavan", "Doku_DuvarBoya", 3f, new Color(0.88f, 0.88f, 0.87f), 0.2f, 0.4f), der = Duz("AsmaTavanCita", new Color(0.80f, 0.80f, 0.79f), 0.35f);
        ArtciYapi t = new ArtciYapi("Tavan", g, true);
        t.Dortgen(tv, new Vector3(-12f, T, -8f), new Vector3(12f, T, -8f), new Vector3(12f, T, 8f), new Vector3(-12f, T, 8f), Vector3.down);
        t.Dortgen(beton, new Vector3(4f, T, 8f), new Vector3(12f, T, 8f), new Vector3(12f, T, 14f), new Vector3(4f, T, 14f), Vector3.down);
        t.Bitir();
        ArtciYapi ct = new ArtciYapi("TavanCitalari", g, true);
        for (float x = -11.4f; x < 12f; x += 1.2f) ct.Kutu(der, new Vector3(x - 0.012f, T - 0.006f, -8f), new Vector3(x + 0.012f, T + 0.01f, 8f));
        for (float z = -7.4f; z < 8f; z += 0.6f) ct.Kutu(der, new Vector3(-12f, T - 0.0055f, z - 0.012f), new Vector3(12f, T + 0.01f, z + 0.012f));
        ct.Bitir(false, false);

        // Vitrin
        List<KirilanCam> cam = new List<KirilanCam>();
        for (int i = 0; i < vit.Length; i++)
        {
            if (i == 1) continue;
            ArtciYapi p = new ArtciYapi("Dograma_Vitrin_" + i, g, false);
            cam.Add(PencereYap("Vitrin_" + i, p, true, vit[i].a0, vit[i].a1, vit[i].y0, vit[i].y1, -8.15f, 0.30f, -1, 3, false, true, g));
            SondaNoktasi(p.Bitir(), new Vector3((vit[i].a0 + vit[i].a1) * 0.5f, 1.6f, -7.2f));
        }
        s.camlar = cam.ToArray();

        // Sürgülü ön kapı: raydan çıkmış, 20 cm aralık kalmış
        ArtciYapi k = new ArtciYapi("SurguluKapi", g, false);
        k.Kutu(alu, new Vector3(-7f, 2.28f, -8.12f), new Vector3(-5f, 2.45f, -7.92f), 0.005f);
        foreach (float x in new[] { -7f, -5.06f }) k.Kutu(alu, new Vector3(x, 0f, -8.10f), new Vector3(x + 0.06f, 2.3f, -7.98f), 0.004f);
        foreach (float x in new[] { -6.92f, -5.92f })
        {
            k.Kutu(alu, new Vector3(x, 0.01f, -8.06f), new Vector3(x + 0.05f, 2.28f, -8.02f), 0.003f);
            k.Kutu(alu, new Vector3(x + 0.80f, 0.01f, -8.06f), new Vector3(x + 0.85f, 2.28f, -8.02f), 0.003f);
            k.Kutu(alu, new Vector3(x + 0.05f, 0.01f, -8.06f), new Vector3(x + 0.80f, 0.11f, -8.02f), 0.003f);
            k.Kutu(alu, new Vector3(x + 0.05f, 2.20f, -8.06f), new Vector3(x + 0.80f, 2.28f, -8.02f), 0.003f);
            k.Kutu(PencereCami(), new Vector3(x + 0.05f, 0.11f, -8.045f), new Vector3(x + 0.80f, 2.20f, -8.035f));
        }
        k.Carpisma(new Vector3(-6f, 1.2f, -8.04f), new Vector3(2f, 2.4f, 0.12f));
        k.Bitir();
        Yazi("KapiYazi", "OTOMATİK KAPI", new Vector3(-6f, 2.365f, -7.91f), 180f, 0.012f, new Color(0.85f, 0.86f, 0.87f), g);
        ArtciYapi tb = new ArtciYapi("Tabela", g, false);
        tb.Kutu(Duz("TabelaKirmizi", new Color(0.66f, 0.07f, 0.06f), 0.5f), new Vector3(-11.6f, 3.15f, -8.55f), new Vector3(4.6f, 4.05f, -8.30f), 0.02f);
        tb.Bitir();
        Yazi("TabelaYazi", "GÜNCE MARKET", new Vector3(-3.5f, 3.6f, -8.565f), 0f, 0.12f, new Color(0.95f, 0.94f, 0.90f), g);

        // Kapı eşikleri
        Material esik = Yuzey("OkulSupurgelik", "Doku_Granit", 2.3f, new Color(0.34f, 0.33f, 0.32f), 0.2f, 0.9f);
        ArtciYapi es = new ArtciYapi("Esikler", g, false);
        es.Kutu(esik, new Vector3(-7f, -0.05f, -8.34f), new Vector3(-5f, 0.004f, -7.98f));
        es.Kutu(esik, new Vector3(7.2f, -0.05f, 7.98f), new Vector3(8.8f, 0.004f, 8.32f));
        es.Kutu(esik, new Vector3(11.98f, -0.05f, 11.0f), new Vector3(12.34f, 0.004f, 12.0f));
        es.Bitir();

        // Vitrin tentesi: güneşi keser
        ArtciYapi te = new ArtciYapi("Tente", g, false);
        Material tk = Duz("TenteKumas", new Color(0.50f, 0.07f, 0.06f), 0.12f), tb2 = Duz("TenteAcik", new Color(0.82f, 0.80f, 0.74f), 0.12f);
        foreach (Vector2 v in new[] { new Vector2(-11.6f, -7.3f), new Vector2(-4.7f, 4.5f) })
        {
            int n = Mathf.RoundToInt((v.y - v.x) / 0.46f);
            for (int i = 0; i < n; i++)
            {
                float x0 = Mathf.Lerp(v.x, v.y, i / (float)n), x1 = Mathf.Lerp(v.x, v.y, (i + 1f) / n);
                Material mm = i % 2 == 0 ? tk : tb2;
                Vector3 a0 = new Vector3(x0, 3.12f, -8.31f), a1 = new Vector3(x1, 3.12f, -8.31f), b1 = new Vector3(x1, 2.62f, -9.85f), b0 = new Vector3(x0, 2.62f, -9.85f);
                te.Dortgen(mm, a0, a1, b1, b0, new Vector3(0f, 1f, -0.3f)); te.Dortgen(mm, a0, a1, b1, b0, new Vector3(0f, -1f, 0.3f));
                Vector3 sk = Vector3.down * 0.20f;
                te.Dortgen(mm, b0, b1, b1 + sk, b0 + sk, Vector3.back); te.Dortgen(mm, b0, b1, b1 + sk, b0 + sk, Vector3.forward);
            }
            te.Boru(alu, 0.018f, 8, new Vector3(v.x, 2.62f, -9.84f), new Vector3(v.y, 2.62f, -9.84f));
            foreach (float x in new[] { v.x + 0.02f, v.y - 0.02f }) te.Boru(alu, 0.014f, 8, new Vector3(x, 2.45f, -8.31f), new Vector3(x, 2.62f, -9.84f));
        }
        te.Bitir();

        // Yan cephe: ayaklar, kırmızı kuşak, klima
        ArtciYapi yc = new ArtciYapi("YanCephe", g, false);
        Material kus = Duz("TabelaKirmizi", new Color(0.66f, 0.07f, 0.06f), 0.5f), soba = Cephe("MarketSubasman", new Color(0.46f, 0.44f, 0.41f));
        yc.Kutu(kus, new Vector3(12.30f, 3.15f, -8.3f), new Vector3(12.34f, 3.55f, 14.3f), 0.005f);
        yc.Kutu(soba, new Vector3(12.30f, 0f, -8.3f), new Vector3(12.35f, 0.5f, 10.9f), 0.005f);
        yc.Kutu(soba, new Vector3(12.30f, 0f, 12.1f), new Vector3(12.35f, 0.5f, 14.3f), 0.005f);
        for (int i = 0; i < 6; i++) { float z = -8.1f + i * 3.75f; yc.Kutu(cep, new Vector3(12.30f, 0f, z - 0.18f), new Vector3(12.42f, 4.3f, z + 0.18f), 0.01f); }
        yc.Kutu(Duz("CelikKapi", new Color(0.46f, 0.50f, 0.53f), 0.4f, 0.2f), new Vector3(12.30f, 2.35f, 10.75f), new Vector3(13.15f, 2.42f, 12.25f), 0.01f);
        yc.Bitir();
        Yazi("YanYazi", "GÜNCE MARKET", new Vector3(12.36f, 3.35f, 1.2f), -90f, 0.04f, new Color(0.95f, 0.94f, 0.90f), g);
        foreach (float z in new[] { -2.6f, 4.9f }) ArtciYapi.Duragan(EkModel("Klima", "Model_KlimaDis", new Vector3(12.55f, 2.2f, z), 90f, g));

        // Depo kapısı (açık çift kanat) ve acil çıkış
        ArtciYapi dp = new ArtciYapi("DepoKapisi", g, false);
        Material gri = Duz("CelikKapi", new Color(0.46f, 0.50f, 0.53f), 0.4f, 0.2f);
        foreach (float x in new[] { 7.2f, 8.74f }) dp.Kutu(alu, new Vector3(x, 0f, 7.98f), new Vector3(x + 0.06f, 2.3f, 8.32f), 0.004f);
        dp.Kutu(alu, new Vector3(7.2f, 2.24f, 7.98f), new Vector3(8.8f, 2.3f, 8.32f), 0.004f);
        foreach (float x in new[] { 7.21f, 8.75f }) dp.Kutu(gri, new Vector3(x, 0.02f, 8.33f), new Vector3(x + 0.04f, 2.23f, 9.03f), 0.004f);
        dp.Bitir();
        GameObject lv = EkModel("CikisLevhasi", "Model_AcilLamba", new Vector3(8f, 2.55f, 7.98f), 180f, g);
        ArtciYapi.Duragan(lv);
        s.cikisLevhasi = lv.transform;
        ArtciYapi.Duragan(EkModel("CikisLevhasi2", "Model_AcilLamba", new Vector3(11.98f, 2.4f, 11.5f), -90f, g));

        Transform m = Bos("AcilKapi", g, new Vector3(12.1f, 0f, 12.0f), Quaternion.identity);
        ArtciYapi ak = new ArtciYapi("AcilKapiAgi", m, false);
        ak.Kutu(Duz("AcilKapiKirmizi", new Color(0.60f, 0.10f, 0.08f), 0.4f, 0.1f), new Vector3(-0.025f, 0.01f, -0.97f), new Vector3(0.025f, 2.13f, -0.01f), 0.004f);
        ak.Boru(Celik(), 0.016f, 10, ArtciYapi.Yuvarla(0.03f, new Vector3(-0.025f, 1.02f, -0.88f), new Vector3(-0.09f, 1.02f, -0.88f), new Vector3(-0.09f, 1.02f, -0.10f), new Vector3(-0.025f, 1.02f, -0.10f)));
        ak.Carpisma(new Vector3(0f, 1.07f, -0.49f), new Vector3(0.06f, 2.14f, 0.96f));
        ak.Bitir(true);
        YerelYazi("Yazi", "ACİL ÇIKIŞ\nİterek aç", m, new Vector3(-0.03f, 1.55f, -0.49f), 0.011f, new Color(0.95f, 0.95f, 0.92f), TextAnchor.MiddleCenter).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        BoxCollider bc = m.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(-0.07f, 1.05f, -0.49f); bc.size = new Vector3(0.1f, 0.5f, 0.9f);
        s.cikisKapisi = m;
        s.kapiAcisi = -105f;
        Bagla(Etkilesim(m.gameObject, "Acil çıkışı aç", false, false), s.KapiAc);
    }

    static void MarketRaflar(MarketSenaryosu s, Transform g)
    {
        float[] Z = { -1.25f, 1.05f, 3.35f };
        System.Random r = new System.Random(11);
        List<DevrilenRaf> dv = new List<DevrilenRaf>();
        for (int i = 0; i < MRaf.Length; i++)
            for (int j = 0; j < 3; j++)
            {
                bool duser = (i == 1 && j < 2) || (i == 3 && j == 2);
                int yon = i == 3 ? -1 : 1;
                if (!duser)
                {
                    ArtciYapi y = new ArtciYapi("Raf_" + i + j, g, false);
                    UrunAgi a = new UrunAgi();
                    GondolCiz(y, a, new Vector3(MRaf[i], 0f, Z[j]), MSol[i], MSag[i], r);
                    y.Carpisma(new Vector3(MRaf[i], 0.97f, Z[j]), new Vector3(0.94f, 1.94f, 2.30f));
                    y.Bitir();
                    a.Bitir("Urunler_" + i + j, g, false);
                    continue;
                }
                Transform m = Bos("DevrilenRaf_" + i + j, g, new Vector3(MRaf[i] + yon * 0.44f, 0f, Z[j]), Quaternion.identity);
                ArtciYapi dy = new ArtciYapi("RafAgi", m, false);
                UrunAgi da = new UrunAgi();
                GondolCiz(dy, da, new Vector3(-yon * 0.44f, 0f, 0f), MSol[i], MSag[i], r);
                dy.Bitir(true);
                da.Bitir("Urunler", m, true);
                m.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                BoxCollider bc = m.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(-yon * 0.44f, 0.97f, 0f); bc.size = new Vector3(0.94f, 1.94f, 2.28f);
                DevrilenRaf d = m.gameObject.AddComponent<DevrilenRaf>();
                d.eksen = yon > 0 ? Vector3.back : Vector3.forward;
                d.kutu = bc;
                float x0 = MRaf[i] + yon * 0.6f, x1 = MRaf[i] + yon * 2.3f;
                d.dokulen = Sacilan("Dokulen_" + i + j, Mathf.Min(x0, x1), Mathf.Max(x0, x1), Z[j] - 1.5f, Z[j] + 1.5f, 70, GCesit[yon > 0 ? MSag[i] : MSol[i]], 40 + i * 7 + j, g);
                dv.Add(d);
                if (i == 3) s.sikistiranRaf = d;
            }
        s.raflar = dv.ToArray();

        // Duvar dibi rafları (batı)
        for (int j = 0; j < 4; j++)
        {
            ArtciYapi y = new ArtciYapi("DuvarRafi_" + j, g, false);
            UrunAgi a = new UrunAgi();
            GondolCiz(y, a, new Vector3(-11.95f, 0f, -2.6f + j * 2.3f), -1, j < 2 ? 3 : 4, r);
            y.Carpisma(new Vector3(-11.7f, 0.97f, -2.6f + j * 2.3f), new Vector3(0.5f, 1.94f, 2.3f));
            y.Bitir();
            a.Bitir("DuvarUrun_" + j, g, false);
        }

        // Sarsıntıda en üst raftan düşen tek tek ürünler (gerçek fizik)
        int[] sabit = { 0, 2, 4 };
        for (int i = 0; i < 40; i++)
        {
            int q = sabit[r.Next(3)], yon = r.Next(2) == 0 ? -1 : 1;
            int[] c = GCesit[yon < 0 ? MSol[q] : MSag[q]];
            UrunTuru u = Urun(c[r.Next(c.Length)]);
            UrunAgi a = new UrunAgi();
            UrunEkle(a, u, Matrix4x4.identity, true);
            GameObject o = a.Bitir("DusenUrun_" + i, g, true);
            // Rafın tepesinde, öndeki ürünlerin üstünde duran yedekler
            o.transform.position = new Vector3(MRaf[q] + yon * 0.20f, 1.945f, Z[r.Next(3)] + (float)(r.NextDouble() - 0.5) * 1.9f);
            o.transform.rotation = Quaternion.Euler(0f, -90f * yon, 0f);
            BoxCollider bc = o.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, u.y * 0.5f, 0f); bc.size = new Vector3(u.En, u.y, u.Derin);
            Rigidbody rb = o.AddComponent<Rigidbody>();
            rb.mass = 0.8f;
            rb.isKinematic = true;
            dusecekler.Add(rb);
        }
        ArtciYapi ust = new ArtciYapi("UstTabla", g, false);
        foreach (int q in sabit) ust.Kutu(Duz("RafSaci", new Color(0.80f, 0.80f, 0.78f), 0.42f, 0.1f), new Vector3(MRaf[q] - 0.34f, 1.925f, -2.4f), new Vector3(MRaf[q] + 0.34f, 1.944f, 4.5f), 0.003f);
        ust.Bitir();
        foreach (int q in sabit) ust.kok.AddComponent<BoxCollider>();
        BoxCollider[] uc = ust.kok.GetComponents<BoxCollider>();
        for (int i = 0; i < 3; i++) { uc[i].center = new Vector3(MRaf[sabit[i]], 1.934f, 1.05f); uc[i].size = new Vector3(0.68f, 0.02f, 6.9f); }

        // Dökülen temizlik malzemesi
        Transform t = Bos("KimyasalGol", g, Vector3.zero, Quaternion.identity);
        ArtciYapi go = new ArtciYapi("Gol", t, false);
        Material sv = Saydam("KimyasalSivi", new Color(0.78f, 0.86f, 0.62f, 0.40f), 0.95f, false);
        float[,] gl = { { -7.3f, 0.6f, 0.62f }, { -6.9f, 1.5f, 0.48f }, { -7.5f, 2.2f, 0.52f }, { -7.1f, -0.5f, 0.40f } };
        for (int i = 0; i < 4; i++)
        {
            Vector3 o = new Vector3(gl[i, 0], 0.004f + i * 0.0008f, gl[i, 1]);
            float b = gl[i, 2], f = i;
            System.Func<int, Vector3> p = q => { float a = q * Mathf.PI * 2f / 28f; return o + new Vector3(Mathf.Cos(a) * b * (0.82f + 0.18f * Mathf.Sin(a * 3f + f)), 0f, Mathf.Sin(a) * b * (0.9f + 0.1f * Mathf.Cos(a * 4f + f))); };
            for (int q = 0; q < 28; q += 2) go.Dortgen(sv, o, p(q), p(q + 1), p(q + 2), Vector3.up);
        }
        go.Bitir(true, false);
        Sacilan("KimyasalSiseler", -7.95f, -6.5f, -1.2f, 3.6f, 34, new[] { 27, 28, 27, 28, 30 }, 77, t);
        s.kimyasalGol = t.gameObject;
    }

    // =================================================================
    static void MarketEsya(MarketSenaryosu s, Transform g, Transform gb)
    {
        System.Random r = new System.Random(23);
        Material beyaz = Duz("SogutucuBeyaz", new Color(0.86f, 0.87f, 0.87f), 0.55f), koyu = Duz("SogutucuIc", new Color(0.16f, 0.17f, 0.18f), 0.35f), alu = Duz("AluminyumAcik", new Color(0.70f, 0.71f, 0.72f), 0.6f, 0.9f), alk = Duz("AluminyumKoyu", new Color(0.13f, 0.14f, 0.15f), 0.55f, 0.6f);
        Material serit = Duz("SogutucuSerit", new Color(0.95f, 0.97f, 1f), 0.3f), kir = Duz("TabelaKirmizi", new Color(0.66f, 0.07f, 0.06f), 0.5f);
        Parlat(serit, new Color(1.6f, 1.75f, 1.9f));
        List<Renderer> pano = new List<Renderer>();

        // Duvar soğutucuları (kuzey): süt ürünleri ve içecek
        float[] ry = { 0.32f, 0.74f, 1.12f, 1.50f };
        for (int i = 0; i < 6; i++)
        {
            float x0 = -11.6f + i * 2.4f, x1 = x0 + 2.36f;
            ArtciYapi y = new ArtciYapi("Sogutucu_" + i, g, false);
            y.Kutu(beyaz, new Vector3(x0, 0f, 7.22f), new Vector3(x1, 0.30f, 7.98f), 0.01f);
            y.Kutu(beyaz, new Vector3(x0, 2.02f, 7.22f), new Vector3(x1, 2.26f, 7.98f), 0.01f);
            y.Kutu(koyu, new Vector3(x0 + 0.03f, 0.30f, 7.93f), new Vector3(x1 - 0.03f, 2.02f, 7.97f));
            foreach (float x in new[] { x0, x1 - 0.04f }) y.Kutu(beyaz, new Vector3(x, 0.30f, 7.24f), new Vector3(x + 0.04f, 2.02f, 7.98f), 0.004f);
            UrunAgi a = new UrunAgi();      // önü açık süt dolabı: ürünler elle alınır
            int[] c = i < 3 ? new[] { 12, 13, 14, 15, 16 } : new[] { 17, 18, 19, 13 };
            for (int q = 0; q < 4; q++)
            {
                if (q > 0) y.Kutu(alu, new Vector3(x0 + 0.04f, ry[q] - 0.016f, 7.42f), new Vector3(x1 - 0.04f, ry[q], 7.93f), 0.002f);
                RafDoldur(a, new Vector3(x0 + 0.06f, ry[q], 7.43f), Vector3.right, Vector3.forward, 2.24f, 0.35f, r, c);
            }
            Material ray = Duz("FiyatRayi", new Color(0.74f, 0.10f, 0.09f), 0.5f), etk = Duz("FiyatEtiketi", new Color(0.93f, 0.92f, 0.86f), 0.3f);
            for (int q = 0; q < 4; q++)
            {
                y.Kutu(ray, new Vector3(x0 + 0.04f, ry[q] - 0.034f, 7.412f), new Vector3(x1 - 0.04f, ry[q] + 0.004f, 7.42f));
                for (float x = x0 + 0.14f; x < x1 - 0.14f; x += 0.31f) y.Kutu(etk, new Vector3(x, ry[q] - 0.031f, 7.409f), new Vector3(x + 0.065f, ry[q], 7.412f));
            }
            // Ön eşik
            y.Kutu(alk, new Vector3(x0 + 0.04f, 0.30f, 7.23f), new Vector3(x1 - 0.04f, 0.325f, 7.40f), 0.003f);
            y.Carpisma(new Vector3((x0 + x1) * 0.5f, 1.13f, 7.6f), new Vector3(2.36f, 2.26f, 0.76f));
            y.Bitir();
            a.Bitir("SogutucuUrun_" + i, g, false);
            ArtciYapi p = new ArtciYapi("SogutucuIsik_" + i, g, false);
            p.Kutu(serit, new Vector3(x0 + 0.08f, 1.985f, 7.33f), new Vector3(x1 - 0.08f, 2.018f, 7.38f));
            pano.Add(p.Bitir(true, false).GetComponent<Renderer>());
        }

        // Dondurma dolapları: alçak ve ağır. Güvenli yer.
        foreach (float z in new[] { -0.55f, 1.75f })
        {
            ArtciYapi y = new ArtciYapi("DondurmaDolabi", g, false);
            Vector3 o = new Vector3(6.7f, 0f, z);
            y.Kutu(koyu, o + new Vector3(-0.44f, 0f, -0.98f), o + new Vector3(0.44f, 0.09f, 0.98f));
            foreach (float x in new[] { -0.45f, 0.45f }) { y.KutuM(beyaz, o + new Vector3(x, 0.47f, 0f), new Vector3(0.06f, 0.78f, 2.04f), 0.012f); y.KutuM(alk, o + new Vector3(x, 0.872f, 0f), new Vector3(0.09f, 0.035f, 2.06f), 0.006f); }
            foreach (float q in new[] { -0.99f, 0.99f }) { y.KutuM(beyaz, o + new Vector3(0f, 0.47f, q), new Vector3(0.86f, 0.78f, 0.06f), 0.012f); y.KutuM(alk, o + new Vector3(0f, 0.872f, q), new Vector3(0.82f, 0.035f, 0.08f), 0.006f); }
            y.Kutu(alu, o + new Vector3(-0.43f, 0.40f, -0.97f), o + new Vector3(0.43f, 0.43f, 0.97f));
            y.Kutu(PencereCami(), o + new Vector3(-0.40f, 0.868f, -0.95f), o + new Vector3(0.40f, 0.876f, 0.95f));
            y.Carpisma(o + new Vector3(0f, 0.45f, 0f), new Vector3(0.98f, 0.9f, 2.06f));
            y.Bitir();
            UrunAgi a = new UrunAgi();
            for (int i = 0; i < 8; i++)
                for (int q = 0; q < 4; q++)
                {
                    UrunTuru u = Urun(new[] { 9, 7, 8, 31 }[q]);
                    Quaternion don = Quaternion.Euler(0f, (q < 2 ? -90f : 90f) + (float)r.NextDouble() * 20f - 10f, 0f) * Quaternion.Euler(90f, 0f, 0f);
                    UrunEkle(a, u, Matrix4x4.TRS(o + new Vector3(-0.30f + q * 0.2f, 0.47f + (float)r.NextDouble() * 0.06f, -0.82f + i * 0.235f) - don * Vector3.up * u.y * 0.5f, don, Vector3.one), true);
                }
            a.Bitir("DondurmaUrun", g, false);
            foreach (float yon in new[] { -1f, 1f })
            {
                BolgeYap("Guvenli_Dolap", BolgeTuru.GuvenliBolge, o + new Vector3(yon * 0.86f, 0.5f, 0f), new Vector3(0.76f, 1.0f, 2.2f), gb);
                TutunmaYeri("Tutunma_Dolap", o + new Vector3(yon * 0.46f, 0.80f, 0f), new Vector3(0.16f, 0.22f, 2.06f), g);
            }
        }
        Yazi("DolapYazi", "DONDURULMUŞ ÜRÜNLER", new Vector3(6.21f, 0.60f, 0.6f), 90f, 0.018f, new Color(0.12f, 0.30f, 0.55f), g);

        // Kasalar
        Material bant = Duz("KasaBandi", new Color(0.05f, 0.05f, 0.055f), 0.35f), kasa = Duz("KasaGovde", new Color(0.83f, 0.82f, 0.79f), 0.45f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 o = new Vector3(-1.9f + i * 1.75f, 0f, -5.6f);
            ArtciYapi y = new ArtciYapi("Kasa_" + (i + 1), g, false);
            y.KutuM(kasa, o + new Vector3(-0.27f, 0.45f, 0f), new Vector3(0.06f, 0.78f, 2.3f), 0.006f);
            foreach (float q in new[] { -1.12f, 1.12f }) y.KutuM(kasa, o + new Vector3(0f, 0.45f, q), new Vector3(0.6f, 0.78f, 0.06f), 0.006f);
            y.Kutu(kir, o + new Vector3(-0.305f, 0.62f, -1.152f), o + new Vector3(-0.298f, 0.74f, 1.152f));
            y.Kutu(alu, o + new Vector3(-0.33f, 0.83f, -1.18f), o + new Vector3(0.33f, 0.875f, 1.18f), 0.008f);
            y.Kutu(bant, o + new Vector3(-0.26f, 0.872f, -0.05f), o + new Vector3(0.24f, 0.880f, 1.12f), 0.002f);
            y.Kutu(alk, o + new Vector3(-0.20f, 0.874f, -0.32f), o + new Vector3(0.18f, 0.881f, -0.10f), 0.002f);
            y.Boru(alk, 0.018f, 10, o + new Vector3(0.18f, 0.87f, -0.62f), o + new Vector3(0.18f, 1.16f, -0.62f));
            y.Kutu(alk, o + new Vector3(0.14f, 1.10f, -0.80f), o + new Vector3(0.17f, 1.36f, -0.44f), 0.006f);
            y.Kutu(alk, o + new Vector3(0.00f, 0.87f, -0.82f), o + new Vector3(0.30f, 0.97f, -0.42f), 0.008f);
            y.Boru(alu, 0.02f, 10, o + new Vector3(-0.28f, 0.87f, 1.10f), o + new Vector3(-0.28f, 2.25f, 1.10f));
            y.Kutu(kir, o + new Vector3(-0.43f, 2.0f, 1.08f), o + new Vector3(-0.13f, 2.30f, 1.12f), 0.01f);
            y.Carpisma(o + new Vector3(0f, 0.86f, 0f), new Vector3(0.66f, 0.05f, 2.36f));
            y.Carpisma(o + new Vector3(-0.27f, 0.43f, 0f), new Vector3(0.07f, 0.86f, 2.3f));
            foreach (float q in new[] { -1.12f, 1.12f }) y.Carpisma(o + new Vector3(0f, 0.43f, q), new Vector3(0.6f, 0.86f, 0.07f));
            y.Bitir();
            Yazi("KasaNo", (i + 1).ToString(), o + new Vector3(-0.28f, 2.15f, 1.125f), 180f, 0.05f, new Color(0.95f, 0.95f, 0.92f), g);
            BolgeYap("Guvenli_Kasa_" + i, BolgeTuru.GuvenliBolge, o + new Vector3(0.12f, 0.42f, 0f), new Vector3(0.75f, 0.84f, 2.1f), gb);
            TutunmaYeri("Tutunma_Kasa", o + new Vector3(0.31f, 0.83f, 0f), new Vector3(0.14f, 0.16f, 2.3f), g);
            foreach (float q in new[] { -1.12f, 1.12f }) TutunmaYeri("Tutunma_KasaAyak", o + new Vector3(0.26f, 0.45f, q), new Vector3(0.16f, 0.78f, 0.14f), g);
            UrunAgi a = new UrunAgi();
            for (int q = 0; q < 3; q++) UrunEkle(a, Urun(new[] { 12, 1, 22 }[q]), Matrix4x4.TRS(o + new Vector3(-0.08f + q * 0.05f, 0.881f, 0.25f + q * 0.22f + i * 0.1f), Quaternion.Euler(0f, 20f * q - 100f, 0f), Vector3.one), true);
            a.Bitir("BantUrun", g, false);
        }

        // Manav
        Material tahta = Yuzey("ManavTahta", "Doku_Mese", 1.2f, new Color(0.72f, 0.56f, 0.38f), 0.7f, 0.6f);
        Color[] mey = { new Color(0.70f, 0.08f, 0.05f), new Color(0.95f, 0.46f, 0.05f), new Color(0.42f, 0.58f, 0.10f), new Color(0.90f, 0.72f, 0.12f), new Color(0.72f, 0.10f, 0.07f), new Color(0.58f, 0.42f, 0.24f) };
        ArtciYapi mn = new ArtciYapi("Manav", g, false), mv = new ArtciYapi("Meyveler", g, false);
        for (int i = 0; i < 6; i++)
        {
            Vector3 o = new Vector3(11.35f, 0f, -3.0f + i * 1.12f);
            mn.Kutu(tahta, o + new Vector3(-0.50f, 0f, -0.54f), o + new Vector3(0.60f, 0.62f, 0.54f), 0.01f);
            Material mm = Duz("Meyve_" + i, mey[i], i == 5 ? 0.2f : 0.62f);
            for (int q = 0; q < 2; q++)
            {
                Vector3 c = o + new Vector3(-0.26f + q * 0.52f, 0.62f + q * 0.16f, 0f);
                if (q == 1) mn.Kutu(tahta, c + new Vector3(-0.25f, -0.16f, -0.54f), c + new Vector3(0.33f, 0f, 0.54f), 0.004f);
                foreach (float x in new[] { -0.241f, 0.241f }) mn.KutuM(tahta, c + new Vector3(x, 0.06f, 0f), new Vector3(0.018f, 0.12f, 1.04f), 0.002f);
                foreach (float z in new[] { -0.511f, 0.511f }) mn.KutuM(tahta, c + new Vector3(0f, 0.06f, z), new Vector3(0.5f, 0.12f, 0.018f), 0.002f);
                for (int a = 0; a < 5; a++)
                    for (int b = 0; b < 12; b++)
                    {
                        float rr = 0.040f + (float)r.NextDouble() * 0.005f;
                        Vector3 p = c + new Vector3(-0.185f + a * 0.092f + (float)r.NextDouble() * 0.01f, 0.09f + (float)r.NextDouble() * 0.028f, -0.455f + b * 0.083f);
                        mv.Torna(mm, p, 10, 1f, new Vector2(0f, -rr), new Vector2(rr * 0.62f, -rr * 0.78f), new Vector2(rr * 0.97f, -rr * 0.25f), new Vector2(rr * 0.97f, rr * 0.28f), new Vector2(rr * 0.60f, rr * 0.80f), new Vector2(0f, rr * 0.86f));
                    }
            }
            mn.Carpisma(o + new Vector3(0.05f, 0.42f, 0f), new Vector3(1.1f, 0.84f, 1.1f));
        }
        mn.Bitir();
        mv.Bitir(false, false);
        Yazi("ManavYazi", "MANAV", new Vector3(11.975f, 2.4f, 0f), 90f, 0.065f, new Color(0.95f, 0.94f, 0.90f), g);

        // Duvar kuşağı ve bölüm adları
        ArtciYapi dkb = new ArtciYapi("DuvarKusagi", g, false);
        dkb.Kutu(kir, new Vector3(-12f, 2.55f, 7.985f), new Vector3(7.0f, 3.0f, 8.0f));
        dkb.Kutu(Duz("ManavYesil", new Color(0.10f, 0.30f, 0.10f), 0.4f), new Vector3(11.985f, 2.15f, -8f), new Vector3(12f, 2.65f, 8f));
        dkb.Kutu(kir, new Vector3(4.2f, 2.95f, -8f), new Vector3(12f, 3.3f, -7.985f));
        dkb.Kutu(kir, new Vector3(-12f, 2.55f, -8f), new Vector3(-11.985f, 3.0f, 8f));
        dkb.Bitir(false, false);
        Yazi("BolumSut", "SÜT ÜRÜNLERİ", new Vector3(-8f, 2.775f, 7.975f), 0f, 0.05f, new Color(0.95f, 0.94f, 0.90f), g);
        Yazi("BolumIcecek", "SOĞUK İÇECEKLER", new Vector3(-0.8f, 2.775f, 7.975f), 0f, 0.05f, new Color(0.95f, 0.94f, 0.90f), g);
        Color[] afr = { new Color(0.66f, 0.07f, 0.06f), new Color(0.85f, 0.55f, 0.05f), new Color(0.07f, 0.20f, 0.42f) };
        string[] afm = { "HAFTANIN\nFIRSATI", "TAZE\nSEBZE", "ACİL DURUMDA\nARKA ÇIKIŞI\nKULLANIN" };
        for (int i = 0; i < 3; i++)
        {
            Transform t = Bos("MarketAfis", g, new Vector3(5.6f + i * 1.9f, 1.75f, -7.985f), Quaternion.Euler(0f, 180f, 0f));
            ArtciYapi y = new ArtciYapi("Kagit", t, false);
            y.Kutu(Duz("MarketAfis_" + i, afr[i], 0.4f), new Vector3(-0.6f, -0.8f, -0.006f), new Vector3(0.6f, 0.8f, 0f));
            y.Bitir(false, false);
            YerelYazi("Yazi", afm[i], t, new Vector3(0f, 0f, -0.008f), 0.03f, new Color(0.95f, 0.95f, 0.93f), TextAnchor.MiddleCenter);
        }

        // Palet teşhirleri (Ali bunların arkasına saklanır)
        Vector3[] pt = { new Vector3(10.9f, 0f, -5.5f), new Vector3(8.9f, 0f, -6.9f), new Vector3(10.9f, 0f, 5.2f), new Vector3(4.9f, 0f, -6.9f) };
        int[][] pc = { new[] { 18 }, new[] { 29 }, new[] { 0 }, new[] { 33 } };
        for (int i = 0; i < pt.Length; i++)
        {
            UrunTuru u = Urun(pc[i][0]);
            ArtciYapi y = new ArtciYapi("PaletTeshir_" + i, g, false);
            y.Kutu(tahta, pt[i] + new Vector3(-0.6f, 0f, -0.4f), pt[i] + new Vector3(0.6f, 0.14f, 0.4f), 0.006f);
            UrunAgi a = new UrunAgi();
            Dictionary<int, int> altta = new Dictionary<int, int>();
            int kat = Mathf.FloorToInt(1.0f / (u.y + 0.012f)), nx = Mathf.FloorToInt(1.16f / (u.En + 0.004f)), nz = Mathf.FloorToInt(0.78f / (u.Derin + 0.004f));
            for (int q = 0; q < kat; q++)
            {
                float yy = 0.14f + q * (u.y + 0.012f);
                y.Kutu(Duz("KartonAra", new Color(0.52f, 0.38f, 0.24f), 0.1f), pt[i] + new Vector3(-0.59f, yy, -0.39f), pt[i] + new Vector3(0.59f, yy + 0.008f, 0.39f));
                for (int xx = 0; xx < nx; xx++) for (int zz = 0; zz < nz; zz++)
                {
                    bool kenar = xx == 0 || zz == 0 || xx == nx - 1 || zz == nz - 1 || q == kat - 1;
                    if (!kenar || (q == kat - 1 && r.NextDouble() < 0.2)) continue;
                    float yon = zz == 0 ? 0f : zz == nz - 1 ? 180f : 0f;
                    int sutun = xx * 100 + zz, al;
                    if (!altta.TryGetValue(sutun, out al)) al = -1;
                    altta[sutun] = a.AlinabilirEkle(u, pt[i] + new Vector3((xx - (nx - 1) * 0.5f) * (u.En + 0.004f), yy + 0.009f, (zz - (nz - 1) * 0.5f) * (u.Derin + 0.004f)), Quaternion.Euler(0f, yon, 0f), true, al);
                }
            }
            y.Carpisma(pt[i] + new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 1.2f, 0.8f));
            y.Bitir();
            a.Bitir("PaletUrun_" + i, g, false);
        }

        // Koridor levhaları
        string[] lad = { "MAKARNA", "TEMİZLİK", "BAKLİYAT", "ÇAY - KAHVE", "KONSERVE" };
        float[] lx = { -10.1f, -7.2f, -4.4f, -1.6f, 1.2f };
        for (int i = 0; i < 5; i++)
        {
            Transform t = Bos("Koridor_Levhasi", g, new Vector3(lx[i], 2.75f, -2.2f), Quaternion.identity);
            ArtciYapi y = new ArtciYapi("Levha", t, false);
            y.KutuM(Duz("LevhaMavi", new Color(0.07f, 0.20f, 0.42f), 0.45f), Vector3.zero, new Vector3(1.3f, 0.32f, 0.02f), 0.006f);
            foreach (float x in new[] { -0.55f, 0.55f }) y.Boru(Celik(), 0.003f, 6, new Vector3(x, 0.16f, 0f), new Vector3(x, 0.85f, 0f));
            y.Bitir(false, false);
            YerelYazi("Yazi", lad[i], t, new Vector3(0f, 0f, -0.012f), 0.022f, new Color(0.95f, 0.95f, 0.93f), TextAnchor.MiddleCenter);
            YerelYazi("Yazi2", lad[i], t, new Vector3(0f, 0f, 0.012f), 0.022f, new Color(0.95f, 0.95f, 0.93f), TextAnchor.MiddleCenter).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        // Sepetler, arabalar
        for (int i = 0; i < 4; i++) SepetAgi("Sepet_Yigin_" + i, new Vector3(-3.75f, i * 0.055f, -6.9f), 0f, g, i == 3);
        // Oyuncunun sepeti: gerçekten elle tutulur (gövdesi ya da kulpu), başın üstüne kaldırılır.
        GameObject sp = SepetAgi("Sepet", new Vector3(-4.15f, 0.01f, -0.35f), 12f, g, false);
        BoxCollider sb = sp.AddComponent<BoxCollider>();
        sb.center = new Vector3(0f, 0.115f, 0f); sb.size = new Vector3(0.46f, 0.23f, 0.31f);
        BoxCollider kulpK = sp.AddComponent<BoxCollider>();
        kulpK.center = new Vector3(0f, 0.38f, 0f); kulpK.size = new Vector3(0.36f, 0.05f, 0.06f);
        sb.excludeLayers = kulpK.excludeLayers = 1 << 2;
        Rigidbody sr = sp.AddComponent<Rigidbody>();
        sr.mass = 0.7f;
        sr.interpolation = RigidbodyInterpolation.Interpolate;
        s.sepet = sp.AddComponent<Sepet>();
        s.sepet.ad = "Sepetini"; s.sepet.kisaAd = "Sepet";
        s.sepet.kulplar = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            // Kulp menteşelidir: sepet ters dönünce kenara katlanır.
            ArtciYapi ky = new ArtciYapi("Kulp_" + i, sp.transform, false);
            ky.Boru(Duz("SepetSiyah", new Color(0.05f, 0.05f, 0.055f), 0.4f), 0.006f, 8, ArtciYapi.Yuvarla(0.04f, new Vector3(-0.230f, 0f, 0f), new Vector3(-0.172f, 0.17f, 0f), new Vector3(0.172f, 0.17f, 0f), new Vector3(0.230f, 0f, 0f)));
            GameObject ko = ky.Bitir(true);
            ko.transform.localPosition = new Vector3(0f, 0.22f, i == 0 ? -0.012f : 0.012f);
            ko.transform.localRotation = Quaternion.identity;
            s.sepet.kulplar[i] = ko.transform;
        }
        Tutulur(sp, null, sb, kulpK);
        AlisverisArabasi(new Vector3(0.75f, 0f, 0.3f), 8f, g);
        AlisverisArabasi(new Vector3(-10.4f, 0f, 1.8f), 170f, g);
        AlisverisArabasi(new Vector3(-9.8f, 0f, -6.6f), 90f, g);

        // El feneri standı
        FenerKur(new Vector3(3.95f, 0.95f, -3.2f), 0f, g);
        ArtciYapi st = new ArtciYapi("FenerStandi", g, false);
        st.Kutu(Duz("RafAyak", new Color(0.20f, 0.21f, 0.23f), 0.4f, 0.2f), new Vector3(3.7f, 0f, -3.45f), new Vector3(4.2f, 0.90f, -2.95f), 0.01f);
        st.Carpisma(new Vector3(3.95f, 0.45f, -3.2f), new Vector3(0.5f, 0.9f, 0.5f));
        st.Bitir();
        // Fenerin yanında satılan piller
        UrunAgi pil = new UrunAgi();
        for (int i = 0; i < 4; i++) for (int q = 0; q < 2; q++)
            pil.AlinabilirEkle(Urun(35), new Vector3(3.77f + i * 0.12f, 0.901f, -3.385f + q * 0.04f), Quaternion.Euler(0f, i * 3f - 4f, 0f), true, -1);
        pil.Bitir("PilUrun", g, false);
        Yazi("FenerYazi", "EL FENERİ  -  PİL\n<size=70%>Fenerin pili takılı</size>", new Vector3(3.95f, 0.62f, -3.46f), 0f, 0.0100f, new Color(0.95f, 0.80f, 0.25f), g);

        // Depo: palet ve koliler
        ArtciYapi pl = new ArtciYapi("Paletler", g, false);
        for (int i = 0; i < 2; i++)
        {
            Vector3 o = new Vector3(5.35f, 0f, 13.0f - i * 2.6f);
            for (int q = 0; q < 5; q++) pl.Kutu(tahta, o + new Vector3(-0.95f, 0.12f, -0.5f + q * 0.215f), o + new Vector3(0.95f, 0.145f, -0.36f + q * 0.215f), 0.003f);
            foreach (float x in new[] { -0.9f, 0f, 0.82f }) pl.Kutu(tahta, o + new Vector3(x, 0f, -0.5f), o + new Vector3(x + 0.09f, 0.12f, 0.5f), 0.003f);
            pl.Carpisma(o + new Vector3(0f, 0.07f, 0f), new Vector3(1.9f, 0.145f, 1f));
        }
        pl.Bitir();
        Bounds kb = AgSiniri(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ARTCI/Prefablar/Model_Koli.prefab"));
        for (int i = 0; i < 12; i++)
        {
            int kat = i / 6;
            Esya("Model_Koli", new Vector3(4.75f + (i % 3) * (kb.size.x + 0.04f), 0.15f + kat * (kb.size.y + 0.005f), (i % 6 < 3 ? 13.0f : 10.4f)), 0f, 4f, g);
        }
        ArtciYapi.Duragan(EkModel("YanginSondurucu", "Model_YanginSondurucu", new Vector3(11.82f, 0.75f, 10.0f), -90f, g));
        ArtciYapi.Duragan(EkModel("YanginSondurucu2", "Model_YanginSondurucu", new Vector3(6.6f, 0.75f, 7.82f), 180f, g));

        // Tavan panelleri
        Material pn = Duz("TavanPaneli", new Color(0.95f, 0.95f, 0.95f), 0.3f);
        Parlat(pn, new Color(2.4f, 2.4f, 2.35f));
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 4; j++)
            {
                ArtciYapi y = new ArtciYapi("TavanPaneli", g, false);
                y.KutuM(pn, new Vector3(-10.2f + i * 4.2f, 3.592f, -6.2f + j * 3.9f), new Vector3(1.16f, 0.02f, 0.28f));
                pano.Add(y.Bitir(true, false).GetComponent<Renderer>());
            }
        s.panolar = pano.ToArray();
    }

    // =================================================================
    static void MarketCevre(Transform g)
    {
        Material cim = Yuzey("Cimen", "Doku_Cim", 2.2f, new Color(0.62f, 0.66f, 0.55f), 1f, 0.5f), asf = Yuzey("OkulAsfalt", "Doku_Asfalt", 3f, new Color(0.78f, 0.78f, 0.78f), 1f, 0.6f);
        Material tas = Yuzey("OkulTas", "Doku_Kaldirim", 1.8f, new Color(0.80f, 0.80f, 0.80f), 1f, 0.7f), cizgi = Duz("YolCizgisi", new Color(0.86f, 0.86f, 0.83f), 0.2f), demir = Duz("CitDemiri", new Color(0.075f, 0.095f, 0.085f), 0.45f, 0.3f);
        ZeminYap("Cimen", cim, -75f, 80f, -24f, 75f, -0.06f, g, false);
        ZeminYap("Yol", asf, -75f, 80f, -34f, -26f, -0.16f, g, false);
        ZeminYap("Kaldirim_1", tas, -75f, 80f, -26f, -24f, -0.02f, g, false);
        ZeminYap("Kaldirim_2", tas, -75f, 80f, -37f, -34f, -0.02f, g, false);
        ZeminYap("UzakCimen", cim, -75f, 80f, -75f, -37f, -0.06f, g, false);
        ZeminYap("Otopark", asf, -14f, 34f, -23.9f, -10.2f, -0.02f, g, false);
        ZeminYap("YanBahce", asf, 12.3f, 34f, -10.2f, 17f, -0.02f, g, false);
        ZeminYap("OnKaldirim", tas, -14f, 12.3f, -10.2f, -8.3f, -0.005f, g, false);
        ArtciYapi y = new ArtciYapi("Cizgiler", g, false);
        System.Action<float, float, float, float, float> c = (a0, b0, a1, b1, h) => y.Dortgen(cizgi, new Vector3(a0, h, b0), new Vector3(a1, h, b0), new Vector3(a1, h, b1), new Vector3(a0, h, b1), Vector3.up);
        for (int i = -12; i < 13; i++) c(i * 5f, -30.07f, i * 5f + 2.4f, -29.93f, -0.15f);
        for (int i = 0; i < 11; i++) c(-12f + i * 2.6f, -15.4f, -11.9f + i * 2.6f, -10.6f, -0.012f);
        y.Bitir(false, false);

        ArtciYapi ct = new ArtciYapi("Cit", g, false);
        Material dv = Yuzey("CepheTas", "Doku_FircaBeton", 2f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.8f);
        Vector3[] kose = { new Vector3(34.5f, 0f, -23.6f), new Vector3(34.5f, 0f, 17.5f), new Vector3(12.6f, 0f, 17.5f) };
        for (int i = 0; i < 2; i++)
        {
            Vector3 a = kose[i], b = kose[i + 1], m = (a + b) * 0.5f;
            bool x = Mathf.Abs(b.x - a.x) > 1f;
            float u = Vector3.Distance(a, b);
            ct.KutuM(dv, m + Vector3.up * 0.22f, x ? new Vector3(u + 0.24f, 0.56f, 0.24f) : new Vector3(0.24f, 0.56f, u + 0.24f), 0.01f);
            CitYap(ct, demir, a + Vector3.up * 0.48f, b + Vector3.up * 0.48f);
            ct.Carpisma(m + Vector3.up * 2f, x ? new Vector3(u, 4f, 0.3f) : new Vector3(0.3f, 4f, u));
        }
        ct.Carpisma(new Vector3(12.4f, 2f, 16f), new Vector3(0.3f, 4f, 3.5f));
        ct.Carpisma(new Vector3(23f, 2f, -10.4f), new Vector3(23f, 4f, 0.3f));
        ct.Bitir();

        string[] ar = { "Model_Araba", "Model_Araba2", "Model_OrtuluAraba", "Model_Araba2", "Model_Araba", "Model_Araba2" };
        int[] yr = { 0, 1, 3, 6, 7, 9 };
        for (int i = 0; i < 6; i++) EkModel("Arac_" + i, ar[i], new Vector3(-10.65f + yr[i] * 2.6f, -0.02f, -13.1f), i % 2 == 0 ? 0f : 180f, g);
        for (int i = 0; i < 4; i++) EkModel("YolArac_" + i, ar[i], new Vector3(-20f + i * 13f, -0.16f, -27.2f), 90f, g);
        for (int i = -2; i <= 3; i++) EkModel("SokakLambasi_" + i, "Model_SokakLambasi", new Vector3(i * 14f, 0f, -24.6f), 180f, g);
        Vector3[] agac = { new Vector3(28f, 0f, 13f), new Vector3(17f, 0f, 14.5f), new Vector3(31f, 0f, -4f), new Vector3(20f, 0f, -16f), new Vector3(30f, 0f, -18f), new Vector3(-18f, 0f, -14f), new Vector3(-17f, 0f, 2f), new Vector3(-10f, 0f, 14f), new Vector3(0f, 0f, 15f), new Vector3(42f, 0f, 6f) };
        for (int i = 0; i < agac.Length; i++)
        {
            GameObject a = EkModel("Agac_" + i, AgacModeli(i), agac[i], i * 67f, g);
            a.transform.localScale = Vector3.one * (0.80f + (i * 37 % 10) * 0.035f);
            CapsuleCollider cc = a.AddComponent<CapsuleCollider>();
            cc.radius = 0.18f; cc.height = 3f; cc.center = new Vector3(0f, 1.5f, 0f);
        }
        Color[] r = { new Color(0.94f, 0.87f, 0.74f), new Color(0.93f, 0.93f, 0.91f), new Color(0.84f, 0.62f, 0.42f), new Color(0.62f, 0.70f, 0.78f), new Color(0.88f, 0.78f, 0.60f) };
        float[,] b0 = { { -24f, -45f, 0f, 5f }, { -7f, -46f, 0f, 6f }, { 10f, -45f, 0f, 4f }, { 27f, -46f, 0f, 5f }, { 50f, -4f, -90f, 5f }, { 51f, 15f, -90f, 6f }, { 24f, 34f, 180f, 5f }, { 6f, 33f, 180f, 4f }, { -12f, 34f, 180f, 5f }, { -36f, 4f, 90f, 5f } };
        for (int i = 0; i < b0.GetLength(0); i++) KomsuBina("Komsu_" + i, new Vector3(b0[i, 0], 0f, b0[i, 1]), b0[i, 2], 15f, 11f, (int)b0[i, 3], Cephe("K" + i % 5, r[i % 5]), 20 + i, g);
    }

    /// VR'da sarsıntı sırasında elle kavranan kenar (dolap kenarı, kasa tezgâhı).
    static void TutunmaYeri(string ad, Vector3 k, Vector3 boyut, Transform g)
    {
        Transform t = Bos(ad, g, k, Quaternion.identity);
        t.gameObject.AddComponent<Tutunma>().tutamak = TutamakYap(t.gameObject, Vector3.zero, boyut);
    }

    static void MarketDepremIzleri(Kurulum k, MarketSenaryosu s, Transform g)
    {
        DepremEfektleri d = k.sistem.gameObject.AddComponent<DepremEfektleri>();
        d.deprem = k.deprem;
        d.kapilar = new DonerKol[0];
        d.tozlar = new[] { TavanTozu("Toz_1", -11f, -4f, -6f, 6f, g), TavanTozu("Toz_2", -4f, 3f, -6f, 6f, g), TavanTozu("Toz_3", 3f, 11f, -6f, 6f, g), TavanTozu("Toz_4", 5f, 11f, 9f, 13f, g) };
        List<GameObject> c = new List<GameObject>();
        c.Add(CatlakYap(false, 5.2f, 3.2f, 12f, -1, 1.9f, 1f, 3, g));
        c.Add(CatlakYap(true, 5.4f, 3.3f, 8f, -1, 1.2f, -0.8f, 5, g));
        c.Add(CatlakYap(false, -5.5f, 3.2f, 12f, -1, 1.6f, 1f, 8, g));
        c.Add(CatlakYap(true, 9.6f, 3.2f, 8.3f, 1, 1.4f, 1f, 13, g));
        Vector2[] p = { new Vector2(-8f, -4f), new Vector2(-3f, 5.4f), new Vector2(3.9f, 0.4f), new Vector2(5.2f, 5.6f), new Vector2(9f, -2f), new Vector2(0.5f, -3.4f), new Vector2(8.4f, 10f), new Vector2(9.5f, 12f), new Vector2(9.2f, 3.6f) };
        List<Rigidbody> r = new List<Rigidbody>();
        for (int i = 0; i < p.Length; i++) r.Add(SivaYap(p[i].x, p[i].y, 0.07f + (i * 5 % 4) * 0.022f, 900 + i * 17, g, c));
        foreach (GameObject o in c) o.SetActive(false);
        foreach (Rigidbody o in r) o.gameObject.SetActive(false);
        d.catlaklar = c.ToArray();
        d.sivalar = r.ToArray();

        ParticleSystem b = BulutSistemi("KimyasalBugu", g, new Vector3(-7.2f, 0.15f, 1.1f), BulutMat("Kimyasal", new Color(0.74f, 0.80f, 0.42f, 1f)), 4f, 7f, 0.05f, 0.14f, 0.5f, 0.9f, 2.2f, 8f, 0.20f, 60);
        var sh = b.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(1.3f, 4.6f, 0.1f);
        b.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        s.kimyasalBugu = b;

        Light l = IcIsik("CakmakAlevi", Vector3.up, g, new Color(1f, 0.62f, 0.26f), 4f, 1f, false);
        l.lightmapBakeType = LightmapBakeType.Realtime;
        s.cakmakAlevi = l;
    }

    // =================================================================
    static void MarketIsigi(MarketSenaryosu s, Transform g)
    {
        GunduzIsigi(g, 24f);
        GunesPerdesi(g, new Vector3(0f, 4.0f, -8.15f), new Vector3(24.6f, 0.9f, 0.28f));
        GunesPerdesi(g, new Vector3(0f, 4.5f, 0f), new Vector3(24.6f, 0.1f, 16.6f));
        GunesPerdesi(g, new Vector3(8f, 4.5f, 11.2f), new Vector3(8.6f, 0.1f, 6.4f));
        foreach (Vector2 v in new[] { new Vector2(-9.5f, 3.7f), new Vector2(-6f, 1.7f), new Vector2(-2.4f, 3.9f), new Vector2(2.2f, 3.9f) }) GunIsigiKapisi(true, v.x, 1.55f, -7.85f, 1, v.y, 2.5f, 2.6f, g);

        // Tavan ışıkları gerçek zamanlı: elektrik kesilince market gerçekten kararır.
        List<Light> tl = new List<Light>();
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 2; j++)
            {
                Light l = IcIsik("Tavan_" + i + j, new Vector3(-9f + i * 6f, 2.35f, -3.2f + j * 6.4f), g, new Color(1f, 0.98f, 0.95f), 11f, 4.4f, true);
                l.lightmapBakeType = LightmapBakeType.Realtime;
                l.shadows = LightShadows.None;
                tl.Add(l);
            }
        Light dl = IcIsik("Tavan_Depo", new Vector3(8f, 2.6f, 11f), g, new Color(1f, 0.95f, 0.86f), 8f, 2.6f, true);
        dl.lightmapBakeType = LightmapBakeType.Realtime;
        dl.shadows = LightShadows.None;
        tl.Add(dl);
        s.tavanIsiklari = tl.ToArray();
        List<Light> al = new List<Light>();
        foreach (Vector3 p in new[] { new Vector3(8f, 2.35f, 7.4f), new Vector3(11.4f, 2.25f, 11.5f) })
        {
            Light l = IcIsik("AcilIsik", p, g, new Color(0.45f, 1f, 0.62f), 5f, 1.1f, false);
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.shadows = LightShadows.None;
            al.Add(l);
        }
        s.acilIsiklar = al.ToArray();

        YansimaKur("Yansima_Market", new Vector3(-12f, 0f, -8f), new Vector3(12f, 3.6f, 8f), 1f, g);
        YansimaKur("Yansima_Depo", new Vector3(4f, 0f, 8.3f), new Vector3(12f, 3.6f, 14f), 1f, g);
        SondaHacmi(g, "SondaHacmi_Ic", new Vector3(0f, 1.75f, 3f), new Vector3(24.8f, 3.7f, 22.8f), 1, 1);
        SondaHacmi(g, "SondaHacmi_Yan", new Vector3(22f, 2f, 0f), new Vector3(24f, 4.5f, 36f), 1, 2);
        SondaHacmi(g, "SondaHacmi_Dis", new Vector3(3f, 9f, 0f), new Vector3(130f, 20f, 100f), 2, 3);
        foreach (Renderer r in GameObject.Find("--- DIS CEVRE ---").GetComponentsInChildren<Renderer>()) r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        PozlamaHacmi("Pozlama_Market", new Vector3(-12f, -0.1f, -8f), new Vector3(12f, 3.6f, 14f), 0.10f, 1.2f, g);
        IsikHaritasiAyari();
    }
}
