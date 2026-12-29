using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Cắt sát các sprite sheet Tiny Swords (sheet 1 hàng, ô đều nhau):
// - mỗi frame một khung ôm sát phần có hình (giống Slice Automatic của Sprite Editor)
// - nhưng pivot giữ đúng tâm ô gốc -> anim không rung, vị trí trong game không đổi so với trước khi cắt
// Tên sprite và ID giữ nguyên nên animation / prefab vẫn trỏ đúng. Chạy lại nhiều lần vẫn cho cùng kết quả.
// Bỏ qua tileset (tile phải giữ 64x64) và UI.
public static class TinySwordsSpriteCropper
{
    private const string Root = "Assets/Tiny Swords";
    private static readonly string[] Skip = { "/Terrain/Tileset/", "/UI Elements/" };
    private const int Padding = 1;
    private const byte AlphaThreshold = 10;

    [MenuItem("Tools/Tiny Swords/Crop Sprite Sheets")]
    public static void CropAll()
    {
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { Root })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !Skip.Any(p.Replace('\\', '/').Contains))
            .ToList();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        int cropped = 0, skipped = 0;
        var log = new List<string>();

        try
        {
            AssetDatabase.StartAssetEditing();
            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                EditorUtility.DisplayProgressBar("Crop Sprite Sheets", path, (float)i / paths.Count);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer || importer.spriteImportMode != SpriteImportMode.Multiple) continue;

                var result = CropSheet(factory, importer, path);
                if (result == null) cropped++;
                else { skipped++; log.Add($"{path}: {result}"); }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.Refresh();
        Debug.Log($"[SpriteCropper] Đã cắt {cropped} sheet, bỏ qua {skipped}.\n" + string.Join("\n", log));
    }

    // trả về null nếu cắt được, ngược lại là lý do bỏ qua
    private static string CropSheet(SpriteDataProviderFactories factory, TextureImporter importer, string path)
    {
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = provider.GetSpriteRects();
        if (rects.Length == 0) return "không có sprite";

        importer.GetSourceTextureWidthAndHeight(out var texW, out var texH);
        if (texW % rects.Length != 0) return $"không chia đều {texW}px cho {rects.Length} frame";
        var cellW = texW / rects.Length;
        var cellH = texH;
        if (rects.Any(r => r.rect.yMax > texH + 0.5f || r.rect.width > cellW + 0.5f)) return "không phải sheet 1 hàng";

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(File.ReadAllBytes(path))) return "không đọc được PNG";
        if (tex.width != texW || tex.height != texH) { Object.DestroyImmediate(tex); return "kích thước PNG khác nguồn"; }
        var px = tex.GetPixels32();
        Object.DestroyImmediate(tex);

        // ô gốc của từng frame theo vị trí hiện tại (đúng cả khi sheet đã bị cắt trước đó)
        var cells = rects.Select(r => Mathf.FloorToInt(r.rect.center.x / cellW) * cellW).ToArray();
        if (cells.Distinct().Count() != cells.Length) return "hai frame cùng một ô";

        for (var i = 0; i < rects.Length; i++)
        {
            // khung ôm sát phần có hình của frame này, tính trong hệ toạ độ của ô
            var cx = cells[i];
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (var y = 0; y < cellH; y++)
            for (var x = 0; x < cellW; x++)
            {
                if (px[y * texW + cx + x].a <= AlphaThreshold) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            if (maxX < 0) { minX = 0; minY = 0; maxX = cellW - 1; maxY = cellH - 1; }   // frame trống: giữ nguyên ô

            minX = Mathf.Max(0, minX - Padding);
            minY = Mathf.Max(0, minY - Padding);
            maxX = Mathf.Min(cellW - 1, maxX + Padding);
            maxY = Mathf.Min(cellH - 1, maxY + Padding);
            float w = maxX - minX + 1, h = maxY - minY + 1;

            // pivot = tâm ô gốc (pivot mặc định của Tiny Swords), quy về khung mới -> frame không nhảy
            rects[i].rect = new Rect(cx + minX, minY, w, h);
            rects[i].alignment = SpriteAlignment.Custom;
            rects[i].pivot = new Vector2((cellW * 0.5f - minX) / w, (cellH * 0.5f - minY) / h);
        }

        provider.SetSpriteRects(rects);
        provider.Apply();
        importer.SaveAndReimport();
        return null;
    }
}
