using UnityEngine;

public class ObjectSelector : MonoBehaviour
{
    public static GeometryAnalyzer selectedA;
    public static GeometryAnalyzer selectedB;

    // Backward-compatibility for existing single-object queries.
    public static GeometryAnalyzer selectedObject;

    [Header("Selection Colors")]
    public Color firstSelectionColor = Color.yellow;
    public Color secondSelectionColor = Color.cyan;

    [Header("Click Settings")]
    public float doubleClickThreshold = 0.30f;

    [Header("Fit Visualization")]
    [Range(0.05f, 1f)]
    public float containerAlpha = 0.35f;

    float lastClickTime = -10f;
    GeometryAnalyzer lastClickedObject;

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
                    bool isDoubleClick =
                        ga == lastClickedObject &&
                        (Time.time - lastClickTime) <= doubleClickThreshold;

                    if (isDoubleClick)
                    {
                        DeselectObject(ga);
                        Debug.Log("Deselected object: " + ga.gameObject.name);
                    }
                    else
                    {
                        SelectObject(ga);
                        Debug.Log("Selected object: " + ga.gameObject.name);
                    }

                    lastClickedObject = ga;
                    lastClickTime = Time.time;
                }

            }
        }
    }

    void SelectObject(GeometryAnalyzer ga)
    {
        // Keep legacy single selection as the most recently clicked object.
        selectedObject = ga;

        if (selectedA == ga || selectedB == ga)
        {
            ApplySelectionColors();
            return;
        }

        if (selectedA == null)
        {
            selectedA = ga;
            ApplySelectionColors();
            return;
        }

        if (selectedB == null)
        {
            selectedB = ga;
            ApplySelectionColors();
            return;
        }

        // If both slots are occupied, replace second selection.
        selectedB.RestoreOriginalVisuals();
        selectedB = ga;
        ApplySelectionColors();
    }

    void DeselectObject(GeometryAnalyzer ga)
    {
        if (selectedA == ga)
        {
            selectedA.RestoreOriginalVisuals();
            selectedA = null;
        }

        if (selectedB == ga)
        {
            selectedB.RestoreOriginalVisuals();
            selectedB = null;
        }

        if (selectedObject == ga)
            selectedObject = null;

        ApplySelectionColors();
    }

    void ApplySelectionColors()
    {
        if (selectedA != null)
            selectedA.Select(firstSelectionColor);

        if (selectedB != null)
            selectedB.Select(secondSelectionColor);
    }

    public static bool HasTwoSelectedObjects()
    {
        return selectedA != null && selectedB != null;
    }

    public static void ClearFitVisualization()
    {
        if (selectedA != null)
            selectedA.RestoreOriginalVisuals();

        if (selectedB != null)
            selectedB.RestoreOriginalVisuals();
    }

    public string TryFitSelectedObjectsAndVisualize(out string result)
    {
        if (!HasTwoSelectedObjects())
        {
            result = "Please select two objects first (single-click to select, double-click to deselect).";
            return "none";
        }

        GeometryAnalyzer obj1 = selectedA;
        GeometryAnalyzer obj2 = selectedB;

        Bounds b1 = obj1.GetWorldBounds();
        Bounds b2 = obj2.GetWorldBounds();

        bool oneInTwo = FitsByBounds(b1, b2);
        bool twoInOne = FitsByBounds(b2, b1);

        if (oneInTwo && twoInOne)
        {
            // Equal bounds or near-equal case.
            VisualizeContainment(obj1, obj2);
            result = obj1.name + " and " + obj2.name + " are similarly sized (both fit by bounds). Showing " + obj1.name + " centered in " + obj2.name + ".";
            return "both";
        }

        if (oneInTwo)
        {
            VisualizeContainment(obj1, obj2);
            bool verified = VerifyInside(obj1.GetWorldBounds(), obj2.GetWorldBounds());
            result = obj1.name + " fits inside " + obj2.name + (verified ? " (verified)." : " (approximate by bounds).");
            return "a_in_b";
        }

        if (twoInOne)
        {
            VisualizeContainment(obj2, obj1);
            bool verified = VerifyInside(obj2.GetWorldBounds(), obj1.GetWorldBounds());
            result = obj2.name + " fits inside " + obj1.name + (verified ? " (verified)." : " (approximate by bounds).");
            return "b_in_a";
        }

        result = obj1.name + " and " + obj2.name + " cannot fit inside each other (by bounds).";
        return "none";
    }

    bool FitsByBounds(Bounds inner, Bounds outer)
    {
        Vector3 innerSize = inner.size;
        Vector3 outerSize = outer.size;

        return innerSize.x <= outerSize.x &&
               innerSize.y <= outerSize.y &&
               innerSize.z <= outerSize.z;
    }

    bool VerifyInside(Bounds inner, Bounds outer)
    {
        return inner.min.x >= outer.min.x && inner.max.x <= outer.max.x &&
               inner.min.y >= outer.min.y && inner.max.y <= outer.max.y &&
               inner.min.z >= outer.min.z && inner.max.z <= outer.max.z;
    }

    void VisualizeContainment(GeometryAnalyzer inner, GeometryAnalyzer outer)
    {
        // Reset both visuals first.
        inner.RestoreOriginalVisuals();
        outer.RestoreOriginalVisuals();

        Bounds outerBounds = outer.GetWorldBounds();
        Bounds innerBounds = inner.GetWorldBounds();

        Vector3 delta = outerBounds.center - innerBounds.center;
        inner.transform.position += delta;

        outer.SetTransparency(containerAlpha);

        // Keep selection colors visible too.
        if (inner == selectedA) inner.Select(firstSelectionColor);
        if (inner == selectedB) inner.Select(secondSelectionColor);
        if (outer == selectedA) outer.Select(firstSelectionColor);
        if (outer == selectedB) outer.Select(secondSelectionColor);
    }
}
