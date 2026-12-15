// =====================================================================
//  ARTÇI — Gerçekçi Türkiye mimarisi yardımcıları
//  (çok katlı apartman/okul cepheleri, balkonlar, PVC pencere doğramaları,
//   sigorta panosu, bahçe duvarı ve yapı kolon/kirişleri)
// =====================================================================

using UnityEngine;

public static partial class ArtciSahneKurucu
{
    /// Gerçekçi PVC (Pimapen) pencere doğraması + mermer denizlik + orta kayıt.
    /// zEkseniBoyunca = true ise pencere Z ekseni boyunca uzanan (X sabit) duvardadır.
    static void PencereCerceveKur(string ad, Vector3 merkez, float genislik, float yukseklik, bool zEkseniBoyunca, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = merkez;
        kok.transform.rotation = Quaternion.Euler(0f, zEkseniBoyunca ? 90f : 0f, 0f);
        kok.transform.SetParent(grup, true);

        const float cer = 0.06f;
        const float der = 0.19f;
        float yg = genislik * 0.5f;
        float yy = yukseklik * 0.5f;

        Susle(Parca(kok, "Ust", new Vector3(0f, yy - cer * 0.5f, 0f), new Vector3(genislik, cer, der), "Beyaz"));
        Susle(Parca(kok, "Alt", new Vector3(0f, -yy + cer * 0.5f, 0f), new Vector3(genislik, cer, der), "Beyaz"));
        Susle(Parca(kok, "Sol", new Vector3(-yg + cer * 0.5f, 0f, 0f), new Vector3(cer, yukseklik, der), "Beyaz"));
        Susle(Parca(kok, "Sag", new Vector3(yg - cer * 0.5f, 0f, 0f), new Vector3(cer, yukseklik, der), "Beyaz"));
        Susle(Parca(kok, "OrtaKayit", Vector3.zero, new Vector3(0.05f, yukseklik - cer * 2f, 0.08f), "Beyaz"));
        Susle(Parca(kok, "Denizlik", new Vector3(0f, -yy - 0.02f, 0f), new Vector3(genislik + 0.12f, 0.04f, 0.25f), "Mermer"));
    }

    /// Türkiye'deki gerçek çok katlı apartman bloğu (dış çevre / komşu binalar için).
    /// Kat silmeleri, pencereler (gece bazıları ışıklı), balkon korkulukları ve çatı parapeti içerir.
    static GameObject DisApartmanKur(string ad, Vector3 tabanMerkez, float genislik, float derinlik, int katSayisi,
        string cepheMat, float yAci, bool geceMi, int tohum, Transform grup)
    {
        const float katH = 3.0f;
        float toplamH = katSayisi * katH;
        GameObject kok = new GameObject(ad);
        kok.transform.position = tabanMerkez;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        // Ana gövde + zemin kat koyu taş kaplama + çatı parapeti
        Parca(kok, "Govde", new Vector3(0f, toplamH * 0.5f, 0f), new Vector3(genislik, toplamH, derinlik), cepheMat);
        Susle(Parca(kok, "Zemin_Bant", new Vector3(0f, 1.45f, 0f), new Vector3(genislik + 0.06f, 2.9f, derinlik + 0.06f), "Beton"));
        Susle(Parca(kok, "Cati_Parapet", new Vector3(0f, toplamH + 0.25f, 0f), new Vector3(genislik + 0.16f, 0.5f, derinlik + 0.16f), "Beton"));
        Susle(Parca(kok, "Cati_Ust", new Vector3(0f, toplamH + 0.05f, 0f), new Vector3(genislik - 0.1f, 0.08f, derinlik - 0.1f), "Kiremit"));

        // Giriş saçağı ve camlı bina kapısı (+Z ön cephe)
        float onZ = derinlik * 0.5f;
        Susle(Parca(kok, "Giris_Kapi", new Vector3(0f, 1.15f, onZ + 0.03f), new Vector3(1.5f, 2.3f, 0.06f), "Metal_Koyu"));
        Susle(Parca(kok, "Giris_Sacak", new Vector3(0f, 2.55f, onZ + 0.55f), new Vector3(2.4f, 0.12f, 1.1f), "Beton"));

        System.Random r = new System.Random(tohum);
        int pencereSayisi = Mathf.Clamp(Mathf.FloorToInt(genislik / 2.8f), 2, 5);
        float adimX = genislik / (pencereSayisi + 0.4f);

        for (int kat = 1; kat < katSayisi; kat++)
        {
            float cy = kat * katH;
            // Kat silmesi (yatay beton şerit)
            Susle(Parca(kok, "Silme_" + kat, new Vector3(0f, cy, 0f), new Vector3(genislik + 0.12f, 0.12f, derinlik + 0.12f), "Beyaz"));

            // Ön (+Z) ve arka (-Z) pencereler
            for (int yuz = -1; yuz <= 1; yuz += 2)
            {
                float z = yuz * (onZ + 0.02f);
                for (int i = 0; i < pencereSayisi; i++)
                {
                    float px = (i - (pencereSayisi - 1) * 0.5f) * adimX;
                    bool isikli = geceMi && r.NextDouble() < 0.32;
                    string camMat = isikli ? "Pencere_Isikli" : "Pencere_Koyu";
                    Susle(Parca(kok, "Pencere_" + kat + "_" + (yuz > 0 ? "O" : "A") + "_" + i,
                        new Vector3(px, cy + 1.55f, z), new Vector3(1.25f, 1.3f, 0.04f), camMat));
                    Susle(Parca(kok, "Cerceve_" + kat + "_" + (yuz > 0 ? "O" : "A") + "_" + i,
                        new Vector3(px, cy + 0.88f, z + yuz * 0.02f), new Vector3(1.36f, 0.07f, 0.1f), "Beyaz"));
                }

                // Her katta ön cephede balkon
                if (yuz > 0)
                {
                    float bx = (kat % 2 == 0 ? -1f : 1f) * Mathf.Min(genislik * 0.25f, 2.2f);
                    Susle(Parca(kok, "Balkon_Taban_" + kat, new Vector3(bx, cy + 0.08f, onZ + 0.55f), new Vector3(2.4f, 0.16f, 1.1f), "Beton"));
                    Susle(Parca(kok, "Balkon_On_" + kat, new Vector3(bx, cy + 0.62f, onZ + 1.07f), new Vector3(2.4f, 0.92f, 0.08f), cepheMat));
                    Susle(Parca(kok, "Balkon_Kork_" + kat, new Vector3(bx, cy + 1.12f, onZ + 1.07f), new Vector3(2.42f, 0.05f, 0.05f), "Metal_Koyu"));
                }
            }
        }
        return kok;
    }

