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

        panel.position = kafa + ileri * uzaklik + Vector3.up * yukseklikFarki;
        panel.rotation = Quaternion.LookRotation(ileri);
    }

    /// Bir butonun yazısını ve rengini değiştirir.
    public static void ButonAyarla(EtkilesimNesnesi buton, string yazi, bool aktif)
    {
        if (buton == null) return;
        TextMesh tm = buton.GetComponentInChildren<TextMesh>(true);
        if (tm != null && yazi != null) tm.text = yazi;
        buton.enabled = aktif;
        Renderer r = buton.GetComponent<Renderer>();
        if (r != null) r.material.color = aktif ? buton.butonRengi : new Color(0.32f, 0.33f, 0.35f);
    }
}
