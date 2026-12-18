using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Çizim yükünü azaltır (masaüstü ve VR):
///  • Ekranda çok küçük görünen eşya hiç çizilmez: her eşyaya tek seviyeli bir LODGroup eklenir, eşya ekran
///    yüksekliğinin <see cref="gizlemeOrani"/>'ndan küçük kalınca çizilmez (gölgesi de çizilmez). Duvar, bina
///    gibi büyük yapılara dokunulmaz. Modellerin kendi detay seviyeleri (Mesh LOD) bundan bağımsız çalışır.
///  • Avuç içi kadar küçük eşyalar gerçek zamanlı gölge düşürmez (pişmiş gölgeleri kalır).
/// Oyuncunun kendi elleri, yazılar ve zaten LODGroup'u olan nesneler atlanır.
/// </summary>
public class UzakCizim : MonoBehaviour
{
    [Tooltip("Ekran yüksekliğine oranla bundan küçük görünen eşya çizilmez (Kalite ayarındaki LOD Bias ile çarpılır).")]
    public float gizlemeOrani = 0.015f;
    [Tooltip("Bu boydan (m) büyük yapılar hiç gizlenmez.")]
    public float enBuyukBoy = 4f;
    [Tooltip("Bu boydan (m) küçük eşyalar gerçek zamanlı gölge düşürmez.")]
    public float golgesizBoy = 0.35f;

    public int Gizlenebilen { get; private set; }

    IEnumerator Start()
    {
        yield return null;                  // sahnedeki kurulumlar bitsin
        Uygula();
    }

    void Uygula()
    {
        Transform oyuncu = OyuncuSecici.Ornek != null ? OyuncuSecici.Ornek.transform : null;
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            if (r == null || r.GetComponentInParent<LODGroup>(true) != null) continue;
            if (oyuncu != null && r.transform.IsChildOf(oyuncu)) continue;
            if (r.GetComponent<TMPro.TMP_Text>() != null || r.GetComponent<TextMesh>() != null) continue;
            MeshFilter f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            Vector3 b = Vector3.Scale(f.sharedMesh.bounds.size, r.transform.lossyScale);
            float boy = Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(b.y), Mathf.Abs(b.z));
            if (boy < 1e-4f) continue;
            if (boy < golgesizBoy && r.shadowCastingMode == ShadowCastingMode.On) r.shadowCastingMode = ShadowCastingMode.Off;
            if (boy > enBuyukBoy) continue;
            LODGroup g = r.gameObject.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(gizlemeOrani, new Renderer[] { r }) });
            g.RecalculateBounds();
            Gizlenebilen++;
        }
    }
}
