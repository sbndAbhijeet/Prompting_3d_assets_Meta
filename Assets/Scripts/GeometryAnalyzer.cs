using UnityEngine;
using System.Text;

public class GeometryAnalyzer : MonoBehaviour
{
    MeshFilter[] meshFilters;

    Renderer[] renderers;
    Color[] originalColors;
    GameObject activeWrapBox;

    void Start()
    {
        EnsureInitialized();
    }

    void EnsureInitialized()
    {
        if (meshFilters != null && renderers != null && originalColors != null)
            return;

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
        Select(Color.yellow);
    }

    public void Select(Color selectionColor)
    {
        EnsureInitialized();

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;

            Color c = selectionColor;
            c.a = r.material.color.a;
            r.material.color = c;
        }
    }

    public void Deselect()
    {
        EnsureInitialized();

        for (int i = 0; i < renderers.Length; i++)
            renderers[i].material.color = originalColors[i];
    }

    public void SetTransparency(float alpha)
    {
        EnsureInitialized();

        alpha = Mathf.Clamp01(alpha);

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material mat = r.material;

            // URP/Lit style
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
            }

            if (mat.HasProperty("_Blend"))
            {
                mat.SetFloat("_Blend", 0f);
            }

            // Built-in Standard style
            if (mat.HasProperty("_Mode"))
            {
                mat.SetFloat("_Mode", 3f);
            }

            if (mat.HasProperty("_SrcBlend"))
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);

            if (mat.HasProperty("_DstBlend"))
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            if (mat.HasProperty("_ZWrite"))
                mat.SetInt("_ZWrite", 0);

            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            Color c = mat.color;
            c.a = alpha;
            mat.color = c;
        }
    }

    public void RestoreOriginalVisuals()
    {
        Deselect();
    }

    // ---------------- Geometry Functions ----------------

    public float GetSurfaceArea()
    {
        EnsureInitialized();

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
        EnsureInitialized();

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
        Bounds bounds = GetWorldBounds();
        return bounds.size;
    }

    public Bounds GetWorldBounds()
    {
        EnsureInitialized();

        if (renderers == null || renderers.Length == 0)
        {
            return new Bounds(transform.position, Vector3.zero);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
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

    // ----------------  Scene Object Listing ----------------

    public string ListAllObjectsInScene()
    {
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        StringBuilder sb = new StringBuilder();

        sb.AppendLine("Objects in scene:");
        for (int i = 0; i < allObjects.Length; i++)
        {
            sb.AppendLine((i + 1) + ". " + allObjects[i].name);
        }

        return sb.ToString();
    }

    // ----------------  Material & Physical Properties ----------------

    public string GetMaterialInfo()
    {
        StringBuilder sb = new StringBuilder();

        if (renderers.Length == 0)
        {
            return "No renderers found.";
        }

        sb.AppendLine("Material Information:");
        for (int i = 0; i < renderers.Length; i++)
        {
            Material mat = renderers[i].material;
            sb.AppendLine("  Renderer " + (i + 1) + ":");
            sb.AppendLine("    Material: " + mat.name);
            sb.AppendLine("    Color: RGB(" + mat.color.r.ToString("F2") + ", " + mat.color.g.ToString("F2") + ", " + mat.color.b.ToString("F2") + ")");
            sb.AppendLine("    Shader: " + mat.shader.name);
        }

        return sb.ToString();
    }

    public string GetPhysicalProperties()
    {
        StringBuilder sb = new StringBuilder();

        Rigidbody rb = GetComponent<Rigidbody>();
        Collider[] colliders = GetComponentsInChildren<Collider>();

        sb.AppendLine("Physical Properties:");

        if (rb != null)
        {
            sb.AppendLine("  Rigidbody:");
            sb.AppendLine("    Mass: " + rb.mass.ToString("F2"));
            sb.AppendLine("    Is Kinematic: " + rb.isKinematic);
            sb.AppendLine("    Use Gravity: " + rb.useGravity);
            sb.AppendLine("    Drag: " + rb.drag.ToString("F2"));
            sb.AppendLine("    Angular Drag: " + rb.angularDrag.ToString("F2"));
        }
        else
        {
            sb.AppendLine("  No Rigidbody attached.");
        }

        if (colliders.Length > 0)
        {
            sb.AppendLine("  Colliders: " + colliders.Length);
            for (int i = 0; i < colliders.Length; i++)
            {
                sb.AppendLine("    " + (i + 1) + ". " + colliders[i].GetType().Name + " (Is Trigger: " + colliders[i].isTrigger + ")");
            }
        }
        else
        {
            sb.AppendLine("  No colliders found.");
        }

        return sb.ToString();
    }

    // ----------------  Complete Object Analysis ----------------

    public string GetCompleteObjectInfo()
    {
        StringBuilder sb = new StringBuilder();

        GameObject obj = gameObject;
        sb.AppendLine("=== Complete Object Analysis ===");
        sb.AppendLine("Name: " + obj.name);
        sb.AppendLine("Active: " + obj.activeInHierarchy);
        sb.AppendLine("Position: " + obj.transform.position.ToString("F2"));
        sb.AppendLine("Scale: " + obj.transform.localScale.ToString("F2"));
        sb.AppendLine("");
        sb.AppendLine("Geometry:");
        sb.AppendLine("  Dimensions: " + GetDimensions().ToString("F2"));
        sb.AppendLine("  Volume: " + GetVolume().ToString("F2"));
        sb.AppendLine("  Surface Area: " + GetSurfaceArea().ToString("F2"));
        sb.AppendLine("  Vertex Count: " + GetVertexCount());
        sb.AppendLine("");
        sb.Append(GetMaterialInfo());
        sb.AppendLine("");
        sb.Append(GetPhysicalProperties());

        return sb.ToString();
    }

    public int GetVertexCount()
    {
        EnsureInitialized();

        int totalVertices = 0;
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.mesh != null)
                totalVertices += mf.mesh.vertexCount;
        }
        return totalVertices;
    }

    // ----------------  Runtime Wrapping Box ----------------

    public string WrapObjectInTransparentBox(float paddingPercent = 0.05f, float alpha = 0.28f)
    {
        EnsureInitialized();

        if (renderers == null || renderers.Length == 0)
        {
            return "Cannot create wrapping box: selected object has no renderer bounds.";
        }

        Bounds objectBounds = GetWorldBounds();
        Vector3 objectSize = objectBounds.size;

        float maxAxis = Mathf.Max(objectSize.x, Mathf.Max(objectSize.y, objectSize.z));
        float padding = Mathf.Max(0.01f, maxAxis * Mathf.Max(0.0f, paddingPercent));
        Vector3 boxSize = objectSize + new Vector3(padding, padding, padding);

        if (activeWrapBox != null)
        {
            Destroy(activeWrapBox);
        }

        activeWrapBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
        activeWrapBox.name = "WrapBox_" + gameObject.name;
        activeWrapBox.transform.position = objectBounds.center;
        activeWrapBox.transform.rotation = Quaternion.identity;
        activeWrapBox.transform.localScale = boxSize;

        Collider wrapCollider = activeWrapBox.GetComponent<Collider>();
        if (wrapCollider != null)
            Destroy(wrapCollider);

        Renderer wrapRenderer = activeWrapBox.GetComponent<Renderer>();
        Material wrapMaterial = CreateTransparentMaterial(alpha);
        wrapRenderer.material = wrapMaterial;

        float requiredSurfaceArea = 2f * (
            boxSize.x * boxSize.y +
            boxSize.y * boxSize.z +
            boxSize.z * boxSize.x
        );

        float boxVolume = boxSize.x * boxSize.y * boxSize.z;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Wrapping box created successfully.");
        sb.AppendLine("Object: " + gameObject.name);
        sb.AppendLine("Box Name: " + activeWrapBox.name);
        sb.AppendLine("Box Center: " + objectBounds.center.ToString("F2"));
        sb.AppendLine("Box Dimensions (W x H x D): " + boxSize.x.ToString("F2") + " x " + boxSize.y.ToString("F2") + " x " + boxSize.z.ToString("F2"));
        sb.AppendLine("Required Surface Area (material coverage): " + requiredSurfaceArea.ToString("F2") + " sq.units");
        sb.AppendLine("Box Volume: " + boxVolume.ToString("F2") + " cubic units");
        sb.AppendLine("Material: " + wrapMaterial.name);
        sb.AppendLine("Shader: " + wrapMaterial.shader.name);
        sb.AppendLine("Transparency Alpha: " + alpha.ToString("F2"));
        sb.AppendLine("Verification: Selected object is enclosed by the generated bounding box.");

        return sb.ToString();
    }

    Material CreateTransparentMaterial(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");

        Material material = new Material(shader);
        material.name = "WrapTransparentMaterial";

        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);

        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);

        if (material.HasProperty("_Mode"))
            material.SetFloat("_Mode", 3f);

        if (material.HasProperty("_SrcBlend"))
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);

        if (material.HasProperty("_DstBlend"))
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        if (material.HasProperty("_ZWrite"))
            material.SetInt("_ZWrite", 0);

        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        Color boxColor = new Color(0.2f, 0.8f, 1f, alpha);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", boxColor);

        material.color = boxColor;

        return material;
    }
}