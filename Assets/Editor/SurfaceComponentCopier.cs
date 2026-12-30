using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SurfaceComponentCopier
{
    const string ScriptName = "SurfaceComponent";
    const string ChildName = "ColliderHolder";

    // Components added by the last run
    static readonly List<Component> lastAdded = new List<Component>();

    [MenuItem("Tools/Surface Component/3. Undo Last Copy")]
    static void UndoLast()
    {
        int removed = 0;
        foreach (var c in lastAdded)
        {
            if (c == null) continue; // already removed, e.g. with Ctrl+Z
            var scene = c.gameObject.scene;
            Undo.DestroyObjectImmediate(c);
            EditorSceneManager.MarkSceneDirty(scene);
            removed++;
        }
        lastAdded.Clear();
        Debug.Log("Removed " + removed + " copied components.");
    }

    [MenuItem("Tools/Surface Component/1. Test On One")]
    static void TestOne()
    {
        var all = FindEligible();
        if (all.Count == 0)
        {
            Debug.LogWarning("Nothing to copy. Check the skip messages above.");
            return;
        }

        // Uses the selected object if it qualifies, otherwise the first one found
        var source = all.FirstOrDefault(c => c.gameObject == Selection.activeGameObject);
        if (source == null) source = all[0];

        lastAdded.Clear();
        Copy(source.gameObject);
    }

    [MenuItem("Tools/Surface Component/2. Copy All")]
    static void CopyAll()
    {
        var objects = FindEligible().Select(c => c.gameObject).Distinct().ToList();
        if (objects.Count == 0)
        {
            Debug.LogWarning("Nothing to copy.");
            return;
        }

        if (!EditorUtility.DisplayDialog("Copy SurfaceComponent",
                "Copy to ColliderHolder on " + objects.Count + " objects?", "Copy", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        lastAdded.Clear();
        foreach (var go in objects) Copy(go);
        Undo.CollapseUndoOperations(group);
        Debug.Log("Done: " + objects.Count + " objects processed.");
    }

    static List<MonoBehaviour> FindEligible()
    {
        var roots = new List<GameObject>();
#if UNITY_2021_2_OR_NEWER
        var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
#else
        var stage = UnityEditor.Experimental.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
#endif
        if (stage != null)
            roots.Add(stage.prefabContentsRoot);
        else
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isLoaded)
                    roots.AddRange(SceneManager.GetSceneAt(i).GetRootGameObjects());

        var result = new List<MonoBehaviour>();
        foreach (var root in roots)
        {
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null || c.GetType().Name != ScriptName || c.name == ChildName) continue;

                var child = c.transform.Find(ChildName);
                if (child == null)
                    Debug.Log("Skipped " + c.name + ": no child called " + ChildName, c);
                else if (child.GetComponent(c.GetType()) == null)
                    result.Add(c);
            }
        }
        return result;
    }

    static void Copy(GameObject parent)
    {
        var child = parent.transform.Find(ChildName).gameObject;
        var sources = parent.GetComponents<MonoBehaviour>()
            .Where(c => c != null && c.GetType().Name == ScriptName).ToList();

        foreach (var source in sources)
        {
            var copy = Undo.AddComponent(child, source.GetType());
            if (copy == null)
            {
                Debug.LogError("Could not add to " + parent.name + "/" + ChildName, child);
                continue;
            }

            EditorUtility.CopySerialized(source, copy);
            lastAdded.Add(copy);
            PrefabUtility.RecordPrefabInstancePropertyModifications(copy);
            EditorSceneManager.MarkSceneDirty(child.scene);
            Debug.Log("Copied from " + parent.name + " to its " + ChildName, child);
        }

        Selection.activeGameObject = child;
    }
}
