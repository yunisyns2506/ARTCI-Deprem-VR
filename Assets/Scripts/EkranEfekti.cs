using UnityEngine;

/// <summary>
/// Oyuncunun gözünün hemen önüne konan yarı saydam bir perde:
///  - Dumanın içinde dik yürürken ekran kararır ve oyuncu öksürür.
///  - Hasar alınca ekran kısa süre kızarır.
/// Hem VR'da hem masaüstünde çalışır (kameraya bağlanır).
/// </summary>
public class EkranEfekti : MonoBehaviour
{
    [Tooltip("Saydam, ışıktan etkilenmeyen materyal (sahne kurucu oluşturur).")]
    public Material perdeMateryali;
    public float dumanKoyulugu = 0.72f;
    public float oksurukAraligi = 2.2f;

    GameObject perde;
    Material perdeKopya;
    Transform bagliKamera;
    float dumanOrani;
    float oksurukSayaci;

    void LateUpdate()
    {
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu == null || oyuncu.kafa == null || perdeMateryali == null) return;

        if (perde == null || bagliKamera != oyuncu.kafa) PerdeyiKur(oyuncu.kafa);

        bool dumanda = HasarBolgesi.OyuncuDumanda || DumanKatmani.OyuncuDumanda;
        dumanOrani = Mathf.MoveTowards(dumanOrani, dumanda ? 1f : 0f, Time.deltaTime * (dumanda ? 0.8f : 1.5f));
        float kizarma = Mathf.Clamp01(oyuncu.hasarBirikimi * 0.08f);

        Color duman = new Color(0.12f, 0.12f, 0.13f, dumanOrani * dumanKoyulugu);
        Color kan = new Color(0.75f, 0.05f, 0.05f, kizarma * 0.45f);
        Color sonuc = duman.a >= kan.a ? Color.Lerp(duman, new Color(kan.r, kan.g, kan.b, duman.a), kan.a) : kan;
        sonuc.a = Mathf.Max(duman.a, kan.a);
        perdeKopya.color = sonuc;
        perde.SetActive(sonuc.a > 0.01f);

        if (dumanda)
        {
            oksurukSayaci -= Time.deltaTime;
            if (oksurukSayaci <= 0f)
            {
                oksurukSayaci = oksurukAraligi + Random.Range(-0.4f, 0.6f);
                SesUretici.Cal(SesUretici.Oksuruk, oyuncu.KafaKonumu, 0.9f);
            }
        }
        else oksurukSayaci = 0.6f;
    }

    void PerdeyiKur(Transform kamera)
    {
        if (perde != null) Destroy(perde);
        bagliKamera = kamera;
        perde = GameObject.CreatePrimitive(PrimitiveType.Quad);
        perde.name = "EkranPerdesi";
        Collider c = perde.GetComponent<Collider>();
        if (c != null) Destroy(c);
        perde.transform.SetParent(kamera, false);
        perde.transform.localPosition = new Vector3(0f, 0f, 0.12f);
        perde.transform.localRotation = Quaternion.identity;
        perde.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        if (perdeKopya == null) perdeKopya = new Material(perdeMateryali);
        Renderer r = perde.GetComponent<Renderer>();
        r.sharedMaterial = perdeKopya;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        perde.SetActive(false);
    }
}
