using UnityEngine;

/// <summary>
/// Deprem sonrasında yapılması gereken bir görev (örn. "Ayakkabını giy", "Ocağı kapat").
/// "sira" numarası küçük olan görevler önce yapılmalıdır; sırayı atlamak ceza getirir.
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
    public int puan = 100;
    [Tooltip("İşaretliyse bu görev yapılmadan level bitirilemez.")]
    public bool zorunlu = false;
    [Tooltip("Deprem öncesi yapılan görev mi? (hazırlık aşamasında da tamamlanabilir)")]
    public bool hazirlikta = false;
    [Tooltip("Hedef listesinde gösterilmez (oyuncunun kendisi fark etmeli).")]
    public bool gizli = false;

    [Header("Durum (otomatik)")]
    public bool tamamlandi;

    public void Tamamla()
    {
        if (tamamlandi) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null && oyun.asama != OyunAsamasi.Tahliye && !(hazirlikta && oyun.asama == OyunAsamasi.Hazirlik)) return;
        tamamlandi = true;
        if (oyun != null) oyun.GorevTamamlandi(this);
    }
}
