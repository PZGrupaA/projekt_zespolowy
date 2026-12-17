using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaliczenie
{
    public class LevelRuntime : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "MainMenu")
                return;

            GameData.EnsureMoneyExists();
            GameData.ApplySavedStatsToRuntime();

            if (Object.FindAnyObjectByType<CheckpointManager>() == null)
                new GameObject("CheckpointManager").AddComponent<CheckpointManager>();

            if (Object.FindAnyObjectByType<LevelRuntime>() == null)
            {
                GameObject host = new GameObject("LevelRuntime");
                host.AddComponent<LevelRuntime>();
            }

            ArenaBootstrap.EnsureBootstrap(sceneName);
        }

        void Start()
        {
            StripMissingScriptsInScene();
            ApplyUpgradesToPlayer();

            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "Level1")
                EnsureLevel1Extras();
        }

        void ApplyUpgradesToPlayer()
        {
            GameData.ApplySavedStatsToRuntime();
            Player player = Object.FindAnyObjectByType<Player>();
            if (player != null)
                GameData.ApplyToPlayer(player);
        }

        static void StripMissingScriptsInScene()
        {
#if UNITY_EDITOR
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(roots[i]);
#endif
        }

        static void EnsureLevel1Extras()
        {
            if (Object.FindAnyObjectByType<Checkpoint>() == null)
            {
                SpawnCheckpoint(new Vector3(220f, 8f, 0f), "level1_torch_a");
                SpawnCheckpoint(new Vector3(520f, 8f, 0f), "level1_torch_b");
            }

            if (Object.FindAnyObjectByType<Coin>() == null)
            {
                SpawnCoin(new Vector3(160f, 28f, 0f));
                SpawnCoin(new Vector3(300f, 28f, 0f));
                SpawnCoin(new Vector3(420f, 40f, 0f));
                SpawnCoin(new Vector3(560f, 28f, 0f));
            }

            GoalFlag goal = Object.FindAnyObjectByType<GoalFlag>();
            if (goal != null)
                goal.requiredCoins = 5;
        }

        static void SpawnCheckpoint(Vector3 position, string id)
        {
            GameObject torch = new GameObject("pochodnia");
            torch.transform.position = position;
            Checkpoint checkpoint = torch.AddComponent<Checkpoint>();
            checkpoint.checkpointId = id;
        }

        static void SpawnCoin(Vector3 position)
        {
            GameObject coin = new GameObject("moneta");
            coin.transform.position = position;
            Coin coinComponent = coin.AddComponent<Coin>();
            coinComponent.tossOnSpawn = false;
            coinComponent.pickupId = "l1_coin_" + Mathf.RoundToInt(position.x);
        }
    }
}