    /// Oynanabilir 1. katın üstüne gerçekçi üst katlar, pencereler, balkonlar ve çatı parapeti ekler.
    /// Böylece okul 3 katlı, ev ve apartman 5 katlı gerçek Türkiye binalarına dönüşür.
    static void UstKatlarKur(string ad, float x0, float x1, float z0, float z1, float baslangicY,
        int ustKatSayisi, float katH, string cepheMat, bool balkonlu, bool geceMi, int tohum, Transform grup)
    {
        float g = x1 - x0;
        float d = z1 - z0;
        float mx = (x0 + x1) * 0.5f;
        float mz = (z0 + z1) * 0.5f;
        float toplamH = ustKatSayisi * katH;

        GameObject kok = new GameObject(ad);
        kok.transform.position = new Vector3(mx, baslangicY, mz);
        kok.transform.SetParent(grup, true);

        // Üst kat gövdesi + çatı parapeti + çatı kiremit görünümü
        Susle(Parca(kok, "UstGovde", new Vector3(0f, toplamH * 0.5f, 0f), new Vector3(g, toplamH, d), cepheMat));
        Susle(Parca(kok, "Cati_Parapet", new Vector3(0f, toplamH + 0.3f, 0f), new Vector3(g + 0.22f, 0.6f, d + 0.22f), "Beton"));
        Susle(Parca(kok, "Cati_Etek", new Vector3(0f, toplamH + 0.04f, 0f), new Vector3(g + 0.35f, 0.14f, d + 0.35f), "Kiremit"));

        System.Random r = new System.Random(tohum);
        int xAdet = Mathf.Clamp(Mathf.FloorToInt(g / 2.7f), 2, 5);
        int zAdet = Mathf.Clamp(Mathf.FloorToInt(d / 2.7f), 2, 4);

        for (int kat = 0; kat < ustKatSayisi; kat++)
        {
            float cy = kat * katH;
            // Yatay kat silmesi
            Susle(Parca(kok, "KatSilme_" + kat, new Vector3(0f, cy, 0f), new Vector3(g + 0.14f, 0.14f, d + 0.14f), "Beyaz"));

            // +Z ve -Z cephe pencereleri
            for (int yuz = -1; yuz <= 1; yuz += 2)
            {
                float pz = yuz * (d * 0.5f + 0.02f);
                for (int i = 0; i < xAdet; i++)
                {
                    float px = (i - (xAdet - 1) * 0.5f) * (g / (xAdet + 0.4f));
                    string cam = (geceMi && r.NextDouble() < 0.28) ? "Pencere_Isikli" : "Pencere_Koyu";
                    Susle(Parca(kok, "P_Z_" + kat + "_" + yuz + "_" + i, new Vector3(px, cy + katH * 0.52f, pz), new Vector3(1.35f, 1.35f, 0.04f), cam));
                    Susle(Parca(kok, "D_Z_" + kat + "_" + yuz + "_" + i, new Vector3(px, cy + katH * 0.52f - 0.7f, pz + yuz * 0.03f), new Vector3(1.46f, 0.07f, 0.12f), "Beyaz"));
                }
                if (balkonlu)
                {
                    float bx = ((kat + (yuz > 0 ? 0 : 1)) % 2 == 0 ? -1f : 1f) * Mathf.Min(g * 0.25f, 2.6f);
                    Susle(Parca(kok, "Balkon_Tab_" + kat + "_" + yuz, new Vector3(bx, cy + 0.08f, yuz * (d * 0.5f + 0.55f)), new Vector3(2.6f, 0.16f, 1.1f), "Beton"));
                    Susle(Parca(kok, "Balkon_Duvar_" + kat + "_" + yuz, new Vector3(bx, cy + 0.6f, yuz * (d * 0.5f + 1.06f)), new Vector3(2.6f, 0.9f, 0.08f), cepheMat));
                    Susle(Parca(kok, "Balkon_Demir_" + kat + "_" + yuz, new Vector3(bx, cy + 1.1f, yuz * (d * 0.5f + 1.06f)), new Vector3(2.62f, 0.05f, 0.05f), "Metal_Koyu"));
                }
            }

            // +X ve -X cephe pencereleri
            for (int yuz = -1; yuz <= 1; yuz += 2)
            {
                float px = yuz * (g * 0.5f + 0.02f);
                for (int i = 0; i < zAdet; i++)
                {
                    float pz = (i - (zAdet - 1) * 0.5f) * (d / (zAdet + 0.4f));
                    string cam = (geceMi && r.NextDouble() < 0.25) ? "Pencere_Isikli" : "Pencere_Koyu";
                    Susle(Parca(kok, "P_X_" + kat + "_" + yuz + "_" + i, new Vector3(px, cy + katH * 0.52f, pz), new Vector3(0.04f, 1.35f, 1.35f), cam));
                    Susle(Parca(kok, "D_X_" + kat + "_" + yuz + "_" + i, new Vector3(px + yuz * 0.03f, cy + katH * 0.52f - 0.7f, pz), new Vector3(0.12f, 0.07f, 1.46f), "Beyaz"));
                }
            }
        }
    }

