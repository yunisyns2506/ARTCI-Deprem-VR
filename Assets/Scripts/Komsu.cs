using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tekerlekli sandalyedeki komşu. "Yardım et" seçilince oyuncunun yürüdüğü yolu
/// (ayak izlerini) takip ederek peşinden gelir. Çok geride kalırsa oyuncunun
/// biraz arkasına geçer (merdivende takılı kalmasın diye).
/// </summary>
public class Komsu : MonoBehaviour
{
    public float takipMesafesi = 1.4f;
    public float hiz = 1.7f;
    public float yetismeMesafesi = 7f;
    [Tooltip("Yardım edilince tamamlanacak görev.")]
    public Gorev yardimGorevi;

    [Header("Durum (otomatik)")]
    public bool takipEdiyor;

    readonly List<Vector3> iz = new List<Vector3>();

    public void YardimEt()
    {
        if (takipEdiyor) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null && oyun.asama != OyunAsamasi.Tahliye) return;
        takipEdiyor = true;
        iz.Clear();
        if (yardimGorevi != null) yardimGorevi.Tamamla();
        if (oyun != null) oyun.Uyar("Komşun: \"Sağ ol evladım!\" Seni takip ediyor. Asansör değil, merdiven!");
    }

    public bool OyuncununYanindaMi(float mesafe)
    {
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu == null) return false;
        return takipEdiyor && Vector3.Distance(transform.position, oyuncu.AyakKonumu) <= mesafe;
    }

    void Update()
    {
        if (!takipEdiyor) return;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu == null) return;

        Vector3 ayak = oyuncu.AyakKonumu;
        if (iz.Count == 0 || Vector3.Distance(iz[iz.Count - 1], ayak) > 0.35f)
        {
            iz.Add(ayak);
            if (iz.Count > 300) iz.RemoveAt(0);
        }

        float uzaklik = Vector3.Distance(transform.position, ayak);

        if (uzaklik > yetismeMesafesi)
        {
            // İzde oyuncunun ~2 m gerisindeki noktaya geç.
            for (int i = iz.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(iz[i], ayak) >= 2f)
                {
                    transform.position = iz[i];
                    iz.RemoveRange(0, i + 1);
                    break;
                }
            }
            return;
        }

        if (uzaklik <= takipMesafesi || iz.Count == 0) return;

        Vector3 hedef = iz[0];
        Vector3 yon = hedef - transform.position;
        float adim = hiz * Time.deltaTime;
        if (yon.magnitude <= adim)
        {
            transform.position = hedef;
            iz.RemoveAt(0);
        }
        else
        {
            transform.position += yon.normalized * adim;
        }

        Vector3 yatay = new Vector3(yon.x, 0f, yon.z);
        if (yatay.sqrMagnitude > 0.0004f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(yatay), 6f * Time.deltaTime);
    }
}
