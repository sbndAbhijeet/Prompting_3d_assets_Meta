using UnityEngine;
using System.Text;

public class SceneObjectLister : MonoBehaviour
{
    public string ListAllObjectsInScene()
    {
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        StringBuilder sb = new StringBuilder();

        sb.AppendLine("Objects in scene (" + allObjects.Length + " total):");
        sb.AppendLine("---");

        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject obj = allObjects[i];
            string indent = new string(' ', (obj.transform.GetSiblingIndex() * 2));
            sb.AppendLine((i + 1) + ". " + obj.name);
        }

        return sb.ToString();
    }
}
