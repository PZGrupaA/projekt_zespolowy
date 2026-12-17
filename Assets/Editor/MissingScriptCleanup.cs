using UnityEditor;
using UnityEngine;

namespace Zaliczenie.EditorTools
{
    public static class MissingScriptCleanup
    {
        [MenuItem("Tools/Zaliczenie/Remove Missing Scripts In Open Scene")]
        public static void CleanOpenScene()
        {
            int removed = 0;
            GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(roots[i]);

            Debug.Log("Removed missing scripts: " + removed);
        }

        [InitializeOnLoadMethod]
        static void AutoCleanOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying)
                    return;

                GameObject[] roots = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int removed = 0;
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] != null && roots[i].transform.parent == null)
                        removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(roots[i]);
                }

                if (removed > 0)
                    Debug.Log("Auto-removed missing scripts: " + removed);
            };
        }
    }
}
