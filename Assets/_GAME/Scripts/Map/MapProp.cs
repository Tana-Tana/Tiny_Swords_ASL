using UnityEngine;
using UnityEngine.Rendering;

// Vật trang trí trên map: tự đặt Sorting Layer theo thư mục chứa nó trong TinySwordsMap
//   Props_L0 -> Default, Props_L1..L4 -> Level1..4, Props_Water -> Background, Clouds -> Sky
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

        // đứng trên đất: lấy tầng từ tên thư mục cha "Props_L{k}"
        var parent = transform.parent;
        if (parent && parent.name.StartsWith("Props_L") && int.TryParse(parent.name.Substring(7), out var level) && level > 0)
            return ($"Level{level}", 0);
        return ("Default", 0);
    }
}
