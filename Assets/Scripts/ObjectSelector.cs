using UnityEngine;

public class ObjectSelector : MonoBehaviour
{
    public static GeometryAnalyzer selectedObject;

    void Update()
    {
        if (Input.GetMouseButtonDown(0)) // Left mouse click
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                GeometryAnalyzer ga =
                    hit.collider.GetComponentInParent<GeometryAnalyzer>();

                if (ga != null)
                {
                    if(selectedObject != null)
                        selectedObject.Deselect();

                    selectedObject = ga;
                    selectedObject.Select();

                    Debug.Log("Selected object: " + ga.gameObject.name);
                }

            }
        }
    }
}
