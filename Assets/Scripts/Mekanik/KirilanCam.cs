using System.Collections.Generic;
using UnityEngine;

/// <summary>Depremde kırılan pencere camı: bütün cam gizlenir, kırıklar içeri saçılır, yerde kalır.</summary>
public class KirilanCam : MonoBehaviour
{
    public static readonly List<KirilanCam> Hepsi = new List<KirilanCam>();

    public Renderer cam;
    [Tooltip("Kapalı duran, fizikli kırık parçaları.")]
    public GameObject parcalar;
    public HasarBolgesi yerdekiler;
    public Vector3 icYon = Vector3.back;
    public bool kirildi;

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }
    void Awake() { if (parcalar != null) parcalar.SetActive(false); }

    public void Kir()
    {
        if (kirildi) return;
        kirildi = true;
        if (cam != null)
        {
            cam.enabled = false;
            Collider c = cam.GetComponent<Collider>();
            if (c != null) c.enabled = false;
        }
        SesUretici.Cal(SesUretici.Cam, transform.position, 1f);
        SesUretici.Cal(SesUretici.CamPatlama, transform.position, 1f);
        if (parcalar != null)
        {
            parcalar.SetActive(true);
            Rigidbody[] r = parcalar.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < r.Length; i++)
            {
                r[i].linearVelocity = icYon * Random.Range(0.4f, 2.6f) + Random.insideUnitSphere * 0.8f;
                r[i].angularVelocity = Random.insideUnitSphere * 9f;
            }
        }
        if (yerdekiler != null) yerdekiler.Etkinlestir();
    }
}
