using UnityEngine;

/// <summary>
/// Antredeki açık Afet Çantası istasyonu. Oyuncu fiziksel acil durum eşyalarını
/// çantanın yakınına getirdiğinde (VR'da içine bırakınca veya masaüstünde F/Sol tıkla)
/// sayaç (0/5 -> 5/5) güncellenir ve görev tamamlanır.
/// </summary>
public class AfetCantasi : MonoBehaviour
{
    public Gorev gorev;
    public TMPro.TextMeshPro sayacYazisi;
    public GameObject hedefHalka;
    public int toplamEsya = 5;
    public float yakalamaMesafesi = 0.55f;

    public int konulan;
    string temelBaslik;

    void Start()
    {
        if (gorev != null) temelBaslik = gorev.baslik;
        Guncelle();
    }

    void Update()
    {
        if (konulan >= toplamEsya) return;

        // Yakına bırakılan veya VR eliyle çantanın içine uzatılan eşyayı al
        CantaEsyasi[] esyalar = FindObjectsByType<CantaEsyasi>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < esyalar.Length; i++)
        {
            CantaEsyasi e = esyalar[i];
            if (e == null || e.cantayaKondu) continue;
            if (Vector3.Distance(e.transform.position, transform.position) <= yakalamaMesafesi)
            {
                EsyaEkle(e);
                return;
            }
        }
    }

    public bool EsyaEkle(CantaEsyasi esya)
    {
        if (esya == null || esya.cantayaKondu || konulan >= toplamEsya) return false;
        esya.CantayaKoy();
        konulan++;
        Guncelle();
        SesUretici.Cal(SesUretici.Dogru, transform.position, 0.55f);

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (konulan >= toplamEsya)
        {
            if (hedefHalka != null) hedefHalka.SetActive(false);
            if (gorev != null) gorev.Tamamla();
            if (oyun != null) oyun.Uyar("Afet çantan hazır! (" + konulan + "/" + toplamEsya + ")");
        }
        else if (oyun != null)
        {
            oyun.Uyar(esya.esyaAdi + " çantaya eklendi (" + konulan + "/" + toplamEsya + ")");
        }
        return true;
    }

    void Guncelle()
    {
        if (gorev != null && !string.IsNullOrEmpty(temelBaslik))
            gorev.baslik = temelBaslik + " (" + konulan + "/" + toplamEsya + ")";
        if (sayacYazisi != null)
        {
            sayacYazisi.text = konulan >= toplamEsya
                ? "AFET ÇANTASI HAZIR ✓"
                : "AFET ÇANTASI\n" + konulan + " / " + toplamEsya;
            sayacYazisi.color = konulan >= toplamEsya ? new Color(0.35f, 1f, 0.45f) : Color.white;
        }
    }
}
