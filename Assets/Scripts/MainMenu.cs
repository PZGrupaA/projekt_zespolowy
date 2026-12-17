using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaliczenie
{
    public class MainMenu : MonoBehaviour
    {
        Texture2D pixel;
        GUIStyle titleStyle;
        GUIStyle buttonStyle;
        GUIStyle disabledStyle;
        GUIStyle hintStyle;
        bool stylesReady;
        bool hasSave;
        Canvas legacyCanvas;

        void Awake()
        {
            Time.timeScale = 1f;
            hasSave = GameData.TryLoadSave();

            if (legacyCanvas != null)
                legacyCanvas.gameObject.SetActive(false);
        }

        void OnGUI()
        {
            EnsureStyles();

            Color previous = GUI.color;
            GUI.color = new Color(0.07f, 0.05f, 0.12f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), pixel);

            float band = Screen.height * 0.16f;
            GUI.color = new Color(0.35f, 0.16f, 0.42f, 0.4f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, band), pixel);
            GUI.DrawTexture(new Rect(0f, Screen.height - band, Screen.width, band), pixel);
            GUI.color = Color.white;

            float centerX = Screen.width * 0.5f;
            float topY = Screen.height * 0.22f;

            titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.08f), 36, 64);
            GUI.Label(new Rect(centerX - 320f, topY, 640f, 70f), "LETTER QUEST", titleStyle);
            GUI.Label(new Rect(centerX - 280f, topY + 70f, 560f, 28f), "Collect letters. Light the torches. Escape.", hintStyle);

            float buttonW = 260f;
            float buttonH = 52f;
            float buttonX = centerX - buttonW * 0.5f;

            if (GUI.Button(new Rect(buttonX, topY + 140f, buttonW, buttonH), "START", buttonStyle))
                StartGame();

            GUI.enabled = hasSave;
            if (GUI.Button(new Rect(buttonX, topY + 210f, buttonW, buttonH), "CONTINUE", hasSave ? buttonStyle : disabledStyle))
                ContinueGame();
            GUI.enabled = true;

            if (GUI.Button(new Rect(buttonX, topY + 280f, buttonW, buttonH), "QUIT", buttonStyle))
                QuitGame();

            GUI.color = previous;
        }

        public void StartGame()
        {
            Time.timeScale = 1f;
            GameData.ResetForNewGame();
            LevelProgress.ResetToFirstLevel();
            SceneManager.LoadScene("Arena");
        }

        public void ContinueGame()
        {
            if (!GameData.TryLoadSave())
                return;

            Time.timeScale = 1f;
            LevelProgress.CurrentLevel = GameData.LastLevel;
            GameData.ApplySavedStatsToRuntime();
            SceneManager.LoadScene("Arena");
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void EnsureStyles()
        {
            if (pixel == null)
            {
                pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
                pixel.hideFlags = HideFlags.HideAndDontSave;
            }

            if (stylesReady)
                return;

            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f, 1f);

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.alignment = TextAnchor.MiddleCenter;
            hintStyle.fontSize = 16;
            hintStyle.normal.textColor = new Color(0.78f, 0.72f, 0.64f, 1f);

            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = 18;
            buttonStyle.fontStyle = FontStyle.Bold;
            buttonStyle.alignment = TextAnchor.MiddleCenter;
            buttonStyle.normal.background = Solid(new Color(0.62f, 0.14f, 0.13f, 1f));
            buttonStyle.hover.background = Solid(new Color(0.82f, 0.22f, 0.16f, 1f));
            buttonStyle.active.background = Solid(new Color(0.82f, 0.22f, 0.16f, 1f));
            buttonStyle.normal.textColor = new Color(0.96f, 0.93f, 0.88f, 1f);

            disabledStyle = new GUIStyle(buttonStyle);
            disabledStyle.normal.background = Solid(new Color(0.2f, 0.18f, 0.22f, 1f));
            disabledStyle.normal.textColor = new Color(0.45f, 0.42f, 0.4f, 1f);

            Font font = GameFont.Get();
            if (font != null)
            {
                titleStyle.font = font;
                hintStyle.font = font;
                buttonStyle.font = font;
                disabledStyle.font = font;
            }

            buttonStyle.normal.background = Solid(new Color(20f / 255f, 15f / 255f, 35f / 255f, 0.75f));
            buttonStyle.hover.background = Solid(new Color(0.35f, 0.22f, 0.45f, 0.9f));
            buttonStyle.active.background = Solid(new Color(0.35f, 0.22f, 0.45f, 0.9f));

            stylesReady = true;
        }

        Texture2D Solid(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }
    }
}
