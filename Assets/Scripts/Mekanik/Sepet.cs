using System;
using UnityEngine;

/// <summary>
/// Alışveriş sepeti: elle tutulur, sarsıntıda başın üstüne kaldırılır.
/// Yalnızca gerçekten başın üstündeyken korur.
///  VR       : sepeti tutup elini başının üstüne kaldırırsın.
///  Masaüstü : sol tık basılıyken başın üstünde tutulur.
/// </summary>
public class Sepet : ElNesnesi
{
    public event Action Alinca;
    [Tooltip("Menteşeli iki kulp; sepet ters dönünce kenara katlanır.")]
    public Transform[] kulplar = new Transform[0];
    float katlanma;

    public bool BasUstunde
    {
        get
        {
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            if (!Elde || o == null || o.kafa == null) return false;
            Vector3 f = transform.TransformPoint(new Vector3(0f, 0.11f, 0f)) - o.KafaKonumu;
            return f.y > 0.06f && new Vector2(f.x, f.z).magnitude < 0.36f;
        }
    }

    protected override void Update()
    {
        base.Update();
        float h = transform.up.y < 0.2f ? 1f : 0f;
        if (Mathf.Approximately(h, katlanma)) return;
        katlanma = Mathf.MoveTowards(katlanma, h, Time.deltaTime * 4f);
        for (int i = 0; i < kulplar.Length; i++)
            kulplar[i].localRotation = Quaternion.Euler((i == 0 ? -93f : 93f) * Mathf.SmoothStep(0f, 1f, katlanma), 0f, 0f);
    }

    protected override void Alindi()
    {
        kullanimIpucu = "Sol tık basılı: başının üstüne tut   Q: bırak";
        if (Alinca != null) Alinca();
    }

    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        // Yukarı aşağı bakınca sepet dönmez, gövdeyle birlikte durur.
        Quaternion dik = Quaternion.Inverse(kamera.rotation) * Quaternion.Euler(0f, kamera.eulerAngles.y, 0f);
        bool yukari = Tetik > 0.3f;
        konum = dik * (yukari ? new Vector3(0f, 0.36f, 0.05f) : new Vector3(0.27f, -0.66f, 0.40f));
        aci = dik * Quaternion.Euler(yukari ? 180f : 0f, 90f, 0f);
    }
}
