using UnityEngine;

public class GeometryAnalyzer : MonoBehaviour
{
    MeshFilter[] meshFilters;

    Renderer[] renderers;
    Color[] originalColors;

    void Start()
    {
        meshFilters = GetComponentsInChildren<MeshFilter>();

        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].material.color;
        }
    }

    // ---------------- Selection Highlight ----------------

    public void Select()
    {
        foreach (Renderer r in renderers)
            r.material.color = Color.yellow;
    }

    public void Deselect()
    {
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].material.color = originalColors[i];
    }

    // ---------------- Geometry Functions ----------------

    public float GetSurfaceArea()
    {
        float area = 0f;

        foreach (MeshFilter mf in meshFilters)
        {
            Mesh mesh = mf.mesh;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 v0 = mf.transform.TransformPoint(vertices[triangles[i]]);
                Vector3 v1 = mf.transform.TransformPoint(vertices[triangles[i + 1]]);
                Vector3 v2 = mf.transform.TransformPoint(vertices[triangles[i + 2]]);

                area += Vector3.Cross(v1 - v0, v2 - v0).magnitude * 0.5f;
            }
        }

        return area;
    }

    public float GetVolume()
    {
        float volume = 0f;

        foreach (MeshFilter mf in meshFilters)
        {
            Mesh mesh = mf.mesh;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 v0 = mf.transform.TransformPoint(vertices[triangles[i]]);
                Vector3 v1 = mf.transform.TransformPoint(vertices[triangles[i + 1]]);
                Vector3 v2 = mf.transform.TransformPoint(vertices[triangles[i + 2]]);

                volume += Vector3.Dot(v0, Vector3.Cross(v1, v2)) / 6f;
            }
        }

        return Mathf.Abs(volume);
    }

    public Vector3 GetDimensions()
    {
        Renderer[] rs = GetComponentsInChildren<Renderer>();

        Bounds bounds = rs[0].bounds;
        foreach (Renderer r in rs)
            bounds.Encapsulate(r.bounds);

        return bounds.size;
    }

    public bool FitsInBox(Vector3 boxSize)
    {
        Vector3 size = GetDimensions();

        return size.x <= boxSize.x &&
               size.y <= boxSize.y &&
               size.z <= boxSize.z;
    }

    // Returns "obj_in_box", "box_in_obj", or "none"
    // diff = box - obj per axis:
    //   all >= 0  → obj fits in box
    //   all <= 0  → box fits inside obj (reverse)
    //   mixed     → neither fits in neither
    public string CheckFit(Vector3 boxSize)
    {
        Vector3 size = GetDimensions();

        float dx = boxSize.x - size.x;
        float dy = boxSize.y - size.y;
        float dz = boxSize.z - size.z;

        bool allPositive = dx >= 0 && dy >= 0 && dz >= 0;
        bool allNegative = dx <= 0 && dy <= 0 && dz <= 0;

        if (allPositive) return "obj_in_box";
        if (allNegative) return "box_in_obj";
        return "none";
    }
}