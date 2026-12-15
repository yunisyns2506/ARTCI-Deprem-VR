// =====================================================================
//  ARTÇI — FİNAL: ENKAZ ALTI
//  Yıkılan binanın altında küçük bir boşlukta sıkışmışsın, yürüyemezsin.
//  Enerjin yavaşça azalır. Kurtarma ekibi "SESSİZLİK" dediğinde düdük çal
//  ya da boruya vur. Bağırmak enerjini tüketir. Ağzını bezle kapatırsan
//  tozdan korunursun. 3 işaret duyulunca kurtarılırsın.
// =====================================================================

using UnityEditor.Events;
using UnityEngine;

public static partial class ArtciSahneKurucu
{
    static void EnkazSahnesiniKur()
    {
        Transform gIsik = Grup("--- ISIKLAR ---");
        Transform gEnkaz = Grup("--- ENKAZ ---");
        Transform gEsya = Grup("--- KULLANILABILIR ESYALAR ---");

        AtmosferKur(AtmosferTuru.Enkaz, gIsik, new Vector3(0f, 0.9f, 0f), new Vector3(4f, 3f, 4f));
        // Çatlaktan içeri vuran dramatik gün ışığı huzmesi + hafif sekme ışığı
        GameObject spotObj = new GameObject("Catlaktan_Sizan_GunIsigi");
        spotObj.transform.position = new Vector3(0.35f, 1.92f, 1.15f);
        spotObj.transform.LookAt(new Vector3(-0.1f, 0.25f, 0.25f));
        spotObj.transform.SetParent(gIsik, true);
        Light spot = spotObj.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.86f, 0.65f);
        spot.intensity = 4.2f;
        spot.range = 6.5f;
        spot.spotAngle = 62f;
        spot.innerSpotAngle = 28f;
        spot.shadows = LightShadows.Soft;
        Light catlak = IcIsik("Catlaktan_Sizan_Isik", new Vector3(0.3f, 1.75f, 1.0f), gIsik, new Color(1f, 0.86f, 0.68f), 4.5f, 0.75f, false);

        // ---------------- Boşluk: zemin, yıkıntı duvarları, çökmüş tavan ----------------
        zeminler.Add(Kutu("Zemin_Enkaz", new Vector3(0f, -0.05f, 0f), new Vector3(3.2f, 0.1f, 3.2f), "Enkaz_Beton", gEnkaz));
        EgikKutu("Cokmus_Doseme", new Vector3(0f, 2.05f, 0.1f), new Vector3(3.6f, 0.25f, 3.6f), new Vector3(8f, 0f, -6f), "Beton", gEnkaz);
        EgikKutu("Kiris_Capraz", new Vector3(-0.2f, 1.6f, 0.9f), new Vector3(3.4f, 0.3f, 0.3f), new Vector3(0f, 25f, 12f), "Beton", gEnkaz);
        EgikKutu("Yikinti_On", new Vector3(0f, 0.9f, 1.6f), new Vector3(3.4f, 1.8f, 0.5f), new Vector3(-8f, 0f, 3f), "Enkaz_Beton", gEnkaz);
        EgikKutu("Yikinti_Arka", new Vector3(0f, 0.9f, -1.55f), new Vector3(3.4f, 1.8f, 0.5f), new Vector3(10f, 0f, -4f), "Enkaz_Beton", gEnkaz);
        EgikKutu("Yikinti_Sol", new Vector3(-1.5f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 3.4f), new Vector3(0f, 0f, -9f), "Enkaz_Beton", gEnkaz);
        EgikKutu("Yikinti_Sag", new Vector3(1.5f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 3.4f), new Vector3(0f, 0f, 7f), "Enkaz_Beton", gEnkaz);
        System.Random r = new System.Random(5);
        for (int i = 0; i < 16; i++)
        {
            float a = (float)(r.NextDouble() * Mathf.PI * 2.0);
            float d = 0.95f + (float)r.NextDouble() * 0.35f;
            float s = 0.15f + (float)r.NextDouble() * 0.3f;
            GameObject moloz = EgikKutu("Moloz_" + (i + 1), new Vector3(Mathf.Cos(a) * d, s * 0.4f, Mathf.Sin(a) * d), new Vector3(s, s * 0.8f, s * 1.2f),
                new Vector3((float)r.NextDouble() * 40f, (float)r.NextDouble() * 180f, (float)r.NextDouble() * 40f), "Enkaz_Beton", gEnkaz);
            // Kutunun çarpışması kalır, görüntüsü kırık beton parçası olur.
            GameObject parca = EkModel("Parca", "Model_BetonParca_" + (i % 3 + 1), moloz.transform.position, 0f, null);
            if (parca == null) continue;
            parca.transform.SetParent(moloz.transform, false);
            parca.transform.localPosition = Vector3.zero;
            parca.transform.localRotation = Quaternion.identity;
            moloz.GetComponent<Renderer>().enabled = false;
        }
        Vector3[] yigin = { new Vector3(-0.95f, -0.04f, 0.9f), new Vector3(0.95f, -0.04f, 0.95f), new Vector3(0.95f, -0.04f, -0.9f), new Vector3(-0.9f, -0.04f, -1f) };
        for (int i = 0; i < yigin.Length; i++)
        {
            GameObject y = EkModel("Moloz_Yigini_" + (i + 1), "Model_Moloz", yigin[i], i * 100f, gEnkaz);
            if (y != null) y.transform.localScale = Vector3.one * 0.42f;
        }
        Susle(EgikKutu("Demir_1", new Vector3(-0.6f, 1.75f, 0.4f), new Vector3(0.025f, 0.025f, 2f), new Vector3(20f, 40f, 0f), "Demir_Pas", gEnkaz));
        Susle(EgikKutu("Demir_2", new Vector3(0.5f, 1.8f, -0.3f), new Vector3(0.025f, 0.025f, 1.8f), new Vector3(-15f, -30f, 0f), "Demir_Pas", gEnkaz));
        Susle(EgikKutu("Demir_3", new Vector3(-1.1f, 1.25f, 0.95f), new Vector3(0.02f, 0.02f, 1.4f), new Vector3(32f, -22f, 18f), "Demir_Pas", gEnkaz));
        Susle(EgikKutu("Demir_4", new Vector3(0.85f, 1.45f, 1.15f), new Vector3(0.02f, 0.02f, 1.2f), new Vector3(-25f, 35f, -12f), "Demir_Pas", gEnkaz));
        Kutu("Devrik_Dolap", new Vector3(-0.85f, 0.25f, -0.75f), new Vector3(0.9f, 0.5f, 0.45f), "Ahsap_Koyu", gEnkaz).transform.rotation = Quaternion.Euler(0f, 30f, 0f);