    /// Zemin kat cephe pencereleri (oynanmayan zemin katın boş beton kutu görünmesini önler).
    static void ZeminKatPencereleriKur(string ad, float x0, float x1, float z0, float z1, float katH, bool geceMi, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
        kok.transform.SetParent(grup, true);
        float g = x1 - x0;
        float d = z1 - z0;
        int xAdet = Mathf.Clamp(Mathf.FloorToInt(g / 2.8f), 2, 4);
        int zAdet = Mathf.Clamp(Mathf.FloorToInt(d / 2.8f), 2, 3);
        string cam = geceMi ? "Pencere_Koyu" : "Pencere_Koyu";

        for (int yuz = -1; yuz <= 1; yuz += 2)
        {
            float pz = yuz * (d * 0.5f + 0.02f);
            for (int i = 0; i < xAdet; i++)
            {
                float px = (i - (xAdet - 1) * 0.5f) * (g / (xAdet + 0.5f));
                Susle(Parca(kok, "ZP_Z_" + yuz + "_" + i, new Vector3(px, katH * 0.54f, pz), new Vector3(1.3f, 1.3f, 0.04f), cam));
                Susle(Parca(kok, "ZD_Z_" + yuz + "_" + i, new Vector3(px, katH * 0.54f - 0.68f, pz + yuz * 0.03f), new Vector3(1.42f, 0.07f, 0.12f), "Beyaz"));
            }
            float px2 = yuz * (g * 0.5f + 0.02f);
            for (int i = 0; i < zAdet; i++)
            {
                float pz2 = (i - (zAdet - 1) * 0.5f) * (d / (zAdet + 0.5f));
                Susle(Parca(kok, "ZP_X_" + yuz + "_" + i, new Vector3(px2, katH * 0.54f, pz2), new Vector3(0.04f, 1.3f, 1.3f), cam));
            }
        }
    }

