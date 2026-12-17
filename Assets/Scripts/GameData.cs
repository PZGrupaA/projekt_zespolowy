using UnityEngine;

namespace Zaliczenie
{
    public static class GameData
    {
        public const int BaseMaxHealth = 1000;
        public const int BaseAttack = 3;
        public const int UpgradedMaxHealth = 1500;
        public const float AttackUpgradeMultiplier = 1.5f;
        public const int UpgradeShopCost = 5;
        public const int ExtraLetterScore = 50;
        public const int CoinsPerExtraLetter = 2;
        public const int CoinCostForLetter = 3;

        const string PrefHasSave = "gd_has_save";
        const string PrefLevel = "gd_level";
        const string PrefMaxHp = "gd_max_hp";
        const string PrefAttack = "gd_attack";
        const string PrefCoins = "gd_coins";
        const string PrefScore = "gd_score";
        const string PrefExtraLetters = "gd_extra_letters";

        public static int MaxHealth = BaseMaxHealth;
        public static int Attack = BaseAttack;
        public static int Coins;
        public static int Score;
        public static int ExtraLetters;
        public static int LastLevel = 1;
        public static bool HasSave;

        public static void ResetForNewGame()
        {
            MaxHealth = BaseMaxHealth;
            Attack = BaseAttack;
            Coins = 0;
            Score = 0;
            ExtraLetters = 0;
            LastLevel = 1;
            HasSave = false;
            LevelProgress.ResetToFirstLevel();
            ClearSave();
            SyncMoney();
        }

        public static void ResetLevelCollectibles()
        {
            Coins = 0;
            Score = 0;
            ExtraLetters = 0;
            SyncMoney();
        }

        public static void ApplyUpgradeHealth()
        {
            MaxHealth = UpgradedMaxHealth;
            PersistProgress(Mathf.Max(LevelProgress.CurrentLevel, 1));
        }

        public static void ApplyUpgradeAttack()
        {
            Attack = Mathf.Max(1, Mathf.RoundToInt(BaseAttack * AttackUpgradeMultiplier));
            PersistProgress(Mathf.Max(LevelProgress.CurrentLevel, 1));
        }

        public static void ApplySavedStatsToRuntime()
        {
            if (PlayerPrefs.GetInt(PrefHasSave, 0) != 1)
            {
                SyncMoney();
                return;
            }

            MaxHealth = Mathf.Max(BaseMaxHealth, PlayerPrefs.GetInt(PrefMaxHp, MaxHealth));
            Attack = Mathf.Max(1, PlayerPrefs.GetInt(PrefAttack, Attack));
            Coins = Mathf.Max(0, PlayerPrefs.GetInt(PrefCoins, Coins));
            Score = Mathf.Max(0, PlayerPrefs.GetInt(PrefScore, Score));
            SyncMoney();
        }

        public static void ApplyToPlayer(Player player)
        {
            if (player == null)
                return;

            player.stats.maxHealth = MaxHealth;
            player.stats.attack = Attack;

            Health health = player.GetComponent<Health>();
            if (health != null)
                health.SetMaxHealth(MaxHealth, true);
        }

        public static void AddScore(int amount)
        {
            if (amount == 0)
                return;
            Score = Mathf.Max(0, Score + amount);
        }

        public static void AddExtraLetter(int amount = 1)
        {
            ExtraLetters = Mathf.Max(0, ExtraLetters + amount);
        }

        public static void SetCoins(int value)
        {
            Coins = Mathf.Max(0, value);
            SyncMoney();
        }

        public static bool SpendCoins(int amount)
        {
            if (amount <= 0)
                return true;
            if (Coins < amount)
                return false;
            Coins -= amount;
            SyncMoney();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount == 0)
                return;
            Coins = Mathf.Max(0, Coins + amount);
            SyncMoney();
        }

        public static void PersistProgress(int level)
        {
            LastLevel = Mathf.Clamp(level, 1, 3);
            HasSave = true;
            PlayerPrefs.SetInt(PrefHasSave, 1);
            PlayerPrefs.SetInt(PrefLevel, LastLevel);
            PlayerPrefs.SetInt(PrefMaxHp, MaxHealth);
            PlayerPrefs.SetInt(PrefAttack, Attack);
            PlayerPrefs.SetInt(PrefCoins, Coins);
            PlayerPrefs.SetInt(PrefScore, Score);
            PlayerPrefs.SetInt(PrefExtraLetters, ExtraLetters);
            PlayerPrefs.Save();
        }

        public static bool TryLoadSave()
        {
            HasSave = PlayerPrefs.GetInt(PrefHasSave, 0) == 1;
            if (!HasSave)
                return false;

            LastLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefLevel, 1), 1, 3);
            MaxHealth = Mathf.Max(BaseMaxHealth, PlayerPrefs.GetInt(PrefMaxHp, BaseMaxHealth));
            Attack = Mathf.Max(1, PlayerPrefs.GetInt(PrefAttack, BaseAttack));
            Coins = Mathf.Max(0, PlayerPrefs.GetInt(PrefCoins, 0));
            Score = Mathf.Max(0, PlayerPrefs.GetInt(PrefScore, 0));
            ExtraLetters = Mathf.Max(0, PlayerPrefs.GetInt(PrefExtraLetters, 0));
            LevelProgress.CurrentLevel = LastLevel;
            SyncMoney();
            return true;
        }

        public static void ClearSave()
        {
            PlayerPrefs.DeleteKey(PrefHasSave);
            PlayerPrefs.DeleteKey(PrefLevel);
            PlayerPrefs.DeleteKey(PrefMaxHp);
            PlayerPrefs.DeleteKey(PrefAttack);
            PlayerPrefs.DeleteKey(PrefCoins);
            PlayerPrefs.DeleteKey(PrefScore);
            PlayerPrefs.DeleteKey(PrefExtraLetters);
            PlayerPrefs.Save();
            HasSave = false;
        }

        public static void SyncMoney()
        {
            if (Money.Instance != null)
                Money.Instance.SetCoins(Coins);
        }

        public static void EnsureMoneyExists()
        {
            if (Money.Instance != null)
            {
                Money.Instance.SetCoins(Coins);
                return;
            }

            GameObject moneyObject = new GameObject("Money");
            Money money = moneyObject.AddComponent<Money>();
            money.SetCoins(Coins);
        }
    }
}
