using UnityEngine;

// Hide the retired objective pointer in prefab instances made before the arena-only change.
public class GMObjectiveMarker : MonoBehaviour
{
    [SerializeField] CanvasGroup group;

    void Awake()
    {
        if (group) group.alpha = 0f;
        gameObject.SetActive(false);
    }
}
