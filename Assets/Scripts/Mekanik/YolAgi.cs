using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kişilerin engelleri dolanarak yürümesi için küçük yol ağı: verilen noktalar birbirini görüyorsa bağlanır,
/// en kısa yol bulunur.
/// </summary>
public class YolAgi
{
    readonly Vector3[] n;
    bool[,] bag;

    public YolAgi(Vector3[] noktalar) { n = noktalar; Guncelle(); }

    static readonly RaycastHit[] vurus = new RaycastHit[16];

    /// İki nokta arasında bel hizasında engel var mı? (kişiler ve yerdeki ufak eşya sayılmaz)
    static bool Acik(Vector3 a, Vector3 b)
    {
        Vector3 y = Vector3.up * 0.75f, d = b - a;
        float u = d.magnitude;
        if (u < 0.01f) return true;
        int k = Physics.SphereCastNonAlloc(a + y, 0.22f, d / u, vurus, u, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < k; i++)
        {
            Rigidbody r = vurus[i].collider.attachedRigidbody;
            if (r == null || (r.isKinematic && r.GetComponent<DevrilenRaf>() != null)) return false;
        }
        return true;
    }

    /// Engeller değişince (raf devrilince) bağlantıları yeniden kurar.
    public void Guncelle()
    {
        int c = n.Length;
        bag = new bool[c, c];
        for (int i = 0; i < c; i++)
            for (int j = i + 1; j < c; j++) bag[i, j] = bag[j, i] = Acik(n[i], n[j]);
    }

    public Vector3[] Bul(Vector3 a, Vector3 b)
    {
        if (Acik(a, b)) return new[] { b };
        int c = n.Length;
        float[] u = new float[c];
        int[] once = new int[c];
        bool[] bitti = new bool[c];
        for (int i = 0; i < c; i++) { u[i] = Acik(a, n[i]) ? Vector3.Distance(a, n[i]) : 1e6f; once[i] = -1; }
        for (int t = 0; t < c; t++)
        {
            int k = -1;
            for (int i = 0; i < c; i++) if (!bitti[i] && u[i] < 1e5f && (k < 0 || u[i] < u[k])) k = i;
            if (k < 0) break;
            bitti[k] = true;
            for (int i = 0; i < c; i++)
                if (bag[k, i] && u[k] + Vector3.Distance(n[k], n[i]) < u[i]) { u[i] = u[k] + Vector3.Distance(n[k], n[i]); once[i] = k; }
        }
        int son = -1; float en = 1e5f;
        for (int i = 0; i < c; i++) if (u[i] < 1e5f && u[i] + Vector3.Distance(n[i], b) < en && Acik(n[i], b)) { en = u[i] + Vector3.Distance(n[i], b); son = i; }
        List<Vector3> y = new List<Vector3>();
        y.Add(b);
        while (son >= 0) { y.Insert(0, n[son]); son = once[son]; }
        return y.ToArray();
    }
}
