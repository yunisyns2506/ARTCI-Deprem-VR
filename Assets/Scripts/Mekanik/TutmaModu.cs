using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// VR elinin tutma biçimi. OyuncuSecici her kumandaya ekler.
///  - Taşınan eşya (çanta, söndürücü, çubuk, düdük, koli, hortum ucu): yan tuşa bir kez basınca elde kalır,
///    yeniden basınca bırakılır. Tuşu bırakınca eşya düşmez.
///  - Yerinde tutulan parça (kapı kolu, vana, şalter, pim, tutunma): yan tuş basılı tutulur, bırakınca elden çıkar.
/// Elde tutulan eşya oyuncunun gövdesine çarpmaz: eşya ayağın altına girip oyuncuyu yukarı kaldıramaz.
/// </summary>
[DefaultExecutionOrder(-400)]
public class TutmaModu : MonoBehaviour
{
    XRBaseInputInteractor el;
    static readonly List<Collider> govde = new List<Collider>();
    static GameObject govdeSahibi;

    void Awake()
    {
        el = GetComponent<XRBaseInputInteractor>();
        if (el == null) { enabled = false; return; }
        el.selectEntered.AddListener(Alindi);
        el.selectExited.AddListener(Birakildi);
    }

    void OnDestroy()
    {
        if (el == null) return;
        el.selectEntered.RemoveListener(Alindi);
        el.selectExited.RemoveListener(Birakildi);
    }

    /// Bir basışla tutulan (yapışkan) nesne mi?
    public static bool Yapiskan(IXRInteractable i)
    {
        Component c = i as Component;
        if (c == null) return false;
        VrTutamak t = c as VrTutamak;
        if (t != null) return t.yapiskan;
        return c is XRGrabInteractable;
    }

    void Update()
    {
        // Kip her karede tutulan (yoksa elin üstündeki) nesneye göre seçilir. Tutma başlarken XRI
        // seçimi "açık" sayar; kip sonradan yapışkana dönse de eşya elde kalır.
        IXRInteractable hedef = null;
        if (el.hasSelection) hedef = el.firstInteractableSelected;
        else if (el.interactablesHovered.Count > 0) hedef = el.interactablesHovered[0];
        el.selectActionTrigger = hedef != null && Yapiskan(hedef) ? XRBaseInputInteractor.InputTriggerType.Sticky : XRBaseInputInteractor.InputTriggerType.State;
    }

    // ---------------------------------------------------------------- Gövdeye çarpmama
    static void GovdeyiBul()
    {
        OyuncuSecici s = OyuncuSecici.Ornek;
        GameObject v = s != null ? s.vrOyuncusu : null;
        if (v == govdeSahibi && govde.Count > 0) return;
        govdeSahibi = v;
        govde.Clear();
        if (v == null) return;
        foreach (Collider c in v.GetComponentsInChildren<Collider>(true))
            if (c is CharacterController || !c.isTrigger) govde.Add(c);
    }

    static void Carpisma(XRGrabInteractable g, bool yoksay)
    {
        GovdeyiBul();
        foreach (Collider c in g.GetComponentsInChildren<Collider>(true))
        {
            if (c == null || c.isTrigger) continue;
            for (int i = 0; i < govde.Count; i++)
                if (govde[i] != null && govde[i] != c) Physics.IgnoreCollision(c, govde[i], yoksay);
        }
    }

    void Alindi(SelectEnterEventArgs a)
    {
        XRGrabInteractable g = a.interactableObject as XRGrabInteractable;
        if (g != null) Carpisma(g, true);
    }

    void Birakildi(SelectExitEventArgs a)
    {
        XRGrabInteractable g = a.interactableObject as XRGrabInteractable;
        if (g != null && isActiveAndEnabled) StartCoroutine(GeriAc(g));
    }

    /// Bırakılan eşya oyuncunun gövdesinden uzaklaşınca yeniden çarpışır (içine düştüyse oyuncu üstüne fırlamasın).
    static IEnumerator GeriAc(XRGrabInteractable g)
    {
        WaitForSeconds bekle = new WaitForSeconds(0.25f);
        while (g != null)
        {
            yield return bekle;
            if (g == null || g.isSelected) yield break;
            if (!GovdeyeDegiyor(g)) { Carpisma(g, false); yield break; }
        }
    }

    static bool GovdeyeDegiyor(XRGrabInteractable g)
    {
        GovdeyiBul();
        foreach (Collider c in g.GetComponentsInChildren<Collider>())
        {
            if (c == null || c.isTrigger || !c.enabled) continue;
            Bounds b = c.bounds;
            b.Expand(0.08f);
            for (int i = 0; i < govde.Count; i++)
                if (govde[i] != null && govde[i].enabled && b.Intersects(govde[i].bounds)) return true;
        }
        return false;
    }
}
