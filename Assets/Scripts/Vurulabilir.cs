using UnityEngine;

/// <summary>
/// Elde tutulan çubukla vurulabilen yüzey (enkazdaki su borusu).
/// Çubuğun ucu bu nesneye hızla çarpınca ya da çubuk yakınken tetiğe basılınca
/// EnkazYoneticisi.BoruyaVur() çağrılır.
/// </summary>
public class Vurulabilir : MonoBehaviour
{
    public void Vuruldu()
    {
        if (EnkazYoneticisi.Ornek != null) EnkazYoneticisi.Ornek.BoruyaVur();
        else SesUretici.Cal(SesUretici.Vurma, transform.position, 0.8f);
    }
}
