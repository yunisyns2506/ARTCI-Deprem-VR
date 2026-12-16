using UnityEngine;

/// <summary>
/// VR oyuncusunun CharacterController çarpışma kapsülünü başlık (HMD) konum ve
/// yüksekliğine göre her karede günceller. Böylece oyuncu VR'da gerçekten eğilince
/// kapsül de alçalır ve sağlam masaların altına rahatça girebilir.
/// </summary>
public class VrGovdeTakip : MonoBehaviour
{
    public float enAzYukseklik = 0.45f;
    public float enCokYukseklik = 2.0f;
    public float yaricap = 0.16f;
    public float deriKalinligi = 0.02f;

    CharacterController govde;
    Transform kamera;

    void Awake()
    {
        govde = GetComponent<CharacterController>();
        if (govde != null)
        {
            govde.radius = yaricap;
            govde.skinWidth = deriKalinligi;
            govde.stepOffset = 0.22f;
        }
    }

    void LateUpdate()
    {
        if (govde == null) return;
        if (kamera == null)
        {
            Camera c = GetComponentInChildren<Camera>(true);
            if (c != null) kamera = c.transform;
            if (kamera == null) return;
        }

        Vector3 yerelKafa = transform.InverseTransformPoint(kamera.position);
        float yukseklik = Mathf.Clamp(yerelKafa.y + 0.08f, enAzYukseklik, enCokYukseklik);
        govde.height = yukseklik;
        govde.center = new Vector3(yerelKafa.x, yukseklik * 0.5f, yerelKafa.z);
    }
}
