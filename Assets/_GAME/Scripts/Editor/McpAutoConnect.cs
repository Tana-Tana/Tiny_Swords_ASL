using MCPForUnity.Editor.Services;
using UnityEditor;

/// <summary>
/// Keeps the MCP For Unity bridge connected (HTTP, server on http://127.0.0.1:8080) so Claude can drive the editor:
/// after every script reload it starts the session if it is not running, and it turns on the package's own
/// "Auto-Start on Editor Load" for the next editor launch.
/// </summary>
[InitializeOnLoad]
internal static class McpAutoConnect
{
    static McpAutoConnect()
    {
        if (UnityEngine.Application.isBatchMode) return;
        EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
        EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
        EditorPrefs.SetBool("MCPForUnity.ResumeHttpAfterReload", true);
        EditorApplication.delayCall += Connect;
    }

    private static async void Connect()
    {
        try
        {
            if (MCPServiceLocator.Bridge.IsRunning) return;
            bool ok = await MCPServiceLocator.Bridge.StartAsync();
            UnityEngine.Debug.Log(ok ? "[MCP] Session connected" : "[MCP] Could not connect (is the server on :8080 running?)");
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogWarning("[MCP] Auto-connect failed: " + e.Message);
        }
    }
}
