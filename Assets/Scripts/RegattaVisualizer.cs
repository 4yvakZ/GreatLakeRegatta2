using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

public class RegataVisualizer : EditorWindow
{
    string filePath = "";
    string outputPath = "";
    Material defaultBoatMaterial;
    Material defaultRockMaterial;
    Material defaultWaterMaterial;
    Material lakeMaterial;
    Material boatMaterial;
    Material mountainMaterial;

    private bool sceneBuilt = false;
    private float t = 0f;
    private float maxT = 0f;
    private Vector3 posA;
    private Vector3 posB;
    private Vector3 dirL;
    private float vSpeed;
    private Camera photoCam;

    [MenuItem("Tools/Regata Visualizer")]
    static void Init()
    {
        var window = GetWindow<RegataVisualizer>("Regata Visualizer");
        window.LoadDefaultMaterials();
        window.Show();
    }

    void LoadDefaultMaterials()
    {
        defaultBoatMaterial  = RegataUtils.LoadMaterialFromAssets("Boat");
        defaultRockMaterial  = RegataUtils.LoadMaterialFromAssets("Rock");
        defaultWaterMaterial = RegataUtils.LoadMaterialFromAssets("Water");

        lakeMaterial = defaultWaterMaterial;
        boatMaterial = defaultBoatMaterial;
        mountainMaterial = defaultRockMaterial;
    }

    void OnGUI()
    {
        GUILayout.Label("Input File Path:");
        filePath = EditorGUILayout.TextField(filePath);

        if (GUILayout.Button("Browse Input File"))
        {
            filePath = EditorUtility.OpenFilePanel("Select Input File", "", "txt");
        }
        GUILayout.Space(10);
        GUILayout.Label("Materials:");
        lakeMaterial = (Material)EditorGUILayout.ObjectField("Lake Material", lakeMaterial, typeof(Material), false);
        boatMaterial = (Material)EditorGUILayout.ObjectField("Boat Material", boatMaterial, typeof(Material), false);
        mountainMaterial = (Material)EditorGUILayout.ObjectField("Mountain Material", mountainMaterial, typeof(Material), false);
        
        GUILayout.Space(15);
        if (GUILayout.Button("Build Scene"))
        {
            EditorApplication.delayCall += () => BuildScene();
        }

        if (sceneBuilt)
        {
            float prevT = t;
            t = EditorGUILayout.Slider("Time t", t, 0f, maxT);

            if (t != prevT)
            {
                UpdateCameraPosition();
            }
        }

        GUILayout.Space(20);

        GUILayout.Label("Output File Path:");
        outputPath = EditorGUILayout.TextField(outputPath);

        if (GUILayout.Button("Browse Output File"))
        {
            outputPath = EditorUtility.SaveFilePanel("Select Output File", "", "output.txt", "txt");
        }

        if (GUILayout.Button("Export Scene"))
        {
            ExportScene();
        }
    }

