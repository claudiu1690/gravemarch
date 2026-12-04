using UnityEngine;

// Hide retired ground notices in prefab instances made before the arena-only change.
public class GMGrounds : MonoBehaviour
{
    [SerializeField] GameObject litXp;
    [SerializeField] RectTransform linePlate;

    void Awake()
    {
        if (litXp) litXp.SetActive(false);
        if (linePlate) linePlate.gameObject.SetActive(false);
    }
}
