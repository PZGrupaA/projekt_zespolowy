using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaliczenie
{
    public class Hud : MonoBehaviour
    {
        Health playerHealth;
        Player playerComponent;
        bool showContinuePrompt;
        bool showRiddleScreen;
        bool showWin;
        bool showExchange;
        bool showUpgradeShop;
        bool isPaused;
        bool portalCheckPending;
        float deathShownAt;
        Font uiFont;
        int finishRequiredCoins = 10;

        readonly int[] answerBagIndices = { -1, -1, -1, -1, -1 };

        Texture2D pixel;
        Texture2D hudButtonBg;
        Texture2D hudButtonHover;
        GUIStyle titleStyle;
        GUIStyle subtitleStyle;
        GUIStyle hintStyle;
        GUIStyle retryStyle;
        GUIStyle leaveStyle;
        GUIStyle hudLabelStyle;
        GUIStyle hudButtonStyle;
        GUIStyle riddleTitleStyle;
        GUIStyle riddleStyle;
        GUIStyle letterStyle;
        bool stylesReady;

        string pendingSceneLoad;

        void OnEnable()
        {
            BindPlayer();
        }

        void BindPlayer()
        {
            if (playerHealth != null)
                playerHealth.Died -= OnPlayerDied;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerComponent = player.GetComponent<Player>();
                playerHealth = player.GetComponent<Health>();
                if (playerHealth != null)
                    playerHealth.Died += OnPlayerDied;
            }
        }

        void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.Died -= OnPlayerDied;

            Time.timeScale = 1f;
        }

        public void OpenRiddleAtFinish()
        {
            OpenRiddleAtFinish(10);
        }

        public void OpenRiddleAtFinish(int requiredCoins)
        {
            if (showWin || showRiddleScreen || showUpgradeShop || showExchange)
                return;
            if (GoalFlag.IsIgnoring)
                return;

            finishRequiredCoins = Mathf.Max(0, requiredCoins);
            isPaused = false;
            showExchange = false;
            showRiddleScreen = true;
            for (int i = 0; i < answerBagIndices.Length; i++)
                answerBagIndices[i] = -1;

            Time.timeScale = 0f;
        }

        void Update()
        {
            if (!string.IsNullOrEmpty(pendingSceneLoad))
            {
                string sceneToLoad = pendingSceneLoad;
                pendingSceneLoad = null;
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneToLoad);
                return;
            }

            if (playerComponent == null)
                BindPlayer();

            if (showContinuePrompt)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                    ContinueGame();
                else if (Input.GetKeyDown(KeyCode.Escape))
                    QuitOrEndGame();
                return;
            }

            if (showUpgradeShop)
                return;

            if (showWin)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                {
                    if (LevelProgress.CurrentLevel < 3)
                        StartNextLevel();
                    else
                        RestartLevel();
                }
                else if (Input.GetKeyDown(KeyCode.Escape))
                {
                    QuitOrEndGame();
                }
                return;
            }

            if (showRiddleScreen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    showRiddleScreen = false;
                    Time.timeScale = 1f;
                }
                return;
            }

            if (showExchange)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                    CloseExchange();
                return;
            }

            if (Input.GetKeyDown(KeyCode.E))
                OpenExchange();

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                TogglePause();
        }

        void OpenExchange()
        {
            showExchange = true;
            isPaused = false;
            Time.timeScale = 0f;
        }

        void CloseExchange()
        {
            showExchange = false;
            Time.timeScale = 1f;

            if (portalCheckPending)
            {
                portalCheckPending = false;
                if (CanFinishLevel())
                    OpenRiddleAtFinish(finishRequiredCoins > 0 ? finishRequiredCoins : LevelLayout.DefaultRequiredCoins);
            }
        }

        bool CanFinishLevel()
        {
            int letters = LetterBag.Instance != null ? LetterBag.Instance.Count : 0;
            int needCoins = finishRequiredCoins > 0 ? finishRequiredCoins : LevelLayout.DefaultRequiredCoins;
            return letters >= LetterBag.TargetCount && GameData.Coins >= needCoins;
        }

        void TogglePause()
        {
            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
        }

        void OnPlayerDied()
        {
            isPaused = false;
            showRiddleScreen = false;
            showExchange = false;
            showUpgradeShop = false;
            showContinuePrompt = true;
            deathShownAt = Time.unscaledTime;
            Time.timeScale = 0f;
        }

        void OnGUI()
        {
            if (showContinuePrompt)
            {
                DrawDeathScreen();
                return;
            }

            if (showUpgradeShop)
            {
                DrawUpgradeShop();
                return;
            }

            if (showWin)
            {
                DrawWinScreen();
                return;
            }

            if (showRiddleScreen)
            {
                DrawFinalRiddleScreen();
                return;
            }

            if (showExchange)
            {
                DrawExchangePanel();
                return;
            }

            if (isPaused)
            {
                DrawPauseScreen();
                return;
            }

            DrawPlayHud();
        }

        void DrawPlayHud()
        {
            EnsureStyles();

            int screen = 1;
            if (LevelLayout.ScreenWidth > 1f)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    screen = Mathf.Clamp(Mathf.FloorToInt(player.transform.position.x / LevelLayout.ScreenWidth) + 1, 1, LevelLayout.ScreenCount);
            }

            int collected = LetterBag.Instance != null ? LetterBag.Instance.Count : 0;

            GUI.Label(new Rect(16f, 10f, 520f, 20f),
                "Level " + LevelProgress.CurrentLevel + "  screen " + screen + " / " + LevelLayout.ScreenCount + "   Score " + GameData.Score,
                hudLabelStyle);
            GUI.Label(new Rect(16f, 30f, 520f, 20f),
                "Letters " + collected + " / " + LetterBag.TargetCount + "   Coins " + GameData.Coins + "   Extra " + GameData.ExtraLetters,
                hudLabelStyle);

            float btnW = 70f;
            float btnH = 26f;
            float gap = 6f;
            float right = Screen.width - 14f;
            Rect tradeRect = new Rect(right - btnW, 10f, btnW, btnH);
            Rect pauseRect = new Rect(tradeRect.x - gap - btnW, 10f, btnW, btnH);

            if (DrawFramedButton(pauseRect, "PAUSE"))
                TogglePause();
            if (DrawFramedButton(tradeRect, "TRADE"))
                OpenExchange();
        }

        bool DrawFramedButton(Rect rect, string label)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.85f, 0.85f, 0.9f, 0.55f);
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), pixel);
            GUI.color = prev;
            return GUI.Button(rect, label, hudButtonStyle);
        }

        void DrawExchangePanel()
        {
            EnsureStyles();

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = Color.white;

            GUI.color = new Color(0.03f, 0.01f, 0.06f, 0.88f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);
            GUI.color = Color.white;

            float centerX = Screen.width * 0.5f;
            float topY = Screen.height * 0.16f;
            titleStyle.fontSize = 34;
            titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f, 1f);
            GUI.Label(new Rect(centerX - 300f, topY + 20f, 600f, 40f), "EXCHANGE", titleStyle);

            GUI.Label(new Rect(centerX - 180f, topY + 70f, 360f, 28f),
                "Coins " + GameData.Coins + "     Extra: " + GameData.ExtraLetters, subtitleStyle);

            float buttonW = 300f;
            float buttonH = 48f;
            float buttonX = centerX - buttonW * 0.5f;

            string sellLabel = "Sell letter  (+" + GameData.CoinsPerExtraLetter + " coins)";
            if (GUI.Button(new Rect(buttonX, topY + 118f, buttonW, buttonH), sellLabel, retryStyle))
                TrySellExtraLetter();

            string buyLabel = "Buy letter  (-" + GameData.CoinCostForLetter + " coins)";
            if (GUI.Button(new Rect(buttonX, topY + 178f, buttonW, buttonH), buyLabel, retryStyle))
                TryBuyLetter();

            if (GUI.Button(new Rect(buttonX, topY + 248f, buttonW, buttonH), "CLOSE", leaveStyle))
                CloseExchange();

            GUI.Label(new Rect(centerX - 280f, topY + 310f, 560f, 24f), "E / Esc — close", hintStyle);

            titleStyle.normal.textColor = new Color(0.86f, 0.16f, 0.14f, 1f);
            GUI.color = previousColor;
            GUI.backgroundColor = previousBackground;
        }

        void TrySellExtraLetter()
        {
            if (GameData.ExtraLetters <= 0)
                return;

            GameData.AddExtraLetter(-1);
            GameData.AddCoins(GameData.CoinsPerExtraLetter);
        }

        void TryBuyLetter()
        {
            if (LetterBag.Instance == null)
                return;
            if (LetterBag.Instance.PeekNeededLetter() == '\0')
                return;
            if (!GameData.SpendCoins(GameData.CoinCostForLetter))
                return;

            if (!LetterBag.Instance.TryBuyNeededLetter())
                GameData.AddCoins(GameData.CoinCostForLetter);
        }

        void DrawFinalRiddleScreen()
        {
            EnsureStyles();
            PrepareCyrillic();

            LetterBag bag = LetterBag.Instance;
            int collectedCount = bag != null ? bag.Count : 0;
            int coins = GameData.Coins;

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = Color.white;

            GUI.color = new Color(0.03f, 0.01f, 0.06f, 0.90f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);
            GUI.color = Color.white;

            float centerX = Screen.width * 0.5f;
            float topY = Screen.height * 0.14f;

            bool needLetters = collectedCount < LetterBag.TargetCount;
            bool needCoins = coins < finishRequiredCoins;
            if (needLetters || needCoins)
            {
                titleStyle.fontSize = 34;
                titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f, 1f);
                GUI.Label(new Rect(centerX - 360f, topY + 40f, 720f, 48f), "PORTAL IS LOCKED", titleStyle);

                string message = "";
                if (needLetters)
                    message += "Letters " + collectedCount + " / " + LetterBag.TargetCount + ". ";
                if (needCoins)
                    message += "Coins " + coins + " / " + finishRequiredCoins + ".";
                GUI.Label(new Rect(centerX - 360f, topY + 100f, 720f, 40f), message, riddleStyle);
                GUI.Label(new Rect(centerX - 360f, topY + 140f, 720f, 28f), "Trade extra letters for coins (E) or explore more.", hintStyle);

                if (GUI.Button(new Rect(centerX - 110f, topY + 190f, 220f, 48f), "GO BACK", retryStyle))
                {
                    showRiddleScreen = false;
                    Time.timeScale = 1f;
                    GoalFlag.PushPlayerAwayFromPortal(56f);
                }

                if (GUI.Button(new Rect(centerX - 110f, topY + 250f, 220f, 48f), "OPEN TRADE", leaveStyle))
                {
                    showRiddleScreen = false;
                    portalCheckPending = true;
                    OpenExchange();
                }

                titleStyle.normal.textColor = new Color(0.86f, 0.16f, 0.14f, 1f);
                GUI.color = previousColor;
                GUI.backgroundColor = previousBackground;
                return;
            }

            GUI.Label(new Rect(centerX - 360f, topY, 720f, 28f), "FINAL RIDDLE (LEVEL " + LevelProgress.CurrentLevel + ")", riddleTitleStyle);
            float riddleWidth = Mathf.Min(780f, Screen.width - 40f);
            GUI.Label(new Rect(centerX - riddleWidth * 0.5f, topY + 34f, riddleWidth, 56f), LetterBag.Riddle, riddleStyle);

            float slotSize = 62f;
            float gap = 10f;
            float answerTotalW = slotSize * 5f + gap * 4f;
            float answerStartX = centerX - answerTotalW * 0.5f;
            float answerY = topY + 112f;

            GUI.Label(new Rect(answerStartX, answerY - 26f, answerTotalW, 24f), "Answer (click a slot to remove letter)", hintStyle);

            for (int i = 0; i < 5; i++)
            {
                Rect rect = new Rect(answerStartX + i * (slotSize + gap), answerY, slotSize, slotSize);
                int bagIdx = answerBagIndices[i];
                GUI.backgroundColor = bagIdx >= 0
                    ? new Color(0.83f, 0.62f, 0.22f, 1f)
                    : new Color(0.16f, 0.10f, 0.22f, 1f);

                string caption = bagIdx >= 0 ? bag.Get(bagIdx).ToString() : "";
                if (GUI.Button(rect, caption, letterStyle) && bagIdx >= 0)
                    answerBagIndices[i] = -1;
            }

            float bagTotalW = slotSize * LetterBag.TargetCount + gap * (LetterBag.TargetCount - 1);
            float bagStartX = centerX - bagTotalW * 0.5f;
            float bagY = answerY + slotSize + 48f;

            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(bagStartX, bagY - 26f, bagTotalW, 24f), "Your " + LetterBag.TargetCount + " collected letters (click to place)", hintStyle);

            for (int b = 0; b < LetterBag.TargetCount; b++)
            {
                bool alreadyUsed = false;
                for (int s = 0; s < 5; s++)
                {
                    if (answerBagIndices[s] == b)
                    {
                        alreadyUsed = true;
                        break;
                    }
                }

                Rect rect = new Rect(bagStartX + b * (slotSize + gap), bagY, slotSize, slotSize);
                GUI.backgroundColor = alreadyUsed
                    ? new Color(0.10f, 0.08f, 0.14f, 0.45f)
                    : new Color(0.28f, 0.16f, 0.42f, 1f);

                string caption = alreadyUsed ? "" : bag.Get(b).ToString();
                if (GUI.Button(rect, caption, letterStyle) && !alreadyUsed)
                {
                    for (int s = 0; s < 5; s++)
                    {
                        if (answerBagIndices[s] == -1)
                        {
                            answerBagIndices[s] = b;
                            CheckRiddleAnswer();
                            break;
                        }
                    }
                }
            }

            GUI.backgroundColor = previousBackground;
            GUI.color = previousColor;
        }

        void CheckRiddleAnswer()
        {
            if (LetterBag.Instance == null)
                return;

            char[] chars = new char[5];
            for (int i = 0; i < 5; i++)
            {
                if (answerBagIndices[i] < 0)
                    return;
                chars[i] = LetterBag.Instance.Get(answerBagIndices[i]);
            }

            if (new string(chars) == LetterBag.Answer)
            {
                LetterBag.Instance.MarkSolved();
                showRiddleScreen = false;

                if (LevelProgress.CurrentLevel == 1 && GameData.Coins > finishRequiredCoins)
                {
                    showUpgradeShop = true;
                    Time.timeScale = 0f;
                }
                else
                {
                    showWin = true;
                }
            }
        }

        void DrawUpgradeShop()
        {
            EnsureStyles();

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = Color.white;

            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.9f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);
            GUI.color = Color.white;

            float centerX = Screen.width * 0.5f;
            float topY = Screen.height * 0.12f;
            titleStyle.fontSize = 32;
            titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f, 1f);
            GUI.Label(new Rect(centerX - 340f, topY + 40f, 680f, 40f), "UPGRADE SHOP", titleStyle);
            GUI.Label(new Rect(centerX - 180f, topY + 90f, 360f, 28f),
                "Coins " + GameData.Coins + "  (cost " + GameData.UpgradeShopCost + ")", subtitleStyle);

            float buttonW = 360f;
            float buttonH = 52f;
            float buttonX = centerX - buttonW * 0.5f;
            bool canBuy = GameData.Coins >= GameData.UpgradeShopCost;

            GUI.enabled = canBuy;
            if (GUI.Button(new Rect(buttonX, topY + 140f, buttonW, buttonH), "Max HP 1000 → 1500 + heal", retryStyle))
            {
                if (GameData.SpendCoins(GameData.UpgradeShopCost))
                {
                    GameData.ApplyUpgradeHealth();
                    FinishUpgradeAndContinue();
                }
            }

            if (GUI.Button(new Rect(buttonX, topY + 204f, buttonW, buttonH), "Attack x1.5", retryStyle))
            {
                if (GameData.SpendCoins(GameData.UpgradeShopCost))
                {
                    GameData.ApplyUpgradeAttack();
                    FinishUpgradeAndContinue();
                }
            }
            GUI.enabled = true;

            if (GUI.Button(new Rect(buttonX, topY + 280f, buttonW, buttonH), "Skip / Continue", leaveStyle))
                FinishUpgradeAndContinue();

            titleStyle.normal.textColor = new Color(0.86f, 0.16f, 0.14f, 1f);
            GUI.color = previousColor;
            GUI.backgroundColor = previousBackground;
        }

        void FinishUpgradeAndContinue()
        {
            showUpgradeShop = false;
            showWin = true;
            Time.timeScale = 0f;
        }

        void DrawPauseScreen()
        {
            EnsureStyles();

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = Color.white;

            GUI.color = new Color(0.03f, 0.01f, 0.06f, 0.82f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);

            float band = Screen.height * 0.18f;
            GUI.color = new Color(0.28f, 0.14f, 0.44f, 0.38f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, band), pixel);
            GUI.DrawTexture(new Rect(0f, Screen.height - band, Screen.width, band), pixel);
            GUI.color = Color.white;

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.44f;

            titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.075f), 30, 58);
            titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f, 1f);
            subtitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.03f), 14, 20);

            float lineWidth = Mathf.Min(460f, Screen.width * 0.5f);
            float titleWidth = Mathf.Min(720f, Screen.width - 48f);
            DrawRule(centerX - lineWidth * 0.5f, centerY - 78f, lineWidth, new Color(0.83f, 0.66f, 0.32f, 1f));
            GUI.Label(new Rect(centerX - titleWidth * 0.5f, centerY - 70f, titleWidth, 64f), "PAUSED", titleStyle);
            GUI.Label(new Rect(centerX - titleWidth * 0.5f, centerY + 2f, titleWidth, 32f), "Game is paused", subtitleStyle);
            DrawRule(centerX - lineWidth * 0.5f, centerY + 44f, lineWidth, new Color(0.83f, 0.66f, 0.32f, 1f));

            float buttonWidth = 156f;
            float buttonHeight = 48f;
            float buttonY = centerY + 70f;
            float gap = 16f;
            float totalWidth = buttonWidth * 3f + gap * 2f;
            float startX = centerX - totalWidth * 0.5f;

            if (GUI.Button(new Rect(startX, buttonY, buttonWidth, buttonHeight), "RESUME", retryStyle))
                TogglePause();

            if (GUI.Button(new Rect(startX + buttonWidth + gap, buttonY, buttonWidth, buttonHeight), "RESTART", leaveStyle))
                RestartLevel();

            if (GUI.Button(new Rect(startX + (buttonWidth + gap) * 2f, buttonY, buttonWidth, buttonHeight), "LEAVE", leaveStyle))
                QuitOrEndGame();

            GUI.Label(new Rect(centerX - 280f, buttonY + 60f, 560f, 24f), "Esc / P — resume game", hintStyle);

            titleStyle.normal.textColor = new Color(0.86f, 0.16f, 0.14f, 1f);
            GUI.color = previousColor;
            GUI.backgroundColor = previousBackground;
        }

        void DrawDeathScreen()
        {
            EnsureStyles();

            float fade = Mathf.Clamp01((Time.unscaledTime - deathShownAt) / 0.45f);
            fade = fade * fade * (3f - 2f * fade);

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.backgroundColor = Color.white;

            GUI.color = new Color(0.02f, 0.0f, 0.03f, 0.82f * fade);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);

            float band = Screen.height * 0.22f;
            GUI.color = new Color(0.45f, 0.02f, 0.05f, 0.45f * fade);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, band), pixel);
            GUI.DrawTexture(new Rect(0f, Screen.height - band, Screen.width, band), pixel);

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.46f;
            float scale = Mathf.Lerp(1.06f, 1f, fade);
            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(centerX, centerY));
            GUI.color = new Color(1f, 1f, 1f, fade);

            titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.085f), 32, 64);
            subtitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.03f), 14, 20);

            bool hasCheckpoint = CheckpointManager.Instance != null && CheckpointManager.Instance.HasCheckpoint;
            string subtitle = hasCheckpoint ? "Return to the last lit torch." : "No torch lit — the level will reset.";

            float lineWidth = Mathf.Min(460f, Screen.width * 0.5f);
            float titleWidth = Mathf.Min(720f, Screen.width - 48f);
            DrawRule(centerX - lineWidth * 0.5f, centerY - 86f, lineWidth, new Color(0.72f, 0.18f, 0.16f, fade));
            GUI.Label(new Rect(centerX - titleWidth * 0.5f, centerY - 78f, titleWidth, 72f), "YOU DIED", titleStyle);
            GUI.Label(new Rect(centerX - titleWidth * 0.5f, centerY - 4f, titleWidth, 32f), subtitle, subtitleStyle);
            DrawRule(centerX - lineWidth * 0.5f, centerY + 40f, lineWidth, new Color(0.83f, 0.66f, 0.32f, fade));

            float buttonWidth = 168f;
            float buttonHeight = 48f;
            float buttonY = centerY + 68f;
            float gap = 18f;

            if (GUI.Button(new Rect(centerX - buttonWidth - gap * 0.5f, buttonY, buttonWidth, buttonHeight), "RETRY", retryStyle))
                ContinueGame();

            if (GUI.Button(new Rect(centerX + gap * 0.5f, buttonY, buttonWidth, buttonHeight), "LEAVE", leaveStyle))
                QuitOrEndGame();

            GUI.Label(new Rect(centerX - 280f, buttonY + 64f, 560f, 24f), "Enter — try again          Esc — leave", hintStyle);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
            GUI.backgroundColor = previousBackground;
        }

        void DrawWinScreen()
        {
            EnsureStyles();
            PrepareCyrillic();

            bool hasNextLevel = LevelProgress.CurrentLevel < 3;
            string primaryButtonText = hasNextLevel ? "NEXT LEVEL" : "PLAY AGAIN";
            string hintText = hasNextLevel
                ? "Enter — next level          Esc — leave"
                : "Enter — play again          Esc — leave";

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = Color.white;

            GUI.color = new Color(0.02f, 0.03f, 0.02f, 0.84f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);

            float band = Screen.height * 0.2f;
            GUI.color = new Color(0.55f, 0.38f, 0.08f, 0.35f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, band), pixel);
            GUI.DrawTexture(new Rect(0f, Screen.height - band, Screen.width, band), pixel);
            GUI.color = Color.white;

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.44f;
            titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.07f), 28, 54);
            titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f, 1f);
            subtitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.032f), 16, 22);

            float lineWidth = Mathf.Min(520f, Screen.width * 0.55f);
            float titleWidth = Mathf.Min(760f, Screen.width - 40f);
            DrawRule(centerX - lineWidth * 0.5f, centerY - 78f, lineWidth, new Color(0.83f, 0.66f, 0.32f, 1f));
            GUI.Label(new Rect(centerX - titleWidth * 0.5f, centerY - 70f, titleWidth, 64f), "LEVEL " + LevelProgress.CurrentLevel + " COMPLETED", titleStyle);
            GUI.Label(new Rect(centerX - titleWidth * 0.5f, centerY + 2f, titleWidth, 36f), "Answer " + LetterBag.Answer + "   Coins " + GameData.Coins, subtitleStyle);
            DrawRule(centerX - lineWidth * 0.5f, centerY + 48f, lineWidth, new Color(0.83f, 0.66f, 0.32f, 1f));

            float buttonWidth = 190f;
            float buttonHeight = 48f;
            float buttonY = centerY + 74f;
            float gap = 18f;
            GUI.backgroundColor = Color.white;
            if (GUI.Button(new Rect(centerX - buttonWidth - gap * 0.5f, buttonY, buttonWidth, buttonHeight), primaryButtonText, retryStyle))
            {
                if (hasNextLevel)
                    StartNextLevel();
                else
                    RestartLevel();
            }
            if (GUI.Button(new Rect(centerX + gap * 0.5f, buttonY, buttonWidth, buttonHeight), "LEAVE", leaveStyle))
                QuitOrEndGame();

            GUI.Label(new Rect(centerX - 280f, buttonY + 60f, 560f, 24f), hintText, hintStyle);

            titleStyle.normal.textColor = new Color(0.86f, 0.16f, 0.14f, 1f);
            GUI.color = previousColor;
            GUI.backgroundColor = previousBackground;
        }

        void EnsureStyles()
        {
            if (pixel == null)
            {
                pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
                pixel.hideFlags = HideFlags.HideAndDontSave;
                pixel.wrapMode = TextureWrapMode.Clamp;
            }

            if (stylesReady)
                return;

            uiFont = GameFont.Get();

            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.font = uiFont;
            titleStyle.fontSize = 48;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.normal.textColor = new Color(0.86f, 0.16f, 0.14f, 1f);

            subtitleStyle = new GUIStyle(GUI.skin.label);
            subtitleStyle.font = uiFont;
            subtitleStyle.fontSize = 18;
            subtitleStyle.alignment = TextAnchor.MiddleCenter;
            subtitleStyle.normal.textColor = new Color(0.86f, 0.78f, 0.66f, 1f);

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.font = uiFont;
            hintStyle.fontSize = 13;
            hintStyle.alignment = TextAnchor.MiddleCenter;
            hintStyle.normal.textColor = new Color(0.62f, 0.58f, 0.54f, 1f);

            hudLabelStyle = new GUIStyle(GUI.skin.label);
            hudLabelStyle.font = uiFont;
            hudLabelStyle.fontSize = 15;
            hudLabelStyle.fontStyle = FontStyle.Bold;
            hudLabelStyle.alignment = TextAnchor.UpperLeft;
            hudLabelStyle.normal.textColor = new Color(0.96f, 0.92f, 0.82f, 1f);
            hudLabelStyle.richText = false;

            hudButtonBg = Solid(new Color(20f / 255f, 15f / 255f, 35f / 255f, 0.65f));
            hudButtonHover = Solid(new Color(40f / 255f, 28f / 255f, 60f / 255f, 0.8f));
            hudButtonStyle = new GUIStyle(GUI.skin.button);
            hudButtonStyle.font = uiFont;
            hudButtonStyle.fontSize = 12;
            hudButtonStyle.fontStyle = FontStyle.Bold;
            hudButtonStyle.alignment = TextAnchor.MiddleCenter;
            hudButtonStyle.normal.background = hudButtonBg;
            hudButtonStyle.hover.background = hudButtonHover;
            hudButtonStyle.active.background = hudButtonHover;
            hudButtonStyle.normal.textColor = new Color(0.96f, 0.90f, 0.72f, 1f);
            hudButtonStyle.hover.textColor = Color.white;
            hudButtonStyle.active.textColor = Color.white;

            retryStyle = MakeButtonStyle(new Color(20f / 255f, 15f / 255f, 35f / 255f, 0.85f), new Color(0.35f, 0.22f, 0.45f, 0.95f));
            leaveStyle = MakeButtonStyle(new Color(0.12f, 0.10f, 0.16f, 0.85f), new Color(0.25f, 0.22f, 0.30f, 0.95f));
            if (uiFont != null)
            {
                retryStyle.font = uiFont;
                leaveStyle.font = uiFont;
            }

            riddleTitleStyle = new GUIStyle(GUI.skin.label);
            riddleTitleStyle.font = uiFont;
            riddleTitleStyle.fontSize = 16;
            riddleTitleStyle.fontStyle = FontStyle.Bold;
            riddleTitleStyle.alignment = TextAnchor.MiddleCenter;
            riddleTitleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.4f, 1f);

            riddleStyle = new GUIStyle(GUI.skin.label);
            riddleStyle.font = uiFont;
            riddleStyle.fontSize = 20;
            riddleStyle.wordWrap = true;
            riddleStyle.alignment = TextAnchor.MiddleCenter;
            riddleStyle.normal.textColor = new Color(0.96f, 0.93f, 0.86f, 1f);

            letterStyle = new GUIStyle(GUI.skin.button);
            letterStyle.font = uiFont;
            letterStyle.fontSize = 28;
            letterStyle.fontStyle = FontStyle.Bold;
            letterStyle.alignment = TextAnchor.MiddleCenter;
            letterStyle.normal.background = Solid(Color.white);
            letterStyle.hover.background = Solid(Color.white);
            letterStyle.active.background = Solid(Color.white);
            letterStyle.normal.textColor = new Color(1f, 0.9f, 0.45f, 1f);
            letterStyle.hover.textColor = Color.white;
            letterStyle.active.textColor = Color.white;

            stylesReady = true;
        }

        void PrepareCyrillic()
        {
            if (uiFont == null)
                return;

            string alphabet = "qwertyuiopasdfghjklzxcvbnmQWERTYUIOPASDFGHJKLZXCVBNMĄĘÓŚĆęóąćś —.,!?0123456789/";
            uiFont.RequestCharactersInTexture(alphabet, 64, FontStyle.Bold);
            uiFont.RequestCharactersInTexture(alphabet, 28, FontStyle.Bold);
            uiFont.RequestCharactersInTexture(alphabet, 20, FontStyle.Normal);
            uiFont.RequestCharactersInTexture(alphabet, 16, FontStyle.Bold);
        }

        GUIStyle MakeButtonStyle(Color normal, Color hover)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.fontSize = 16;
            style.fontStyle = FontStyle.Bold;
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.background = Solid(normal);
            style.hover.background = Solid(hover);
            style.active.background = Solid(hover);
            style.normal.textColor = new Color(0.96f, 0.93f, 0.88f, 1f);
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            return style;
        }

        Texture2D Solid(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        void DrawRule(float x, float y, float width, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, width, 2f), pixel);
            GUI.color = previous;
        }

        void ContinueGame()
        {
            showContinuePrompt = false;
            isPaused = false;
            showRiddleScreen = false;
            showExchange = false;
            Time.timeScale = 1f;

            if (playerComponent == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    playerComponent = player.GetComponent<Player>();
            }

            if (playerComponent != null)
                playerComponent.OnDied();
            else if (playerHealth != null)
                playerHealth.RestoreFull();

            BindPlayer();
        }

        void StartNextLevel()
        {
            isPaused = false;
            showRiddleScreen = false;
            showWin = false;
            showUpgradeShop = false;
            for (int i = 0; i < answerBagIndices.Length; i++)
                answerBagIndices[i] = -1;
            Time.timeScale = 1f;

            int nextLevel = Mathf.Min(3, LevelProgress.CurrentLevel + 1);
            GameData.ExtraLetters = 0;
            LevelProgress.CurrentLevel = nextLevel;
            LevelLayout.Completed = false;
            GameData.PersistProgress(nextLevel);

            string sceneName = SceneManager.GetActiveScene().name;

            if (sceneName == "Level1" || nextLevel == 2)
            {
                QueueSceneLoad("Arena");
                return;
            }

            if (ArenaBootstrap.Instance != null)
            {
                if (LetterBag.Instance != null)
                    LetterBag.Instance.ResetBag();
                ArenaBootstrap.Instance.RestartArena();
                return;
            }

            QueueSceneLoad("Arena");
        }

        void RestartLevel()
        {
            LevelLayout.Completed = false;
            isPaused = false;
            showRiddleScreen = false;
            showWin = false;
            showUpgradeShop = false;
            for (int i = 0; i < answerBagIndices.Length; i++)
                answerBagIndices[i] = -1;
            Time.timeScale = 1f;

            GameData.ResetLevelCollectibles();
            if (LetterBag.Instance != null)
                LetterBag.Instance.ResetBag();

            string sceneName = SceneManager.GetActiveScene().name;
            if (ArenaBootstrap.Instance != null)
            {
                ArenaBootstrap.Instance.RestartArena();
                return;
            }

            QueueSceneLoad("Arena");
        }

        void QuitOrEndGame()
        {
            showContinuePrompt = false;
            isPaused = false;
            showRiddleScreen = false;
            showExchange = false;
            showUpgradeShop = false;
            Time.timeScale = 1f;
            GameData.PersistProgress(LevelProgress.CurrentLevel);
            QueueSceneLoad("MainMenu");
        }

        void QueueSceneLoad(string sceneName)
        {
            pendingSceneLoad = sceneName;
        }
    }
}
