using UnityEngine;
using UnityEngine.Rendering;

// Vật trang trí trên map: tự đặt Sorting Layer theo loại
//   trên đất (Props_L0..L4) -> Default (chung layer với nhân vật, sắp theo trục Y), Props_Water -> Background, Clouds -> Sky
[ExecuteAlways]
[RequireComponent(typeof(SortingGroup))]
public class MapProp : MonoBehaviour
{
    public enum Placement { Ground, Water, Sky }

    [SerializeField] private Placement placement = Placement.Ground;

    public Placement Kind => placement;

    private void OnEnable() => ApplySorting();
    private void OnTransformParentChanged() => ApplySorting();

    public void ApplySorting()
    {
        var group = GetComponent<SortingGroup>();
        var (layer, order) = ResolveLayer();
        if (group.sortingLayerName != layer) group.sortingLayerName = layer;
        if (group.sortingOrder != order) group.sortingOrder = order;
    }

    private (string layer, int order) ResolveLayer()
    {
        switch (placement)
        {
            case Placement.Water: return ("Background", 3);
            case Placement.Sky: return ("Sky", 0);
        }

        return ("Default", 0);
    }
}
