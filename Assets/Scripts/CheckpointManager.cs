using System.Collections.Generic;
using UnityEngine;

namespace Zaliczenie
{
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        public bool HasCheckpoint { get; private set; }

        Vector3 savedPosition;
        int savedCoins;
        int savedScore;
        int savedExtraLetters;
        readonly List<char> savedLetters = new List<char>();
        readonly HashSet<string> savedCollectedIds = new HashSet<string>();

        readonly Dictionary<string, PickupRecord> trackedPickups = new Dictionary<string, PickupRecord>();

        class PickupRecord
        {
            public string Id;
            public Vector3 Position;
            public bool IsLetter;
            public char Letter;
            public bool Collected;
            public GameObject LiveObject;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ResetRuntime();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ResetRuntime()
        {
            HasCheckpoint = false;
            savedCoins = 0;
            savedScore = 0;
            savedExtraLetters = 0;
            savedLetters.Clear();
            savedCollectedIds.Clear();
            trackedPickups.Clear();
        }

        public void RegisterPickup(string id, Vector3 position, bool isLetter, char letter, GameObject live)
        {
            if (string.IsNullOrEmpty(id))
                return;

            trackedPickups[id] = new PickupRecord
            {
                Id = id,
                Position = position,
                IsLetter = isLetter,
                Letter = letter,
                Collected = false,
                LiveObject = live
            };
        }

        public void NotifyCollected(string id)
        {
            if (string.IsNullOrEmpty(id))
                return;

            if (trackedPickups.TryGetValue(id, out PickupRecord record))
            {
                record.Collected = true;
                record.LiveObject = null;
            }
        }

        public void SaveAt(Checkpoint checkpoint)
        {
            if (checkpoint == null)
                return;

            HasCheckpoint = true;
            savedPosition = checkpoint.transform.position + Vector3.up * 8f;
            savedCoins = GameData.Coins;
            savedScore = GameData.Score;
            savedExtraLetters = GameData.ExtraLetters;

            savedLetters.Clear();
            if (LetterBag.Instance != null)
            {
                for (int i = 0; i < LetterBag.Instance.Count; i++)
                    savedLetters.Add(LetterBag.Instance.Get(i));
            }

            savedCollectedIds.Clear();
            foreach (KeyValuePair<string, PickupRecord> pair in trackedPickups)
            {
                if (pair.Value.Collected)
                    savedCollectedIds.Add(pair.Key);
            }
        }

        public void RespawnPlayerAtCheckpoint(Player player)
        {
            if (player == null)
                return;

            GameData.SetCoins(savedCoins);
            GameData.Score = savedScore;
            GameData.ExtraLetters = savedExtraLetters;

            if (LetterBag.Instance != null)
                LetterBag.Instance.RestoreLetters(savedLetters);

            RestorePickupsAfterCheckpoint();

            player.transform.position = savedPosition;
            if (player.Body != null)
                player.Body.linearVelocity = Vector2.zero;

            Health health = player.GetComponent<Health>();
            if (health != null)
            {
                health.SetMaxHealth(GameData.MaxHealth, true);
            }

            CameraFollow camera = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (camera != null)
                camera.target = player.transform;
        }

        void RestorePickupsAfterCheckpoint()
        {
            Transform level = GameObject.Find("Level") != null ? GameObject.Find("Level").transform : null;

            foreach (KeyValuePair<string, PickupRecord> pair in trackedPickups)
            {
                PickupRecord record = pair.Value;
                bool wasSavedCollected = savedCollectedIds.Contains(record.Id);

                if (wasSavedCollected)
                {
                    if (record.LiveObject != null)
                        Object.Destroy(record.LiveObject);
                    record.LiveObject = null;
                    record.Collected = true;
                    continue;
                }

                if (record.LiveObject == null)
                {
                    record.LiveObject = SpawnPickup(record, level);
                    record.Collected = false;
                }
            }
        }

        static GameObject SpawnPickup(PickupRecord record, Transform level)
        {
            if (record.IsLetter)
            {
                GameObject pickup = new GameObject("letter_" + record.Letter);
                if (level != null)
                    pickup.transform.SetParent(level, false);
                pickup.transform.position = record.Position;
                LetterPickup letter = pickup.AddComponent<LetterPickup>();
                letter.letter = record.Letter;
                letter.tossOnSpawn = false;
                letter.pickupId = record.Id;
                letter.registerWithCheckpoint = false;
                return pickup;
            }

            GameObject coin = new GameObject("moneta");
            if (level != null)
                coin.transform.SetParent(level, false);
            coin.transform.position = record.Position;
            Coin coinComponent = coin.AddComponent<Coin>();
            coinComponent.tossOnSpawn = false;
            coinComponent.pickupId = record.Id;
            coinComponent.registerWithCheckpoint = false;
            return coin;
        }
    }
}
