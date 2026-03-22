using UnityEngine;
using TMPro;

public class ObjectClickAnalyzer : MonoBehaviour
{
    public TMP_Text responseText;

    void Awake()
    {
        if (responseText != null)
        {
            responseText.text = "Click on an object to analyze its geometry.";
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) // Left click
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                AnalyzeObject(hit.collider.gameObject);
            }
        }
    }

    void AnalyzeObject(GameObject obj)
    {
        MeshFilter meshFilter = obj.GetComponent<MeshFilter>();

        if (meshFilter != null)
        {
            Mesh mesh = meshFilter.mesh;

            Vector3 size = mesh.bounds.size;
            int vertices = mesh.vertexCount;

            string info =
                "Object: " + obj.name + "\n" +
                "Width: " + size.x.ToString("F2") + "\n" +
                "Height: " + size.y.ToString("F2") + "\n" +
                "Depth: " + size.z.ToString("F2") + "\n" +
                "Vertices: " + vertices;

            responseText.text = info;
        }
        else
        {
            responseText.text = "No mesh data found.";
        }
    }
}