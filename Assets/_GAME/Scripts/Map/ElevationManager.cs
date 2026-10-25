using UnityEngine;
using UnityEngine.Rendering;

// Bật bộ va chạm của tầng hiện tại và đổi Sorting Layer của nhân vật khi lên/xuống cầu thang
public class ElevationManager : MonoBehaviour
{
    [SerializeField] private GameObject[] collisionLevels;
    [SerializeField] private string[] sortingLayers;
    [SerializeField] private int startLevel;

    public int CurrentLevel { get; private set; }

    private void Start()
    {
        var player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        SetLevel(startLevel, player ? player.gameObject : null);
    }

    public void SetLevel(int level, GameObject playerRoot)
    {
        CurrentLevel = level;

        for (var i = 0; i < collisionLevels.Length; i++)
        {
            if (collisionLevels[i]) collisionLevels[i].SetActive(i == level);
        }

        if (!playerRoot || level >= sortingLayers.Length) return;

        var group = playerRoot.GetComponent<SortingGroup>();
        if (!group) group = playerRoot.AddComponent<SortingGroup>();
        group.sortingLayerName = sortingLayers[level];
    }

    public void Configure(GameObject[] levels, string[] layers)
    {
        collisionLevels = levels;
        sortingLayers = layers;
    }
}
