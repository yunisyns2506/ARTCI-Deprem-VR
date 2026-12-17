using UnityEngine;

/// <summary>
/// Deprem sonrasında yapılması gereken bir görev (örn. "Ayakkabını giy", "Ocağı kapat").
/// "sira" numarası küçük olan görevler önce yapılmalıdır; sıra atlanırsa uyarılır ve karneye yazılır.
/// Görev, ilgili nesnenin olayından Tamamla() çağrılarak tamamlanır.
/// </summary>
public class Gorev : MonoBehaviour
{
    [Tooltip("Ekranda gösterilecek görev metni.")]
    public string baslik = "Görev";
    [Tooltip("Yapılma sırası (1, 2, 3...). Aynı sayıdaki görevlerin kendi arasında sırası yoktur.")]
    public int sira = 1;
    [Tooltip("Karnede doğru yapılınca yazılacak cümle.")]
    public string dogruMesaji = "";
    [Tooltip("Görev yapılmazsa ya da yanlış sırayla yapılırsa karnede gösterilecek AFAD önerisi.")]
    public string afadOnerisi = "";
    [Tooltip("İşaretliyse bu görev yapılmadan level bitirilemez.")]
    public bool zorunlu = false;
    [Tooltip("Deprem öncesi yapılan görev mi? (hazırlık aşamasında da tamamlanabilir)")]
    public bool hazirlikta = false;
    [Tooltip("Sarsıntı sırasında yapılır (Çök-Kapan-Tutun).")]
    public bool depremde = false;
    [Tooltip("Hedef listesinde gösterilmez (oyuncunun kendisi fark etmeli).")]
    public bool gizli = false;

    [Header("Durum (otomatik)")]
    public bool tamamlandi;

    public void Tamamla()
    {
        if (tamamlandi) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null && oyun.asama != OyunAsamasi.Tahliye && !(hazirlikta && oyun.asama == OyunAsamasi.Hazirlik) && !(depremde && oyun.asama == OyunAsamasi.Deprem)) return;
        tamamlandi = true;
        if (oyun != null) oyun.GorevTamamlandi(this);
    }
}
