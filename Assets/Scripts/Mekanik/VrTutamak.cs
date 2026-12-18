using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Yerinde tutulan parça: pim, hortum ucu, vana kolu, kapı kolu, masa ayağı...
/// Nesneyi kendisi taşımaz; hangi elin tuttuğunu bildirir, hareketi sahibi olan script hesaplar.
/// Yalnızca el gerçekten yakınken tutulur (uzaktan ışınla tutulmaz).
/// </summary>
public class VrTutamak : XRBaseInteractable
{
    [Tooltip("El, parçaya en fazla bu kadar uzaktan (metre) tutabilir.")]
    public float enFazlaMesafe = 0.14f;

    [Tooltip("Doluysa el görseli bunu kavrar (+Y: başparmağın baktığı yön). Örnek: hortum ucu.")]
    public Transform sap;

    [Tooltip("İşaretliyse yan tuşa bir kez basmak tutar, yeniden basmak bırakır (hortum ucu gibi taşınan parçalar). Kapı kolu, vana, tutunma: basılı tutulur.")]
    public bool yapiskan;

    static readonly System.Collections.Generic.List<VrTutamak> tutulanlar = new System.Collections.Generic.List<VrTutamak>();

    /// VR'da verilen kumandanın tuttuğu parça.
    public static VrTutamak Tutulan(Transform kumanda)
    {
        for (int i = tutulanlar.Count - 1; i >= 0; i--)
        {
            VrTutamak t = tutulanlar[i];
            if (t == null || t.el == null) { tutulanlar.RemoveAt(i); continue; }
            if (t.el.transform.IsChildOf(kumanda)) return t;
        }
        return null;
    }

    public event Action Tutuldu;
    public event Action Birakildi;

    XRBaseInputInteractor el;

    public bool Tutuluyor { get { return el != null; } }

    /// Tutan elin konumu ve yönü (tutulmuyorsa null).
    public Transform El { get { return el != null ? el.GetAttachTransform(this) : null; } }

    /// Tutan elin tetiği (0-1).
    public float Tetik { get { return el != null && el.activateInput != null ? el.activateInput.ReadValue() : 0f; } }

    public override bool IsSelectableBy(IXRSelectInteractor secen)
    {
        if (!base.IsSelectableBy(secen)) return false;
        return secen.IsSelecting(this) || Yakin(secen);
    }

    public override bool IsHoverableBy(IXRHoverInteractor secen)
    {
        return base.IsHoverableBy(secen) && Yakin(secen);
    }

    bool Yakin(IXRInteractor secen)
    {
        // Uzak ışının ucu değil, elin kendisi ölçülür.
        Vector3 k = secen.transform.position;
        for (int i = 0; i < colliders.Count; i++)
        {
            Collider c = colliders[i];
            if (c == null || !c.enabled) continue;
            if ((c.ClosestPoint(k) - k).sqrMagnitude <= enFazlaMesafe * enFazlaMesafe) return true;
        }
        return false;
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        el = args.interactorObject as XRBaseInputInteractor;
        if (!tutulanlar.Contains(this)) tutulanlar.Add(this);
        Titret(0.35f, 0.05f);
        if (Tutuldu != null) Tutuldu();
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        el = null;
        if (Birakildi != null) Birakildi();
    }

    public void Titret(float guc, float sure)
    {
        if (el != null) el.SendHapticImpulse(guc, sure);
    }

    /// Parçayı elden zorla bırakır.
    public void Birak()
    {
        if (isSelected && interactionManager != null) interactionManager.CancelInteractableSelection((IXRSelectInteractable)this);
    }
}
