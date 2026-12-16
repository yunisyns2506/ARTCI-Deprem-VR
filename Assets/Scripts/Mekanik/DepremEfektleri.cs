using UnityEngine;

/// <summary>
/// Sarsıntının görünen yüzü: tavandan toz ve sıva dökülür, duvarlarda çatlaklar belirir,
/// camlar kırılır, kapılar savrulur. Masaüstünde kamera hafif sallanır; VR'da kamera asla sallanmaz.
/// </summary>
public class DepremEfektleri : MonoBehaviour
{
    public DepremYoneticisi deprem;
    public ParticleSystem[] tozlar = new ParticleSystem[0];
    [Tooltip("Deprem ilerledikçe sırayla görünen çatlaklar.")]
    public GameObject[] catlaklar = new GameObject[0];
    [Tooltip("Tavandan kopan sıva parçaları (kapalı durur, sırayla düşer).")]
    public Rigidbody[] sivalar = new Rigidbody[0];
    public DonerKol[] kapilar = new DonerKol[0];
    [Tooltip("Mandalsız dolap kapakları ve çekmeceler: sarsıntıda kendiliğinden açılır.")]
    public DonerKol[] dolaplar = new DonerKol[0];
    [Tooltip("Masaüstünde kamera sarsıntısı (metre).")]
    public float kameraSarsinti = 0.022f;

    float[] tozOrani;
    float gecen, siradakiSiva;
    int siva, cam, dolap;

    void Awake()
    {
        tozOrani = new float[tozlar.Length];
        for (int i = 0; i < tozlar.Length; i++)
        {
            tozOrani[i] = tozlar[i].emission.rateOverTimeMultiplier;
            tozlar[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        for (int i = 0; i < catlaklar.Length; i++) if (catlaklar[i] != null) catlaklar[i].SetActive(false);
        for (int i = 0; i < sivalar.Length; i++) if (sivalar[i] != null) sivalar[i].gameObject.SetActive(false);
    }

    void Update()
    {
        float g = deprem != null ? deprem.Guc : 0f;
        MasaustuTestKontrol.sarsinti = g * kameraSarsinti;
        for (int i = 0; i < tozlar.Length; i++)
        {
            bool ac = g > 0.25f;
            if (ac && !tozlar[i].isEmitting) tozlar[i].Play();
            else if (!ac && tozlar[i].isEmitting) tozlar[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (ac) { var y = tozlar[i].emission; y.rateOverTimeMultiplier = tozOrani[i] * g; }
        }
        if (g <= 0.01f) return;

        gecen += Time.deltaTime * g;
        int n = Mathf.Min(catlaklar.Length, Mathf.FloorToInt(gecen * 0.8f));
        for (int i = 0; i < n; i++) if (catlaklar[i] != null && !catlaklar[i].activeSelf) catlaklar[i].SetActive(true);

        if (gecen > 2.5f + cam * 1.4f && cam < KirilanCam.Hepsi.Count) KirilanCam.Hepsi[cam++].Kir();

        if (dolap < dolaplar.Length && gecen > 1.2f + dolap * 0.9f)
        {
            DonerKol d = dolaplar[dolap++];
            if (d != null && d.oran < 0.3f) d.Git(Random.Range(0.45f, 0.95f));
        }

        siradakiSiva -= Time.deltaTime * g;
        if (siradakiSiva <= 0f && siva < sivalar.Length && g > 0.45f)
        {
            siradakiSiva = Random.Range(0.25f, 0.8f);
            Rigidbody r = sivalar[siva++];
            if (r != null)
            {
                r.gameObject.SetActive(true);
                r.angularVelocity = Random.insideUnitSphere * 4f;
                Destroy(r.gameObject, 90f);
            }
        }
        for (int i = 0; i < kapilar.Length; i++)
            if (kapilar[i] != null) kapilar[i].Salla(Mathf.Sin(Time.time * 7f + i * 2.1f) * g * 0.35f * Time.deltaTime);
    }

    void OnDisable() { MasaustuTestKontrol.sarsinti = 0f; }
}
