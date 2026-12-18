using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>Debug: saves a run of Game view frames (Temp/CombatCapture/NN.png) every <c>interval</c> real seconds.</summary>
public sealed class CombatCaptureBurst : MonoBehaviour
{
    public const string Folder = "Temp/CombatCapture";

    public static void Begin(float interval, int frames, float delay = 0f)
    {
        var go = new GameObject("CombatCaptureBurst");
        go.AddComponent<CombatCaptureBurst>().StartCoroutine(go.GetComponent<CombatCaptureBurst>().Run(interval, frames, delay));
    }

    private IEnumerator Run(float interval, int frames, float delay)
    {
        Directory.CreateDirectory(Folder);
        foreach (var f in Directory.GetFiles(Folder, "*.png")) File.Delete(f);
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        for (int i = 0; i < frames; i++)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            int w = tex.width, h = tex.height;
            // Halve to keep files small.
            var rt = RenderTexture.GetTemporary(w / 2, h / 2);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var small = new Texture2D(w / 2, h / 2, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, w / 2, h / 2), 0, 0);
            small.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(Folder, i.ToString("00") + ".png"), small.EncodeToPNG());
            Destroy(tex);
            Destroy(small);
            yield return new WaitForSecondsRealtime(interval);
        }
        Debug.Log($"[CombatCapture] {frames} frames in {Path.GetFullPath(Folder)}");
        Destroy(gameObject);
    }
}