    void BuildScene()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);

        if (!File.Exists(filePath))
        {
            Debug.LogError("File not found: " + filePath);
            return;
        }

        string[] lines = File.ReadAllLines(filePath);
        int lineIndex = 0;

        var culture = CultureInfo.InvariantCulture;

        // Parse point A
        string[] aStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        float x_A = float.Parse(aStr[0], culture);
        float y_A = float.Parse(aStr[1], culture);
        float z_A = float.Parse(aStr[2], culture);
        Vector3 posA_task = new Vector3(x_A, y_A, z_A);
        posA = RegataUtils.ChangeZYAxis(posA_task);

        // Parse point B
        string[] bStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        float x_B = float.Parse(bStr[0], culture);
        float y_B = float.Parse(bStr[1], culture);
        float z_B = float.Parse(bStr[2], culture);
        Vector3 posB_task = new Vector3(x_B, y_B, z_B);
        posB = RegataUtils.ChangeZYAxis(posB_task);

        // Parse speed v
        string[] vStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        vSpeed = float.Parse(vStr[0], culture);

        // Parse camera direction l
        string[] dirStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        float x_l = float.Parse(dirStr[0], culture);
        float y_l = float.Parse(dirStr[1], culture);
        float z_l = float.Parse(dirStr[2], culture);
        dirL = new Vector3(x_l, y_l, z_l);

        // Parse N and M
        string[] nmStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        int N = int.Parse(nmStr[0]);
        int M = int.Parse(nmStr[1]);

        // Create parents
        GameObject boatsParent = new GameObject("Boats");
        GameObject mountainsParent = new GameObject("Mountains");

        // Parse and create boats
        for (int i = 0; i < N; i++)
        {
            string[] boatStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            float x_b = float.Parse(boatStr[0], culture);
            float y_b = float.Parse(boatStr[1], culture);
            float h_b = float.Parse(boatStr[2], culture);

            Vector3 basePosTask = new Vector3(x_b, y_b, 0);
            Vector3 basePos = RegataUtils.ChangeZYAxis(basePosTask);

            float radius = h_b / 4f;
            GameObject boat = RegataUtils.CreateCone("Boat" + (i + 1), h_b, radius, 20);
            boat.transform.position = basePos;
            boat.transform.parent = boatsParent.transform;
            var mr = boat.GetComponent<MeshRenderer>();
            mr.material = boatMaterial ? boatMaterial : (defaultBoatMaterial ? defaultBoatMaterial : RegataUtils.CreateFallbackMaterial(Color.blue));
        }

        // Parse and create mountains
        for (int i = 0; i < M; i++)
        {
            string[] mStr = lines[lineIndex++].Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            float x_m = float.Parse(mStr[0], culture);
            float y_m = float.Parse(mStr[1], culture);
            float h_m = float.Parse(mStr[2], culture);
            float r_m = float.Parse(mStr[3], culture);

            Vector3 basePosTask = new Vector3(x_m, y_m, 0);
            Vector3 basePos = RegataUtils.ChangeZYAxis(basePosTask);

            GameObject mountain = RegataUtils.CreateCone("Mountain" + (i + 1), h_m, r_m, 20);
            mountain.transform.position = basePos;
            mountain.transform.parent = mountainsParent.transform;
            var mr = mountain.GetComponent<MeshRenderer>();
            mr.material = mountainMaterial ? mountainMaterial : (defaultRockMaterial ? defaultRockMaterial : RegataUtils.CreateFallbackMaterial(Color.gray));
        }

        // Create lake plane
        GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
        lake.name = "Lake";
        lake.transform.position = Vector3.zero;
        lake.transform.localScale = new Vector3(100f, 1f, 100f);
        var lakeMr = lake.GetComponent<MeshRenderer>();
        lakeMr.material = lakeMaterial ? lakeMaterial : (defaultWaterMaterial ? defaultWaterMaterial : RegataUtils.CreateFallbackMaterial(new Color(0.1f, 0.7f, 1f)));

        // Create camera
        GameObject camObj = new GameObject("PhotoCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.fieldOfView = 90f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 10000f;
        
        // Initialize with t=0
        maxT = Vector3.Distance(posA, posB) / vSpeed;
        t = 0f;
        photoCam = cam;
        UpdateCameraPosition();

        sceneBuilt = true;

        Debug.Log("Сцена сгенерирована. Используйте слайдер 'Time t' чтобы двигать камеру от точки A к точке  B.");
    }

    void UpdateCameraPosition()
    {
        if (photoCam == null) return;

        Vector3 direction = (posB - posA).normalized;
        Vector3 newPos = posA + direction * (vSpeed * t);
        photoCam.transform.position = newPos;

        Vector3 forward = RegataUtils.ChangeZYAxis(dirL.normalized);
        photoCam.transform.LookAt(photoCam.transform.position + forward, Vector3.up);
    }

    void ExportScene()
    {
        if (string.IsNullOrEmpty(outputPath))
        {
            Debug.LogError("Output file path not specified.");
            return;
        }

        GameObject boatsParent = GameObject.Find("Boats");
        if (boatsParent == null)
        {
            Debug.LogError("Boats parent not found in the scene.");
            return;
        }
        int N = boatsParent.transform.childCount;

        GameObject mountainsParent = GameObject.Find("Mountains");
        if (mountainsParent == null)
        {
            Debug.LogError("Mountains parent not found in the scene.");
            return;
        }
        int M = mountainsParent.transform.childCount;

        var culture = CultureInfo.InvariantCulture;
        List<string> lines = new List<string>();

        // Point A
        Vector3 posA_task = SnapToZero(RegataUtils.ChangeZYAxis(posA));
        lines.Add(string.Format(culture, "{0} {1} {2}", posA_task.x, posA_task.y, posA_task.z));

        // Point B
        Vector3 posB_task = SnapToZero(RegataUtils.ChangeZYAxis(posB));
        lines.Add(string.Format(culture, "{0} {1} {2}", posB_task.x, posB_task.y, posB_task.z));

        // Speed v
        lines.Add(string.Format(culture, "{0}", vSpeed));

        // Camera direction l
        Vector3 lTask = SnapToZero(dirL);
        lines.Add(string.Format(culture, "{0} {1} {2}", lTask.x, lTask.y, lTask.z));

        // N M
        lines.Add(string.Format(culture, "{0} {1}", N, M));

        // Boats
        for (int i = 0; i < N; i++)
        {
            Transform boatTransform = boatsParent.transform.GetChild(i);
            Vector3 posUnity = boatTransform.position;
            Vector3 posTask = SnapToZero(RegataUtils.ChangeZYAxis(posUnity));

            MeshFilter mf = boatTransform.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                Debug.LogError($"Mesh not found for boat {i + 1}.");
                return;
            }
            Vector3[] verts = mf.sharedMesh.vertices;

            // Assume verts[0] is the apex
            float h = verts[0].y;

            lines.Add(string.Format(culture, "{0} {1} {2}", posTask.x, posTask.y, h));
        }

        // Mountains
        for (int i = 0; i < M; i++)
        {
            Transform mountainTransform = mountainsParent.transform.GetChild(i);
            Vector3 posUnity = mountainTransform.position;
            Vector3 posTask = SnapToZero(RegataUtils.ChangeZYAxis(posUnity));

            MeshFilter mf = mountainTransform.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                Debug.LogError($"Mesh not found for mountain {i + 1}.");
                return;
            }
            Vector3[] verts = mf.sharedMesh.vertices;

            // Assume verts[0] is the apex
            float h = verts[0].y;

            // Calculate radius as max distance in xz plane for base vertices
            float maxR = 0f;
            for (int j = 1; j < verts.Length; j++)
            {
                Vector3 v = verts[j];
                float r = Mathf.Sqrt(v.x * v.x + v.z * v.z);
                if (r > maxR) maxR = r;
            }

            lines.Add(string.Format(culture, "{0} {1} {2} {3}", posTask.x, posTask.y, h, maxR));
        }

        File.WriteAllLines(outputPath, lines);
        Debug.Log("Scene exported to: " + outputPath);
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