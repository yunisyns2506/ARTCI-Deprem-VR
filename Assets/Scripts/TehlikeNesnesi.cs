using UnityEngine;

/// <summary>
/// Hazırlık aşamasında oyuncunun seçebildiği nesne (Level 1).
/// gercekTehlike = true  -> depremde tehlikeli (doğru seçim, puan kazandırır)
/// gercekTehlike = false -> tuzak, aslında zararsız (yanlış seçim, puan götürür)
/// VR'da XR Simple Interactable, masaüstünde sol tık Sec()'i çağırır.
/// </summary>
public class TehlikeNesnesi : MonoBehaviour
{
    [Tooltip("İşaretliyse gerçek tehlike, değilse tuzak nesne.")]
    public bool gercekTehlike = true;

    [Tooltip("Seçilince ekranda gösterilecek kısa açıklama.")]
    public string aciklama = "";

    public int dogruPuan = 100;
    public int yanlisCeza = 50;

    [Tooltip("Bu nesne daha önce seçildi mi? (otomatik)")]
    public bool secildi = false;

    static readonly Color DogruRenk = new Color(0.25f, 0.8f, 0.35f);
    static readonly Color YanlisRenk = new Color(0.9f, 0.25f, 0.2f);

    public void Sec()
    {
        if (secildi) return;

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null && oyun.asama != OyunAsamasi.Hazirlik)
        {
            if (oyun.asama == OyunAsamasi.Deprem) oyun.Uyar("Şimdi değil! Güvenli yere geç.");
            return;
        }

        secildi = true;
        Boya(gercekTehlike ? DogruRenk : YanlisRenk);
        SesUretici.Cal(gercekTehlike ? SesUretici.Dogru : SesUretici.Hata, transform.position, 0.6f);

        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu != null) oyuncu.PuanEkle(gercekTehlike ? dogruPuan : -yanlisCeza);

        if (oyun != null)
        {
            string baslik = gercekTehlike ? "DOĞRU! +" + dogruPuan : "YANLIŞ! -" + yanlisCeza;
            oyun.NesneSecildi(this, baslik + "  " + aciklama);
        }
    }

    void Boya(Color renk)
    {
        Renderer[] parcalar = GetComponentsInChildren<Renderer>();
        for (int i = 0; i < parcalar.Length; i++)
            parcalar[i].material.color = renk;
    }
}
