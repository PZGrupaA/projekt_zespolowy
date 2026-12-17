using System;
using UnityEngine;

namespace Zaliczenie
{
    public class Money : MonoBehaviour
    {
        public static Money Instance { get; private set; }

        public int Coins { get; private set; }
        public event Action<int> CoinCollected;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Coins = GameData.Coins;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void SetCoins(int value)
        {
            Coins = Mathf.Max(0, value);
            GameData.Coins = Coins;
            CoinCollected?.Invoke(Coins);
        }

        public void AddCoin(int amount = 1)
        {
            if (amount == 0)
                return;

            Coins = Mathf.Max(0, Coins + amount);
            GameData.Coins = Coins;
            CoinCollected?.Invoke(Coins);
        }

        public bool Spend(int amount)
        {
            if (amount <= 0)
                return true;
            if (Coins < amount)
                return false;

            Coins -= amount;
            GameData.Coins = Coins;
            CoinCollected?.Invoke(Coins);
            return true;
        }
    }
}