        // ---------------- Kullanılabilir eşyalar ----------------
        // Düdük (molozun üstünde): tut, ağzına götür, tetiğe bas
        BetonGorsel(Kutu("Dudugun_Tasi", new Vector3(0.6f, 0.4f, 0.55f), new Vector3(0.45f, 0.8f, 0.4f), "Enkaz_Beton", gEsya), 2, 0.02f, 1.04f);
        DudukKur(new Vector3(0.6f, 0.84f, 0.5f), 200f, gEsya);
        Yazi("Duduk_Etiket", "DÜDÜK", new Vector3(0.6f, 1.0f, 0.5f), 0f, 0.005f, Color.white, gEsya);

        // Boru (sağ duvar boyunca): demir çubukla vurulur
        GameObject boru = Silindir("Su_Borusu", new Vector3(1.05f, 1.05f, 0f), 0.09f, 2.6f, "Metal_Gri", gEsya);
        boru.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ColliderKaldir(boru);
        BoxCollider bc = boru.AddComponent<BoxCollider>();
        bc.size = new Vector3(2.4f, 0.9f, 2.4f);
        boru.AddComponent<Vurulabilir>();
        if (EkModel("Su_Borusu_Model", "Model_Boru", boru.transform.position, 0f, gEsya) != null)
            boru.GetComponent<Renderer>().enabled = false;
        Yazi("Boru_Etiket", "BORU", new Vector3(0.95f, 1.2f, 0.3f), 70f, 0.005f, Color.white, gEsya);

        // Demir çubuk (yerde, molozun üstünde)
        BetonGorsel(Kutu("Cubugun_Tasi", new Vector3(-0.35f, 0.2f, 0.95f), new Vector3(0.6f, 0.4f, 0.3f), "Enkaz_Beton", gEsya), 3, 0.03f, 1.0f);
        CubukKur(new Vector3(-0.35f, 0.43f, 0.9f), new Vector3(0f, 75f, 0f), gEsya);
        Yazi("Cubuk_Etiket", "DEMİR ÇUBUK", new Vector3(-0.35f, 0.58f, 0.9f), 0f, 0.0045f, Color.white, gEsya);

        // Bez
        GameObject bez = Kutu("Bez_Parcasi", new Vector3(-0.55f, 0.36f, 0.45f), new Vector3(0.3f, 0.02f, 0.25f), "Yatak_Kumas", gEsya);
        BetonGorsel(Kutu("Bezin_Tasi", new Vector3(-0.55f, 0.17f, 0.45f), new Vector3(0.4f, 0.34f, 0.35f), "Enkaz_Beton", gEsya), 1, -0.06f, 0.92f);
        Yazi("Bez_Etiket", "BEZ", new Vector3(-0.55f, 0.5f, 0.45f), 0f, 0.005f, Color.white, gEsya);

