using UnityEngine;

/// <summary>
/// Yanlış bir hareketin cezası (örn. depremden sonra asansör butonuna basmak).
/// EtkilesimNesnesi seçilince Uygula() çağrılır: puan düşer, uyarı çıkar, karneye yazılır.
/// </summary>
public class CezaNesnesi : MonoBehaviour
{
    public int puanCezasi = 100;
    [TextArea] public string uyari = "Bu yanlış bir hareket!";
    [TextArea] public string karneOlayi = "Yanlış hareket";
    [TextArea] public string afadOnerisi = "";
    [Tooltip("İşaretliyse yalnızca deprem bittikten sonra ceza verir.")]
    public bool sadeceTahliyede = true;

    public void Uygula()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun == null) return;
        if (sadeceTahliyede && oyun.asama != OyunAsamasi.Tahliye) return;
        oyun.Ceza(puanCezasi, uyari, karneOlayi, afadOnerisi);
    }
}
