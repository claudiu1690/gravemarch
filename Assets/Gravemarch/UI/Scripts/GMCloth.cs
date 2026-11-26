using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 17c): the cloth layers of a card, recoloured per Domain (card brief section 2, layers 1-5, 8).
public class GMCloth : MonoBehaviour
{
    public Image body, lit, lowerFall, wear, vignette;

    public void Set(Color litC, Color bodyC, Color edge, Color accent, float litAlpha = 0.85f)
    {
        if (body) body.color = bodyC;
        if (lit) lit.color = new Color(litC.r, litC.g, litC.b, litAlpha);
        if (lowerFall) lowerFall.color = new Color(edge.r, edge.g, edge.b, 0.7f);
        if (wear) wear.color = new Color(accent.r, accent.g, accent.b, 0.07f);
        if (vignette) vignette.color = new Color(edge.r, edge.g, edge.b, 0.85f);
    }
}