    /// Türkiye'deki ev girişlerindeki duvar tipi sigorta kutusu + fiziksel inen ana şalter.
    /// yAci: kutunun ön yüzü -Z (oyuncuya dönük) olacak şekilde yön.
    static EtkilesimNesnesi SigortaKutusuKur(string ad, Vector3 konum, float yAci, Transform grup, params Light[] kapatilacakIsiklar)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        Susle(Parca(kok, "Kasa", new Vector3(0f, 0f, 0.025f), new Vector3(0.32f, 0.42f, 0.06f), "Beyaz"));
        Susle(Parca(kok, "IcPanel", new Vector3(0f, 0f, -0.008f), new Vector3(0.26f, 0.34f, 0.012f), "Metal_Gri"));
        // Yan sigortalar (süs)
        for (int i = 0; i < 4; i++)
            Susle(Parca(kok, "Sigorta_" + (i + 1), new Vector3(-0.08f + i * 0.045f, 0.05f, -0.022f), new Vector3(0.03f, 0.075f, 0.022f), "Metal_Koyu"));

        // Ana şalter kolu (kırmızı, tıklanınca aşağı iner)
        GameObject kolMentese = new GameObject("AnaSalter_Mentese");
        kolMentese.transform.SetParent(kok.transform, false);
        kolMentese.transform.localPosition = new Vector3(0.075f, -0.04f, -0.015f);
        kolMentese.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
        Susle(Parca(kolMentese, "Kol", new Vector3(0f, 0.025f, -0.02f), new Vector3(0.055f, 0.065f, 0.035f), "Kirmizi"));

        // Kırmızı enerji gösterge ışığı (şalter inince söner)
        GameObject led = Susle(Parca(kok, "Enerji_Led", new Vector3(-0.09f, -0.11f, -0.018f), new Vector3(0.028f, 0.028f, 0.012f), "Ocak_Kor"));

        // Rahat seçilebilmesi için normal collider
        BoxCollider bc = kok.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.36f, 0.46f, 0.14f);
        bc.center = new Vector3(0f, 0f, -0.01f);

        SalterKolu salter = kok.AddComponent<SalterKolu>();
        salter.kol = kolMentese.transform;
        salter.kapatilacakIsiklar = kapatilacakIsiklar;
        salter.gostergeLambasi = led.GetComponent<Renderer>();

        Yazi("Sigorta_Etiket", "ANA ŞALTER", konum + Quaternion.Euler(0f, yAci, 0f) * new Vector3(0f, 0.27f, -0.02f),
            yAci, 0.0055f, Color.white, grup);

        EtkilesimNesnesi e = Etkilesim(kok, "Elektrik şalterini kapat", true, true);
        Bagla(e, salter.Kapat);
        return e;
    }

    /// Okul bahçesi çevre duvarı ve demir korkuluklar.
    static void OkulBahceDuvariKur(float x0, float x1, float z0, float z1, Transform grup)
    {
        GameObject kok = new GameObject("Okul_Bahce_Duvari");
        kok.transform.SetParent(grup, true);
        float mx = (x0 + x1) * 0.5f;
        float mz = (z0 + z1) * 0.5f;
        float g = x1 - x0;
        float d = z1 - z0;

        // Alt beton duvar (1.1 m) + üst demir parmaklık şeridi
        Kutu("BahceDuvar_On", new Vector3(mx, 0.55f, z0), new Vector3(g, 1.1f, 0.25f), "Beton", kok.transform);
        Kutu("BahceDuvar_Sol", new Vector3(x0, 0.55f, mz), new Vector3(0.25f, 1.1f, d), "Beton", kok.transform);
        Kutu("BahceDuvar_Sag", new Vector3(x1, 0.55f, mz), new Vector3(0.25f, 1.1f, d), "Beton", kok.transform);
        Susle(Kutu("BahceKorkuluk_On", new Vector3(mx, 1.55f, z0), new Vector3(g, 0.06f, 0.06f), "Metal_Koyu", kok.transform));
        Susle(Kutu("BahceKorkuluk_Sol", new Vector3(x0, 1.55f, mz), new Vector3(0.06f, 0.06f, d), "Metal_Koyu", kok.transform));
        Susle(Kutu("BahceKorkuluk_Sag", new Vector3(x1, 1.55f, mz), new Vector3(0.06f, 0.06f, d), "Metal_Koyu", kok.transform));
        for (float x = x0; x <= x1 + 0.01f; x += 3f)
            Susle(Kutu("Direk_On_" + Mathf.RoundToInt(x), new Vector3(x, 1.35f, z0), new Vector3(0.08f, 0.6f, 0.08f), "Metal_Koyu", kok.transform));
    }
}
