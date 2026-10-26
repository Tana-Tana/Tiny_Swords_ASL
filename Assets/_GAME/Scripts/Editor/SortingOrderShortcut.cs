using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Alt + I: cộng 10 vào Sorting Order của các object đang chọn.
// Object có SortingGroup thì cộng vào SortingGroup, không thì cộng vào Renderer trên chính object đó.
public static class SortingOrderShortcut
{
    private const int Step = 10;

    [MenuItem("Tools/Tiny Swords/Sorting Order +10 &i")]
    private static void Increase()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Sorting Order +10");
        foreach (var go in Selection.gameObjects)
        {
            var group = go.GetComponent<SortingGroup>();
            if (group)
            {
                Undo.RecordObject(group, "Sorting Order +10");
                group.sortingOrder += Step;
                continue;
            }
            foreach (var r in go.GetComponents<Renderer>())
            {
                Undo.RecordObject(r, "Sorting Order +10");
                r.sortingOrder += Step;
            }
        }
    }

    [MenuItem("Tools/Tiny Swords/Sorting Order +10 &i", true)]
    private static bool Validate() => Selection.gameObjects.Length > 0;
}
