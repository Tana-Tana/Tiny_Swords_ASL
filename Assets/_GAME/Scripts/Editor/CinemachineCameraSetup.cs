using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dựng camera Cinemachine theo Player trong scene đang mở: Tools > Tiny Swords > Setup Cinemachine Camera.
/// Chạy lại nhiều lần được, script sẽ cập nhật camera có sẵn thay vì tạo thêm.
/// </summary>
public static class CinemachineCameraSetup
{
    private const string CameraName = "PlayerCamera";
    private const float OrthographicSize = 6.5f;
    // Damping = 0: camera bám cứng, Player luôn ở chính giữa màn hình (độ mượt đến từ gia tốc của Player).
    private const float Damping = 0f;

    [MenuItem("Tools/Tiny Swords/Setup Cinemachine Camera")]
    private static void Setup()
    {
        var mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogError("Không tìm thấy Main Camera (Camera có tag MainCamera) trong scene.");
            return;
        }

        var player = Object.FindFirstObjectByType<Player>();
        var target = player != null ? player.transform : GameObject.Find("Player")?.transform;

        if (target == null)
        {
            Debug.LogError("Không tìm thấy Player trong scene.");
            return;
        }

        // Brain: LateUpdate để khớp với Rigidbody2D có Interpolate, tránh giật.
        var brain = mainCamera.GetComponent<CinemachineBrain>();
        if (brain == null) brain = Undo.AddComponent<CinemachineBrain>(mainCamera.gameObject);
        Undo.RecordObject(brain, "Setup Cinemachine Brain");
        brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
        brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

        Undo.RecordObject(mainCamera, "Setup Main Camera");
        mainCamera.orthographic = true;
        mainCamera.orthographicSize = OrthographicSize;

        // Cinemachine Camera theo Player.
        var vcam = Object.FindFirstObjectByType<CinemachineCamera>();

        if (vcam == null)
        {
            var go = new GameObject(CameraName);
            Undo.RegisterCreatedObjectUndo(go, "Create Cinemachine Camera");
            vcam = Undo.AddComponent<CinemachineCamera>(go);
        }

        Undo.RecordObject(vcam, "Setup Cinemachine Camera");
        Undo.RecordObject(vcam.transform, "Setup Cinemachine Camera");
        vcam.Target.TrackingTarget = target;
        var lens = LensSettings.FromCamera(mainCamera);
        lens.OrthographicSize = OrthographicSize;
        vcam.Lens = lens;
        vcam.transform.SetPositionAndRotation(new Vector3(target.position.x, target.position.y, -10f), Quaternion.identity);

        var composer = vcam.GetComponent<CinemachinePositionComposer>();
        if (composer == null) composer = Undo.AddComponent<CinemachinePositionComposer>(vcam.gameObject);
        Undo.RecordObject(composer, "Setup Position Composer");
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(Damping, Damping, 0f);
        composer.TargetOffset = Vector3.zero;
        composer.Lookahead.Enabled = false;

        // Tắt Dead Zone (nguyên nhân Player bị lệch khỏi tâm) và giữ Player ở giữa màn hình.
        var composition = composer.Composition;
        composition.ScreenPosition = Vector2.zero;
        composition.DeadZone.Enabled = false;
        composer.Composition = composition;

        EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        Selection.activeGameObject = vcam.gameObject;

        Debug.Log($"Đã dựng '{vcam.name}' theo '{target.name}'. Nhớ Ctrl+S để lưu scene.");
    }
}