        // Bağırma "butonu": içindeki ses (karar paneli)
        GameObject bagirPanel = new GameObject("Bagir_Secenegi");
        bagirPanel.transform.position = new Vector3(-0.45f, 1.25f, 0.85f);
        bagirPanel.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
        bagirPanel.transform.SetParent(gEsya, true);
        EtkilesimNesnesi eBagir = Buton("Buton_Bagir", "BAĞIR:\n\"İMDAAAT!\"", bagirPanel.transform, Vector3.zero, new Vector2(0.3f, 0.14f), RenkKirmizi, 0.005f);

        // Toz
        ParticleSystem toz = Parcacik("Toz", gEnkaz, new Vector3(0f, 1.9f, 0f), ParcacikMat("Duman", false),
            new Color(0.55f, 0.5f, 0.45f, 0.25f), new Color(0.6f, 0.55f, 0.5f, 1f), 4f, 0.15f, 0.25f, 18f, 80f, 1.2f, true);
        toz.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // aşağı doğru dökülsün

        Transform sesNoktasi = Nokta("Kurtarma_Ekibi_Ses_Noktasi", new Vector3(0.3f, 2.8f, 2.5f), 0f, gEnkaz);

        // ---------------- Oyun sistemleri ----------------
        Kurulum k = SistemleriKur(4, Vector3.zero, 0f);
        OyunYoneticisi oyun = k.oyun;
        oyun.depremVar = false;
        oyun.tahliyeSuresi = 0f;
        oyun.canEtiketi = "ENERJİ";
        // Boşluk dar: yazılar ve sonuç paneli yakında dursun (yıkıntının arkasında kalmasın).
        k.hud.uzaklik = 0.85f;
        k.sonuc.uzaklik = 0.8f;
        k.sonuc.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
        oyun.tahliyeMesaji = "Enkaz altındasın. Sakin ol, enerjini koru. Ekip \"SESSİZLİK\" dediğinde düdüğü çal ya da demir çubukla boruya vur.";
        oyun.canBitinceMesaji = "Enerjin tükendi. Enkaz altında bağırma; sessizlik anlarında düdükle ya da vurarak işaret ver.";

        GameObject enkazNesne = new GameObject("EnkazYoneticisi");
        enkazNesne.transform.SetParent(k.sistem, true);
        EnkazYoneticisi enkaz = enkazNesne.AddComponent<EnkazYoneticisi>();
        enkaz.kurtarmaSesNoktasi = sesNoktasi;
        enkaz.catlakIsigi = catlak;
        enkaz.tozEfekti = toz;

        Gorev gBez = GorevEkle(k.sistem, "Ağzını ve burnunu bezle kapat", 1, false, 100,
            "Tozdan korunmak için ağzını ve burnunu kapattın",
            "Enkaz altında tozu solumamak için ağzını ve burnunu bir bezle kapat.");
        oyun.gorevler = new Gorev[] { gBez };
        enkaz.agizKapatmaGorevi = gBez;

        // Enkaz duvarında sade görev/rehber panosu
        GorevPanosu enkazPano = GorevPanosuKur("Enkaz_Gorev_Panosu", new Vector3(0.05f, 1.28f, 1.15f), 0f, gEsya, gBez);
        enkazPano.transform.localScale = Vector3.one * 0.42f;

        EtkilesimNesnesi eBez = Etkilesim(bez, "Bezle ağzını ve burnunu kapat", false, true);
        Bagla(eBez, gBez.Tamamla);
        UnityEventTools.AddBoolPersistentListener(eBez.secildiginde, bez.SetActive, false);
        eBagir.ipucu = "Bağır";
        Bagla(eBagir, enkaz.Bagir);
        DepremiBagla(k);
    }

    /// Küp çarpışma kutusunu korur, görüntüsünü kırık beton parçasına çevirir.
    static void BetonGorsel(GameObject kutu, int no, float yKaydir, float yOlcek)
    {
        GameObject parca = EkModel("Parca", "Model_BetonParca_" + no, kutu.transform.position, 0f, null);
        if (parca == null) return;
        parca.transform.SetParent(kutu.transform, false);
        parca.transform.localPosition = new Vector3(0f, yKaydir, 0f);
        parca.transform.localRotation = Quaternion.identity;
        parca.transform.localScale = new Vector3(1f, yOlcek, 1f);
        kutu.GetComponent<Renderer>().enabled = false;
    }
}
