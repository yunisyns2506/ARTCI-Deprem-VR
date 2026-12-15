using UnityEngine;

/// <summary>
/// Sigorta kutusundaki ana elektrik şalteri. Kapatılınca kol fiziksel olarak aşağı
/// iner, bağlı ev ışıklarını söndürür ve uyarı sesini çalar.
/// </summary>
public class SalterKolu : MonoBehaviour
{
    public Transform kol;
    public Light[] kapatilacakIsiklar = new Light[0];
    public Renderer gostergeLambasi;

    bool kapali;

    public void Kapat()
    {
        if (kapali) return;
        kapali = true;
        if (kol != null) kol.localRotation = Quaternion.Euler(45f, 0f, 0f);
        for (int i = 0; i < kapatilacakIsiklar.Length; i++)
            if (kapatilacakIsiklar[i] != null) kapatilacakIsiklar[i].enabled = false;
        if (gostergeLambasi != null) gostergeLambasi.enabled = false;
        SesUretici.Cal(SesUretici.Vurma, transform.position, 0.45f);
    }
}
