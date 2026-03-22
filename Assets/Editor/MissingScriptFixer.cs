#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MissingScriptFixer
{
    [MenuItem("Tools/Metaverse/Fix GamaManager Missing Script")]
    public static void FixGamaManagerMissingScript()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid())
        {
            Debug.LogError("No valid active scene found.");
            return;
        }

        int removedMissingCount = 0;
        int addedLlmClientCount = 0;

        GameObject[] rootObjects = activeScene.GetRootGameObjects();
        foreach (GameObject root in rootObjects)
        {
            removedMissingCount += ProcessHierarchy(root, ref addedLlmClientCount);
        }

        if (removedMissingCount > 0 || addedLlmClientCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
        }

        Debug.Log($"MissingScriptFixer complete. Removed missing components: {removedMissingCount}, added LLMClient: {addedLlmClientCount}.");
    }

    private static int ProcessHierarchy(GameObject go, ref int addedLlmClientCount)
    {
        int removed = 0;

        bool isTargetManager = go.name == "GamaManager" || go.name == "GameManager";
        if (isTargetManager)
        {
            int before = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (before > 0)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                removed += before;
            }

            if (go.GetComponent<LLMClient>() == null)
            {
                go.AddComponent<LLMClient>();
                addedLlmClientCount++;
            }
        }

        foreach (Transform child in go.transform)
        {
            removed += ProcessHierarchy(child.gameObject, ref addedLlmClientCount);
        }

        return removed;
    }
}
#endif
