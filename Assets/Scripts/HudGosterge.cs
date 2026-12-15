using System.Text;
using UnityEngine;

/// <summary>
/// Can, süre, puan, görevler ve mesajları 3B yazı (TextMesh) olarak gösterir.
/// Yazı oyuncunun önünde, bakış yönünün biraz altında yumuşakça durur.
/// </summary>
public class HudGosterge : MonoBehaviour
{
    public TextMesh yazi;

    [Header("Konum")]
    public bool kafayiTakipEt = true;
    public float uzaklik = 1.5f;
    public float yukseklikFarki = -0.35f;
    public float yumusaklik = 5f;

    [Tooltip("Mesaj bu kadar harften sonra alt satıra geçer.")]
    public int satirUzunlugu = 44;

    readonly StringBuilder sb = new StringBuilder();

    void LateUpdate()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (yazi == null || oyun == null || oyuncu == null) return;

        // Sonuç ya da soru paneli açıkken HUD sadeleşir.
        yazi.text = MetniHazirla(oyun, oyuncu);

        if (!kafayiTakipEt || oyuncu.kafa == null) return;

        Transform kafa = oyuncu.kafa;
        Vector3 ileri = oyuncu.YatayBakis;
        Vector3 hedef = kafa.position + ileri * uzaklik + Vector3.up * yukseklikFarki;
        float oran = Mathf.Clamp01(yumusaklik * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, hedef, oran);

        Vector3 yon = transform.position - kafa.position;
        if (yon.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(yon);
    }

    string MetniHazirla(OyunYoneticisi oyun, OyuncuDurumu oyuncu)
    {
        sb.Length = 0;
        if (oyun.asama == OyunAsamasi.Basarili || oyun.asama == OyunAsamasi.Basarisiz || oyun.asama == OyunAsamasi.Soru)
        {
            sb.Append("PUAN ").Append(oyuncu.puan);
            return sb.ToString();
        }

        sb.Append(oyun.canEtiketi).Append(' ').Append(Mathf.CeilToInt(oyuncu.can));
        bool sureVar = oyun.asama != OyunAsamasi.Tahliye || oyun.tahliyeSuresi > 0f;
        if (sureVar)
        {
            int saniye = Mathf.Max(0, Mathf.CeilToInt(oyun.kalanSure));
            sb.Append("    SÜRE ").Append(saniye / 60).Append(':').Append((saniye % 60).ToString("00"));
        }
        sb.Append("    PUAN ").Append(oyuncu.puan).Append('\n');

        if (oyun.asama == OyunAsamasi.Hazirlik && oyun.toplamTehlike > 0)
            sb.Append("Tehlike: ").Append(oyun.bulunanTehlike).Append(" / ").Append(oyun.toplamTehlike).Append('\n');
        else if (oyun.asama == OyunAsamasi.Deprem)
            sb.Append(oyuncu.guvenliBolgede ? "GÜVENDESİN" : "AÇIKTASIN!").Append('\n');

        EnkazYoneticisi enkaz = EnkazYoneticisi.Ornek;
        if (enkaz != null) sb.Append(enkaz.DurumYazisi).Append('\n');

        if (oyun.ArtciSuruyor && oyun.deprem != null)
            sb.Append(oyun.deprem.OyuncuKorunuyor(oyuncu) ? "ARTÇI! Korunuyorsun, bekle." : "ARTÇI! ÇÖK, BAŞINI KORU!").Append('\n');

        sb.Append(Karne.SatirlaraBol(oyun.mesaj, satirUzunlugu));

        if ((oyun.asama == OyunAsamasi.Hazirlik || oyun.asama == OyunAsamasi.Tahliye) && oyun.gorevler != null && oyun.gorevler.Length > 0)
        {
            sb.Append('\n');
            for (int i = 0; i < oyun.gorevler.Length; i++)
            {
                Gorev g = oyun.gorevler[i];
                if (g == null) continue;
                sb.Append('\n').Append(g.tamamlandi ? "[✓] " : "[ ] ").Append(g.baslik);
            }
            if (oyun.asama == OyunAsamasi.Tahliye && oyun.komsu != null && oyun.komsu.takipEdiyor)
                sb.Append('\n').Append(oyun.komsu.OyuncununYanindaMi(4.5f) ? "Komşun yanında" : "Komşun geride kaldı!");
        }

        if (!string.IsNullOrEmpty(oyun.uyari))
            sb.Append("\n\n>> ").Append(Karne.SatirlaraBol(oyun.uyari, satirUzunlugu));

        return sb.ToString();
    }
}
