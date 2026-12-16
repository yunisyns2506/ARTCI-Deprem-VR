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
}
