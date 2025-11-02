using UnityEngine;
using UnityEditor;

public class MountainCreator : EditorWindow
{
    float x = 0f;
    float y = 0f;
    float h = 10f;
    float r = 5f;
    Material mountainMaterial;

    [MenuItem("Tools/Mountain Creator")]
    static void Init()
    {
        var window = GetWindow<MountainCreator>("Mountain Creator");
        window.LoadDefaultMaterial();
        window.Show();
    }

    void LoadDefaultMaterial()
    {
        mountainMaterial = RegataUtils.LoadMaterialFromAssets("Rock");
    }

    void OnGUI()
    {
        GUILayout.Label("Mountain Parameters (in task space):");
        x = EditorGUILayout.FloatField("X:", x);
        y = EditorGUILayout.FloatField("Y:", y);
        h = EditorGUILayout.FloatField("Height:", h);
        r = EditorGUILayout.FloatField("Radius:", r);

        mountainMaterial = (Material)EditorGUILayout.ObjectField("Mountain Material", mountainMaterial, typeof(Material), false);

        if (GUILayout.Button("Create Mountain"))
        {
            CreateMountain();
        }
    }

    void CreateMountain()
    {
        GameObject mountainsParent = GameObject.Find("Mountains");
        if (mountainsParent == null)
        {
            mountainsParent = new GameObject("Mountains");
        }

        Vector3 basePosTask = new Vector3(x, y, 0);
        Vector3 basePos = RegataUtils.ChangeZYAxis(basePosTask);

        string name = "Mountain" + (mountainsParent.transform.childCount + 1);
        GameObject mountain = RegataUtils.CreateCone(name, h, r, 20);
        mountain.transform.position = basePos;
        mountain.transform.parent = mountainsParent.transform;

        var mr = mountain.GetComponent<MeshRenderer>();
        mr.material = mountainMaterial ? mountainMaterial : RegataUtils.LoadMaterialFromAssets("Rock");

        Debug.Log("Mountain created: " + name);
    }
}