using UnityEngine;

/// <summary>
/// Markette sarsıntıda devrilen raf. Dönme noktası devrildiği taraftaki alt kenardır; yerçekimiyle hızlanır,
/// karşı rafa yaslanınca durur ve ürünleri yere saçar. Sonradan elle kaldırılabilir.
/// </summary>
public class DevrilenRaf : MonoBehaviour
{
    [Tooltip("Devrilince yaslandığı açı (derece).")]
    public float sonAci = 73f;
    [Tooltip("Dönme ekseni (yerel).")]
    public Vector3 eksen = Vector3.back;
    [Tooltip("Devrilince görünen, yere saçılmış ürünler.")]
    public GameObject dokulen;
    public Collider kutu;
    public bool devrildi;

    float aci, hiz, kaldirHedef = -1f;
    bool dusuyor;
    Quaternion ilk;

    public float Aci { get { return aci; } }

    void Awake()
    {
        ilk = transform.localRotation;
        if (dokulen != null) dokulen.SetActive(false);
    }

    public void Devir()
    {
        if (dusuyor || devrildi) return;
        dusuyor = true;
        hiz = 6f;
        SesUretici.Cal(SesUretici.Gicirti, transform.position + Vector3.up, 0.9f);
    }

    /// Rafı verilen açıya kaldırır (iki kişi birlikte).
    public void Kaldir(float hedef) { kaldirHedef = hedef; }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dusuyor)
        {
            hiz += (18f + 230f * Mathf.Sin(aci * Mathf.Deg2Rad)) * dt;
            aci += hiz * dt;
            if (aci >= sonAci)
            {
                aci = sonAci;
                if (hiz > 45f) { hiz = -hiz * 0.14f; SesUretici.Cal(SesUretici.Gumbur, transform.position, devrildi ? 0.4f : 1f); }
                else dusuyor = false;
                if (!devrildi)
                {
                    devrildi = true;
                    if (dokulen != null) dokulen.SetActive(true);
                    SesUretici.Cal(SesUretici.CamPatlama, transform.position, 0.5f);
                }
            }
            Uygula();
        }
        else if (kaldirHedef >= 0f && Mathf.Abs(aci - kaldirHedef) > 0.05f)
        {
            aci = Mathf.MoveTowards(aci, kaldirHedef, 16f * dt);
            Uygula();
        }
    }

    void Uygula() { transform.localRotation = ilk * Quaternion.AngleAxis(aci, eksen); }
}
