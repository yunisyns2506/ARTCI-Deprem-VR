using UnityEngine;

/// <summary>
/// Deprem çantasına konacak eşya (su, konserve, fener, düdük, ilaç...).
/// Elle tutulur; açık çantanın ağzına bırakılınca küçülerek içine yerleşir.
/// </summary>
public class CantaEsyasi : ElNesnesi
{
    public string esyaAdi = "Su";
    [Tooltip("Çantanın üstündeki listede görünen yer ipucu (\"mutfak\").")]
    public string yeri = "";
    public bool cantayaKondu;

    /// Eşya çantaya girerken elden ve fizikten çıkarılır.
    public void CantayaGir()
    {
        cantayaKondu = true;
        EldenBirak();
        if (tutma != null) tutma.enabled = false;
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = false;
        if (govde != null) { govde.isKinematic = true; govde.interpolation = RigidbodyInterpolation.None; }
    }
}
