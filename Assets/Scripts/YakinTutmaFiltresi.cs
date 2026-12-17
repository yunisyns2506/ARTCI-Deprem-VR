using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// VR'da elde tutulan aletlerin (yangın söndürücü, fener, düdük, demir çubuk)
/// uzaktan ışınla ele çekilmesini engeller. Oyuncu nesneye yaklaşıp eliyle
/// fiziksel olarak uzanıp tutmak zorundadır.
/// </summary>
public class YakinTutmaFiltresi : MonoBehaviour, IXRSelectFilter, IXRHoverFilter
{
    [Tooltip("Elin nesneye en fazla ne kadar uzaktan tutabileceği (metre).")]
    public float enFazlaMesafe = 0.48f;

    [Tooltip("Bir el tutarken öbür el kapamaz; öbür el hortum ya da pim gibi parçalara gider.")]
    public bool tekEl;

    XRBaseInteractable etkilesim;
    Collider[] carpisicilar;

    public bool canProcess => isActiveAndEnabled;

    void Awake()
    {
        etkilesim = GetComponent<XRBaseInteractable>();
        carpisicilar = GetComponentsInChildren<Collider>(true);
        if (etkilesim != null)
        {
            etkilesim.selectFilters.Add(this);
            etkilesim.hoverFilters.Add(this);
        }
    }

    void OnDestroy()
    {
        if (etkilesim != null)
        {
            etkilesim.selectFilters.Remove(this);
            etkilesim.hoverFilters.Remove(this);
        }
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
    {
        return YakinMi(interactor, interactable);
    }

    public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
    {
        return YakinMi(interactor, interactable);
    }

    bool YakinMi(IXRInteractor interactor, IXRInteractable interactable)
    {
        if (interactor == null) return false;

        // Zaten bu el tarafından tutuluyorsa bırakma/güncelleme aksamasın.
        if (interactor is IXRSelectInteractor secici && interactable is IXRSelectInteractable secilebilir
            && secici.IsSelecting(secilebilir))
            return true;
        if (tekEl && etkilesim != null && etkilesim.isSelected) return false;

        // XRI 3 NearFarInteractor kullanıyorsa sadece Near bölgesine ya da fiziksel el yakınlığına izin ver.
        if (interactor is NearFarInteractor yakinUzak && yakinUzak.selectionRegion.Value == NearFarInteractor.Region.Near)
            return true;

        Transform el = interactor.GetAttachTransform(interactable);
        if (el == null) return false;
        Vector3 elKonum = el.position;

        if (carpisicilar != null && carpisicilar.Length > 0)
        {
            for (int i = 0; i < carpisicilar.Length; i++)
            {
                Collider c = carpisicilar[i];
                if (c == null || !c.enabled || c.isTrigger) continue;
                Vector3 enYakin = c.ClosestPoint(elKonum);
                if (Vector3.Distance(elKonum, enYakin) <= enFazlaMesafe) return true;
            }
            return false;
        }

        return Vector3.Distance(elKonum, transform.position) <= enFazlaMesafe;
    }
}
