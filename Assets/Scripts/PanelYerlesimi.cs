using UnityEngine;

/// <summary>
/// 3B panelleri oyuncunun önüne yerleştirmek için yardımcı fonksiyonlar.
/// Paneller TextMesh kullanır; TextMesh kendi +Z yönüne bakan birine okunur.
/// </summary>
public static class PanelYerlesimi
{
    /// Paneli oyuncunun bakış yönünde, verilen uzaklık ve yükseklikte, oyuncuya dönük koyar.
    public static void OnuneGetir(Transform panel, float uzaklik, float yukseklikFarki)
    {
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        Vector3 kafa;
        Vector3 ileri;
        if (oyuncu != null)
        {
            kafa = oyuncu.KafaKonumu;
            ileri = oyuncu.YatayBakis;
        }
        else if (Camera.main != null)
        {
            kafa = Camera.main.transform.position;
            ileri = Camera.main.transform.forward;
            ileri.y = 0f;
            ileri = ileri.sqrMagnitude > 0.001f ? ileri.normalized : Vector3.forward;
        }
        else return;

        // Bakış yönünde duvar ya da eşya varsa en yakın boş yöne döner; hiçbir yön boş değilse
        // panel yaklaşıp aynı oranda küçülür (gözde aynı boyda görünür, duvara gömülmez).
        float enIyi = -1f;
        Vector3 yon = ileri;
        for (int i = 0; i < Acilar.Length && enIyi < 1f; i++)
        {
            Vector3 d = Quaternion.Euler(0f, Acilar[i], 0f) * ileri;
            float b = Bosluk(kafa, d, uzaklik, yukseklikFarki, OyuncuSecici.Ornek != null && OyuncuSecici.Ornek.AktifOyuncu != null ? OyuncuSecici.Ornek.AktifOyuncu.transform : null);
            if (b > enIyi + 0.05f) { enIyi = b; yon = d; }
        }
        float olcek = enIyi >= 1f ? 1f : Mathf.Clamp(enIyi * 0.92f, 0.3f, 1f);
        panel.position = kafa + (yon * uzaklik + Vector3.up * yukseklikFarki) * olcek;
        panel.rotation = Quaternion.LookRotation(yon);
        panel.localScale = Vector3.one * olcek;
    }

    static readonly float[] Acilar = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 120f, -120f, 180f };
    static readonly RaycastHit[] carpan = new RaycastHit[16];

    /// Gözden panelin köşelerine, kenarlarına ve ortasına bakar; engelsiz kısmın oranını verir (1 = tamamen boş).
    static float Bosluk(Vector3 kafa, Vector3 yon, float uzaklik, float yukseklikFarki, Transform oyuncu)
    {
        Vector3 yan = Vector3.Cross(Vector3.up, yon);
        float oran = 1f;
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                Vector3 v = yon * (uzaklik + 0.06f) + yan * (x * 0.72f) + Vector3.up * (yukseklikFarki + y * 0.6f);
                float boy = v.magnitude;
                int n = Physics.RaycastNonAlloc(kafa, v / boy, carpan, boy, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    Transform t = carpan[i].transform;
                    if (oyuncu != null && t.root == oyuncu.root) continue;
                    if (t.GetComponentInParent<ElNesnesi>() != null) continue;
                    oran = Mathf.Min(oran, carpan[i].distance / boy);
                }
            }
        return oran;
    }

    /// Bir butonun yazısını ve rengini değiştirir.
    public static void ButonAyarla(EtkilesimNesnesi buton, string yazi, bool aktif)
    {
        if (buton == null) return;
        TMPro.TextMeshPro tm = buton.GetComponentInChildren<TMPro.TextMeshPro>(true);
        if (tm != null && yazi != null) tm.text = yazi;
        buton.enabled = aktif;
        Renderer r = buton.GetComponent<Renderer>();
        if (r != null) r.material.color = aktif ? buton.butonRengi : new Color(0.32f, 0.33f, 0.35f);
    }
}
