using UnityEngine;
using UnityEditor;

static class RegataUtils
{
    public static Vector3 ChangeZYAxis(Vector3 task)
    {
        return new Vector3(task.x, task.z, task.y);
    }

    public static GameObject CreateCone(string name, float height, float radius, int segments)
    {
        GameObject go = new GameObject(name);
        MeshFilter mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.material = new Material(Shader.Find("Standard"));

        Mesh mesh = new Mesh();

        Vector3[] vertices = new Vector3[segments + 1];
        vertices[0] = new Vector3(0, height, 0);

        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
        }

        int[] triangles = new int[segments * 3];
        for (int i = 0; i < segments; i++)
        {
            int idx = i * 3;
            triangles[idx] = 0;
            triangles[idx + 1] = (i + 1) % segments + 1; // Reversed for outward normals
            triangles[idx + 2] = i + 1;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        mf.mesh = mesh;

        return go;
    }

    public static Material LoadMaterialFromAssets(string name)
    {
        string[] guids = AssetDatabase.FindAssets($"t:Material {name}");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        Debug.LogWarning($"Material '{name}' not found. Using fallback.");
        return CreateFallbackMaterial(name switch
        {
            "Boat" => new Color(0.8f, 0.6f, 1f),
            "Rock" => new Color(0.5f, 0.5f, 0.5f),
            "Water" => new Color(0.1f, 0.7f, 1f),
            _ => Color.gray
        });
    }

    public static Material CreateFallbackMaterial(Color color)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        return mat;
    }
}