using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public class CameraSyncTool : EditorWindow
{
    private Vector3 pointA_task = new Vector3(-50, 0, 30);
    private Vector3 pointB_task = new Vector3(50, 0, 30);
    private float speed = 10f;
    private Vector3 direction_task = new Vector3(0, 0, -1);

    [MenuItem("Tools/Camera Sync Tool")]
    static void Init()
    {
        var window = GetWindow<CameraSyncTool>("Camera Sync Tool");
        window.Show();
    }

    void OnGUI()
    {
        GUILayout.Label("Camera Path Sync Tool", EditorStyles.boldLabel);

        GUILayout.Label($"Current Point A (task): {pointA_task.ToString("F2")}");
        GUILayout.Label($"Current Point B (task): {pointB_task.ToString("F2")}");
        GUILayout.Label($"Current Direction (task): {direction_task.ToString("F2")}");
        speed = EditorGUILayout.FloatField("Speed v:", speed);

        GUILayout.Space(10);

        if (GUILayout.Button("Set Point A from Scene View"))
        {
            SetPointAFromSceneView();
        }

        if (GUILayout.Button("Set Point B from Scene View"))
        {
            SetPointBFromSceneView();
        }

        if (GUILayout.Button("Set Scene View to Point A"))
        {
            SetSceneViewToPointA();
        }

        if (GUILayout.Button("Set Scene View to Point B"))
        {
            SetSceneViewToPointB();
        }

        if (GUILayout.Button("Update RegataVisualizer Fields"))
        {
            UpdateRegataVisualizerFields();
        }
    }

    void SetPointAFromSceneView()
    {
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
        {
            Debug.LogError("No active Scene View found.");
            return;
        }

        Camera sceneCam = sceneView.camera;
        Vector3 posUnity = sceneCam.transform.position;
        pointA_task = SnapToZero(RegataUtils.ChangeZYAxis(posUnity));

        Quaternion rot = sceneCam.transform.rotation;
        Vector3 forwardUnity = rot * Vector3.forward;
        direction_task = SnapToZero(RegataUtils.ChangeZYAxis(forwardUnity).normalized);

        Debug.Log($"Point A and direction set from Scene View: Position {pointA_task}, Direction {direction_task}");
    }

    void SetPointBFromSceneView()
    {
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
        {
            Debug.LogError("No active Scene View found.");
            return;
        }

        Vector3 posUnity = sceneView.camera.transform.position;
        pointB_task = SnapToZero(RegataUtils.ChangeZYAxis(posUnity));

        Debug.Log($"Point B set from Scene View: {pointB_task}");
    }

    void SetSceneViewToPointA()
    {
        GameObject camObj = GameObject.Find("PhotoCamera");
        if (camObj == null)
        {
            Debug.LogError("PhotoCamera not found in the scene. Build the scene first.");
            return;
        }

        Vector3 posUnity = RegataUtils.ChangeZYAxis(pointA_task);
        camObj.transform.position = posUnity;

        Vector3 forwardUnity = RegataUtils.ChangeZYAxis(direction_task.normalized);
        camObj.transform.LookAt(camObj.transform.position + forwardUnity, Vector3.up);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        SyncSceneViewToPhotoCamera();

        Debug.Log($"Scene View and PhotoCamera set to Point A with direction.");
    }

    void SetSceneViewToPointB()
    {
        GameObject camObj = GameObject.Find("PhotoCamera");
        if (camObj == null)
        {
            Debug.LogError("PhotoCamera not found in the scene. Build the scene first.");
            return;
        }

        Vector3 posUnity = RegataUtils.ChangeZYAxis(pointB_task);
        camObj.transform.position = posUnity;

        Vector3 forwardUnity = RegataUtils.ChangeZYAxis(direction_task.normalized);
        camObj.transform.LookAt(camObj.transform.position + forwardUnity, Vector3.up);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        SyncSceneViewToPhotoCamera();

        Debug.Log($"Scene View and PhotoCamera set to Point B with direction.");
    }

    void UpdateRegataVisualizerFields()
    {
        var visualizerWindow = GetWindow<RegataVisualizer>();
        if (visualizerWindow == null)
        {
            Debug.LogError("RegataVisualizer window not open.");
            return;
        }

        var type = visualizerWindow.GetType();

        type.GetField("posA", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .SetValue(visualizerWindow, RegataUtils.ChangeZYAxis(pointA_task));
        type.GetField("posB", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .SetValue(visualizerWindow, RegataUtils.ChangeZYAxis(pointB_task));
        type.GetField("vSpeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .SetValue(visualizerWindow, speed);
        type.GetField("dirL", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .SetValue(visualizerWindow, direction_task.normalized);

        float dist_task = Vector3.Distance(pointA_task, pointB_task);
        float newMaxT = dist_task / speed;
        type.GetField("maxT", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .SetValue(visualizerWindow, newMaxT);

        // Reset t to 0
        type.GetField("t", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .SetValue(visualizerWindow, 0f);

        // Call UpdateCameraPosition
        visualizerWindow.GetType().GetMethod("UpdateCameraPosition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .Invoke(visualizerWindow, null);

        visualizerWindow.Repaint();

        Debug.Log("RegataVisualizer fields updated, including maxT and t reset to 0.");
    }

    void SyncSceneViewToPhotoCamera()
    {
        GameObject camObj = GameObject.Find("PhotoCamera");
        if (camObj == null)
        {
            Debug.LogError("PhotoCamera not found in the scene.");
            return;
        }

        Camera photoCam = camObj.GetComponent<Camera>();
        if (photoCam == null)
        {
            Debug.LogError("PhotoCamera has no Camera component.");
            return;
        }

        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null)
        {
            Debug.LogError("No active Scene View found.");
            return;
        }

        // Apply to Scene View
        sceneView.LookAtDirect(camObj.transform.position, camObj.transform.rotation, 0f);
        sceneView.orthographic = photoCam.orthographic;
        sceneView.size = photoCam.orthographicSize;

        // Focus
        sceneView.FrameSelected();

        Debug.Log("Scene View synced to PhotoCamera.");
    }

    Vector3 SnapToZero(Vector3 v, float epsilon = 1e-6f)
    {
        return new Vector3(
            Mathf.Abs(v.x) < epsilon ? 0f : v.x,
            Mathf.Abs(v.y) < epsilon ? 0f : v.y,
            Mathf.Abs(v.z) < epsilon ? 0f : v.z
        );
    }
}