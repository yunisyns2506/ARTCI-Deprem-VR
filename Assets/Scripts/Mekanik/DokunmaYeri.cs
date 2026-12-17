using UnityEngine;

/// <summary>
/// VR'da parmakla dokunulan yer (asansör düğmesi, duvardaki plan). Parmak ucu kutuya girince aynı nesnedeki
/// EtkilesimNesnesi seçilir; parmak çıkmadan yeniden sayılmaz. İstenirse yakından bakmak da yeter.
/// </summary>
[RequireComponent(typeof(EtkilesimNesnesi))]
public class DokunmaYeri : MonoBehaviour
{
    public Vector3 merkez;
    public Vector3 boyut = new Vector3(0.14f, 0.2f, 0.10f);
    [Tooltip("0'dan büyükse: bu uzaklıktan 1,2 saniye bakınca da seçilir (metre).")]
    public float bakisUzakligi;

    EtkilesimNesnesi e;
    bool iceride;
    float bakis;

    void Awake() { e = GetComponent<EtkilesimNesnesi>(); }

    void Update()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (VrElGorseli.Ornek == null || o == null || o.kafa == null || OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik) return;
        Bounds b = new Bounds(merkez, boyut);
        bool var = false;
        for (int i = 0; i < 2 && !var; i++) var = b.Contains(transform.InverseTransformPoint(VrElGorseli.Ornek.ParmakUcu(i == 0)));
        if (var && !iceride) { OyuncuEli.Titret(OyuncuEli.Yakin(transform.position), 0.5f, 0.06f); e.Sec(); }
        iceride = var;
        if (bakisUzakligi <= 0f) return;
        Vector3 f = transform.TransformPoint(merkez) - o.kafa.position;
        bakis = f.magnitude < bakisUzakligi && Vector3.Angle(f, o.kafa.forward) < 16f ? bakis + Time.deltaTime : 0f;
        if (bakis > 1.2f) { bakis = -1000f; e.Sec(); }
    }
}
