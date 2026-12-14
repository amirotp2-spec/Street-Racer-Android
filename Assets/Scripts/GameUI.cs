using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreetRacer
{
    /// <summary>Runtime-built, resolution-scaled UI. Buttons are real Unity UI interactions, not decorative labels.</summary>
    public sealed class GameUI : MonoBehaviour
    {
        private StreetRacerBootstrap owner;
        private Canvas canvas;
        private GameObject mainPanel;
        private GameObject settingsPanel;
        private GameObject raceHud;
        private GameObject pausePanel;
        private GameObject resultsPanel;
        private Text titleText;
        private Text currencyText;
        private Text modeText;
        private Text trackText;
        private Text vehicleText;
        private Text vehicleStatsText;
        private Text vehicleActionText;
        private Text upgradeText;
        private Text upgradeActionText;
        private Text toastText;
        private Text settingsLanguageText;
        private Text settingsTiltText;
        private Text settingsSensitivityText;
        private Text settingsVolumeText;
        private Text settingsMusicText;
        private Text settingsSfxText;
        private Text settingsLightingText;
        private Text settingsRainText;
        private Text speedText;
        private Text timerText;
        private Text lapText;
        private Text positionText;
        private Text countdownText;
        private Text resultTitleText;
        private Text resultDetailsText;
        private Text resultRewardText;
        private Coroutine toastRoutine;
        private Font uiFont;
        private readonly Dictionary<Text, string> rawLabels = new Dictionary<Text, string>();
        private readonly Dictionary<Text, TextAnchor> labelAlignments = new Dictionary<Text, TextAnchor>();

        private static readonly Color Ink = new Color(0.035f, 0.055f, 0.09f, 0.93f);
        private static readonly Color Panel = new Color(0.055f, 0.085f, 0.13f, 0.93f);
        private static readonly Color Cyan = new Color(0.09f, 0.84f, 0.97f, 1f);
        private static readonly Color Amber = new Color(1f, 0.58f, 0.12f, 1f);
        private static readonly Color White = new Color(0.93f, 0.97f, 1f, 1f);
        private static readonly Color Muted = new Color(0.63f, 0.73f, 0.82f, 1f);

        public void Initialize(StreetRacerBootstrap bootstrap)
        {
            owner = bootstrap;
            uiFont = Resources.Load<Font>("NotoSansArabic-Regular");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            EnsureEventSystem();
            BuildCanvas();
            BuildMainPanel();
            BuildSettingsPanel();
            BuildRaceHud();
            BuildPausePanel();
            BuildResultsPanel();
            RefreshMain();
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            GameObject eventSystem = new GameObject("UI Event System");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.45f;
            gameObject.AddComponent<GraphicRaycaster>();
        }

        private void BuildMainPanel()
        {
            mainPanel = CreatePanel("Main Menu", transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.018f, 0.035f, 0.065f, 0.62f));

            titleText = CreateText("Title", mainPanel.transform, "STREET RACER", 58, Cyan,
                new Vector2(0.045f, 0.83f), new Vector2(0.51f, 0.97f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);
            CreateText("Subtitle", mainPanel.transform, "NIGHT RUNS  /  OWN THE CITY", 18, Muted,
                new Vector2(0.05f, 0.78f), new Vector2(0.50f, 0.84f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);
            currencyText = CreateText("Credits", mainPanel.transform, "CREDITS  5,000", 22, Amber,
                new Vector2(0.70f, 0.86f), new Vector2(0.96f, 0.95f), Vector2.zero, Vector2.zero, TextAnchor.MiddleRight, FontStyle.Bold);

            CreatePanel("Garage Selector Card", mainPanel.transform, new Vector2(0.045f, 0.12f), new Vector2(0.57f, 0.74f),
                Vector2.zero, Vector2.zero, Panel);
            CreateText("Garage Header", mainPanel.transform, "GARAGE / EVENT SELECT", 16, Cyan,
                new Vector2(0.065f, 0.68f), new Vector2(0.52f, 0.73f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);

            CreateButton("Track Previous", mainPanel.transform, "‹", new Vector2(0.065f, 0.56f), new Vector2(0.115f, 0.66f), Cyan, delegate { owner.CycleTrack(-1); });
            trackText = CreateText("Track Name", mainPanel.transform, "NEON CITY", 24, White,
                new Vector2(0.125f, 0.56f), new Vector2(0.48f, 0.66f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Track Next", mainPanel.transform, "›", new Vector2(0.49f, 0.56f), new Vector2(0.54f, 0.66f), Cyan, delegate { owner.CycleTrack(1); });

            CreateButton("Mode Previous", mainPanel.transform, "‹", new Vector2(0.065f, 0.43f), new Vector2(0.115f, 0.53f), Amber, delegate { owner.CycleMode(-1); });
            modeText = CreateText("Mode Name", mainPanel.transform, "QUICK RACE", 22, White,
                new Vector2(0.125f, 0.43f), new Vector2(0.48f, 0.53f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Mode Next", mainPanel.transform, "›", new Vector2(0.49f, 0.43f), new Vector2(0.54f, 0.53f), Amber, delegate { owner.CycleMode(1); });

            CreateButton("Vehicle Previous", mainPanel.transform, "‹", new Vector2(0.065f, 0.30f), new Vector2(0.115f, 0.40f), Cyan, delegate { owner.CycleVehicle(-1); });
            vehicleText = CreateText("Vehicle Name", mainPanel.transform, "METRO GT", 22, White,
                new Vector2(0.125f, 0.30f), new Vector2(0.48f, 0.40f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Vehicle Next", mainPanel.transform, "›", new Vector2(0.49f, 0.30f), new Vector2(0.54f, 0.40f), Cyan, delegate { owner.CycleVehicle(1); });
            vehicleStatsText = CreateText("Vehicle Stats", mainPanel.transform, "TOP SPEED 188  /  GRIP 30", 15, Muted,
                new Vector2(0.07f, 0.245f), new Vector2(0.54f, 0.30f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Normal);
            vehicleActionText = CreateButton("Select or Unlock", mainPanel.transform, "SELECT VEHICLE", new Vector2(0.07f, 0.14f), new Vector2(0.30f, 0.23f), Cyan, delegate { owner.SelectOrUnlockVehicle(); }).GetComponentInChildren<Text>();
            CreateButton("Upgrade Previous", mainPanel.transform, "‹", new Vector2(0.32f, 0.14f), new Vector2(0.365f, 0.23f), Amber, delegate { owner.CycleUpgrade(-1); });
            upgradeText = CreateText("Upgrade Name", mainPanel.transform, "ENGINE  /  LEVEL 0", 15, White,
                new Vector2(0.37f, 0.14f), new Vector2(0.52f, 0.23f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Upgrade Next", mainPanel.transform, "›", new Vector2(0.525f, 0.14f), new Vector2(0.565f, 0.23f), Amber, delegate { owner.CycleUpgrade(1); });
            upgradeActionText = CreateButton("Install Upgrade", mainPanel.transform, "INSTALL UPGRADE", new Vector2(0.07f, 0.045f), new Vector2(0.30f, 0.12f), Amber, delegate { owner.BuyUpgrade(); }).GetComponentInChildren<Text>();

            CreateText("Preview Caption", mainPanel.transform, "YOUR NEXT RUN STARTS HERE", 17, Muted,
                new Vector2(0.61f, 0.55f), new Vector2(0.94f, 0.62f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Settings", mainPanel.transform, "SETTINGS", new Vector2(0.80f, 0.74f), new Vector2(0.96f, 0.82f), new Color(0.16f, 0.26f, 0.35f, 0.98f), delegate { owner.ToggleSettings(); });
            CreateButton("Start Race", mainPanel.transform, "START RACE", new Vector2(0.67f, 0.12f), new Vector2(0.96f, 0.25f), Cyan, delegate { owner.StartSelectedRace(); });
            toastText = CreateText("Toast", mainPanel.transform, string.Empty, 18, Amber,
                new Vector2(0.57f, 0.32f), new Vector2(0.97f, 0.45f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private void BuildSettingsPanel()
        {
            settingsPanel = CreatePanel("Settings Panel", transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.012f, 0.025f, 0.05f, 0.96f));
            CreateText("Settings Title", settingsPanel.transform, "SETTINGS", 50, Cyan,
                new Vector2(0.12f, 0.82f), new Vector2(0.88f, 0.96f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);

            settingsLanguageText = CreateButton("Language", settingsPanel.transform, "LANGUAGE: ENGLISH", new Vector2(0.25f, 0.71f), new Vector2(0.75f, 0.79f), Panel, delegate { owner.ToggleLanguage(); }).GetComponentInChildren<Text>();
            settingsTiltText = CreateButton("Tilt", settingsPanel.transform, "TILT STEERING: OFF", new Vector2(0.25f, 0.61f), new Vector2(0.75f, 0.69f), Panel, delegate { owner.ToggleTilt(); }).GetComponentInChildren<Text>();
            settingsSensitivityText = CreateText("Sensitivity", settingsPanel.transform, "SENSITIVITY 1.0", 20, White,
                new Vector2(0.37f, 0.51f), new Vector2(0.63f, 0.59f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Sensitivity Down", settingsPanel.transform, "−", new Vector2(0.25f, 0.51f), new Vector2(0.34f, 0.59f), Cyan, delegate { owner.AdjustSensitivity(-0.1f); });
            CreateButton("Sensitivity Up", settingsPanel.transform, "+", new Vector2(0.66f, 0.51f), new Vector2(0.75f, 0.59f), Cyan, delegate { owner.AdjustSensitivity(0.1f); });
            settingsVolumeText = CreateText("Master Volume", settingsPanel.transform, "MASTER VOLUME 100%", 20, White,
                new Vector2(0.37f, 0.41f), new Vector2(0.63f, 0.49f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Volume Down", settingsPanel.transform, "−", new Vector2(0.25f, 0.41f), new Vector2(0.34f, 0.49f), Cyan, delegate { owner.AdjustVolume(-0.1f); });
            CreateButton("Volume Up", settingsPanel.transform, "+", new Vector2(0.66f, 0.41f), new Vector2(0.75f, 0.49f), Cyan, delegate { owner.AdjustVolume(0.1f); });
            settingsMusicText = CreateText("Music Volume", settingsPanel.transform, "MUSIC VOLUME 80%", 20, White,
                new Vector2(0.37f, 0.31f), new Vector2(0.63f, 0.39f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Music Down", settingsPanel.transform, "−", new Vector2(0.25f, 0.31f), new Vector2(0.34f, 0.39f), Cyan, delegate { owner.AdjustMusicVolume(-0.1f); });
            CreateButton("Music Up", settingsPanel.transform, "+", new Vector2(0.66f, 0.31f), new Vector2(0.75f, 0.39f), Cyan, delegate { owner.AdjustMusicVolume(0.1f); });
            settingsSfxText = CreateText("Effects Volume", settingsPanel.transform, "SFX VOLUME 100%", 20, White,
                new Vector2(0.37f, 0.21f), new Vector2(0.63f, 0.29f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Effects Down", settingsPanel.transform, "−", new Vector2(0.25f, 0.21f), new Vector2(0.34f, 0.29f), Cyan, delegate { owner.AdjustSfxVolume(-0.1f); });
            CreateButton("Effects Up", settingsPanel.transform, "+", new Vector2(0.66f, 0.21f), new Vector2(0.75f, 0.29f), Cyan, delegate { owner.AdjustSfxVolume(0.1f); });
            settingsLightingText = CreateButton("Lighting", settingsPanel.transform, "LIGHTING: NIGHT", new Vector2(0.20f, 0.09f), new Vector2(0.45f, 0.17f), Panel, delegate { owner.ToggleLighting(); }).GetComponentInChildren<Text>();
            settingsRainText = CreateButton("Rain", settingsPanel.transform, "RAIN: ON", new Vector2(0.47f, 0.09f), new Vector2(0.70f, 0.17f), Panel, delegate { owner.ToggleRain(); }).GetComponentInChildren<Text>();
            CreateButton("Settings Back", settingsPanel.transform, "BACK", new Vector2(0.73f, 0.09f), new Vector2(0.90f, 0.17f), Amber, delegate { owner.ToggleSettings(); });
        }

        private void BuildRaceHud()
        {
            raceHud = CreatePanel("Race HUD", transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            CreatePanel("Race Top Bar", raceHud.transform, new Vector2(0f, 0.86f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, new Color(0.025f, 0.045f, 0.08f, 0.62f));
            speedText = CreateText("Speed", raceHud.transform, "000 KM/H", 32, Cyan,
                new Vector2(0.025f, 0.87f), new Vector2(0.20f, 0.98f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);
            timerText = CreateText("Timer", raceHud.transform, "00:00.00", 24, White,
                new Vector2(0.35f, 0.87f), new Vector2(0.53f, 0.98f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            lapText = CreateText("Lap", raceHud.transform, "LAP 1 / 2", 22, White,
                new Vector2(0.55f, 0.87f), new Vector2(0.70f, 0.98f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            positionText = CreateText("Position", raceHud.transform, "1 / 4", 24, Amber,
                new Vector2(0.73f, 0.87f), new Vector2(0.85f, 0.98f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Pause Race", raceHud.transform, "Ⅱ", new Vector2(0.89f, 0.87f), new Vector2(0.97f, 0.98f), Amber, delegate { owner.PauseRace(); });
            countdownText = CreateText("Countdown", raceHud.transform, string.Empty, 100, White,
                new Vector2(0.30f, 0.38f), new Vector2(0.70f, 0.65f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);

            CreateHoldButton(raceHud.transform, "STEER LEFT", "◀", RaceControl.Left, new Vector2(0.035f, 0.06f), new Vector2(0.14f, 0.22f), new Color(0.07f, 0.17f, 0.25f, 0.73f));
            CreateHoldButton(raceHud.transform, "STEER RIGHT", "▶", RaceControl.Right, new Vector2(0.15f, 0.06f), new Vector2(0.255f, 0.22f), new Color(0.07f, 0.17f, 0.25f, 0.73f));
            CreateHoldButton(raceHud.transform, "BRAKE", "BRAKE", RaceControl.Brake, new Vector2(0.70f, 0.06f), new Vector2(0.80f, 0.21f), new Color(0.65f, 0.12f, 0.08f, 0.75f));
            CreateHoldButton(raceHud.transform, "ACCELERATE", "GAS", RaceControl.Throttle, new Vector2(0.82f, 0.06f), new Vector2(0.96f, 0.24f), new Color(0.05f, 0.55f, 0.66f, 0.84f));
            CreateHoldButton(raceHud.transform, "DRIFT", "DRIFT", RaceControl.Drift, new Vector2(0.66f, 0.25f), new Vector2(0.77f, 0.37f), new Color(0.92f, 0.38f, 0.06f, 0.75f));
            CreateHoldButton(raceHud.transform, "NITRO", "N₂O", RaceControl.Nitro, new Vector2(0.82f, 0.27f), new Vector2(0.96f, 0.42f), new Color(0.13f, 0.55f, 0.93f, 0.86f));
        }

        private void BuildPausePanel()
        {
            pausePanel = CreatePanel("Pause Overlay", transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.025f, 0.05f, 0.84f));
            CreateText("Pause Header", pausePanel.transform, "RACE PAUSED", 48, Cyan,
                new Vector2(0.20f, 0.66f), new Vector2(0.80f, 0.83f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Resume", pausePanel.transform, "RESUME", new Vector2(0.30f, 0.50f), new Vector2(0.70f, 0.60f), Cyan, delegate { owner.ResumeRace(); });
            CreateButton("Restart", pausePanel.transform, "RESTART RACE", new Vector2(0.30f, 0.36f), new Vector2(0.70f, 0.46f), Amber, delegate { owner.RestartRace(); });
            CreateButton("Pause Main Menu", pausePanel.transform, "MAIN MENU", new Vector2(0.30f, 0.22f), new Vector2(0.70f, 0.32f), Panel, delegate { owner.ReturnToMenu(); });
        }

        private void BuildResultsPanel()
        {
            resultsPanel = CreatePanel("Results Overlay", transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.01f, 0.025f, 0.05f, 0.90f));
            resultTitleText = CreateText("Result Title", resultsPanel.transform, "RACE COMPLETE", 54, Cyan,
                new Vector2(0.16f, 0.68f), new Vector2(0.84f, 0.84f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            resultDetailsText = CreateText("Result Details", resultsPanel.transform, "1 / 4  •  00:00.00", 28, White,
                new Vector2(0.20f, 0.52f), new Vector2(0.80f, 0.67f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Normal);
            resultRewardText = CreateText("Result Reward", resultsPanel.transform, "+1,000 CREDITS", 26, Amber,
                new Vector2(0.20f, 0.41f), new Vector2(0.80f, 0.52f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            CreateButton("Results Main Menu", resultsPanel.transform, "GARAGE", new Vector2(0.23f, 0.23f), new Vector2(0.48f, 0.34f), Panel, delegate { owner.ReturnToMenu(); });
            CreateButton("Race Again", resultsPanel.transform, "RACE AGAIN", new Vector2(0.52f, 0.23f), new Vector2(0.77f, 0.34f), Cyan, delegate { owner.RestartRace(); });
        }

        private GameObject CreatePanel(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Image image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return panel;
        }

        private Text CreateText(string objectName, Transform parent, string value, int size, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, TextAnchor alignment, FontStyle style)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Text text = textObject.GetComponent<Text>();
            text.font = uiFont;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(10, size - 4);
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            rawLabels[text] = value;
            labelAlignments[text] = alignment;
            ApplyLabel(text, value);
            return text;
        }

        private void SetLabel(Text label, string value)
        {
            if (label == null) return;
            rawLabels[label] = value ?? string.Empty;
            ApplyLabel(label, value ?? string.Empty);
        }

        private void ApplyLabel(Text label, string value)
        {
            if (label == null) return;
            label.text = Localization.Present(value);
            TextAnchor alignment;
            if (!labelAlignments.TryGetValue(label, out alignment)) alignment = TextAnchor.MiddleCenter;
            if (Locale.IsPersian)
            {
                if (alignment == TextAnchor.MiddleLeft) alignment = TextAnchor.MiddleRight;
                else if (alignment == TextAnchor.UpperLeft) alignment = TextAnchor.UpperRight;
                else if (alignment == TextAnchor.LowerLeft) alignment = TextAnchor.LowerRight;
            }
            label.alignment = alignment;
        }

        private void ApplyAllLabels()
        {
            foreach (KeyValuePair<Text, string> pair in rawLabels)
                if (pair.Key != null) ApplyLabel(pair.Key, pair.Value);
        }

        private GameObject CreateButton(string objectName, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color color, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = buttonObject.GetComponent<Image>();
            image.color = color;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.17f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.22f);
            colors.selectedColor = Color.Lerp(color, Color.white, 0.11f);
            button.colors = colors;
            button.onClick.AddListener(delegate
            {
                if (owner != null) owner.PlayUi();
                if (action != null) action();
            });
            Text labelText = CreateText(objectName + " Label", buttonObject.transform, label, 18, White,
                Vector2.zero, Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -2f), TextAnchor.MiddleCenter, FontStyle.Bold);
            labelText.fontSize = 18;
            return buttonObject;
        }

        private void CreateHoldButton(Transform parent, string name, string label, RaceControl control,
            Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject button = CreateButton(name, parent, label, anchorMin, anchorMax, color, delegate { });
            HoldControlButton hold = button.AddComponent<HoldControlButton>();
            hold.Control = control;
        }

        public void RefreshMain()
        {
            if (owner == null || mainPanel == null) return;
            SetLabel(titleText, "STREET RACER");
            SetLabel(currencyText, (Locale.IsPersian ? "اعتبار  " : "CREDITS  ") + PlayerProfile.GetCurrency().ToString("N0"));
            SetLabel(modeText, ModeCatalog.DisplayName(owner.SelectedMode).ToUpperInvariant());
            SetLabel(trackText, TrackCatalog.Names[owner.SelectedTrack].ToUpperInvariant());
            SetLabel(vehicleText, VehicleCatalog.Names[owner.PreviewVehicle].ToUpperInvariant());
            if (vehicleStatsText != null)
            {
                int v = owner.PreviewVehicle;
                SetLabel(vehicleStatsText, (Locale.IsPersian ? "حداکثر سرعت " : "TOP SPEED ") + VehicleCatalog.BaseSpeedKph(v).ToString("0") +
                    "  /  " + (Locale.IsPersian ? "فرمان " : "STEERING ") + VehicleCatalog.BaseSteering(v).ToString("0") + "°");
            }
            if (vehicleActionText != null)
            {
                bool unlocked = PlayerProfile.IsUnlocked(owner.PreviewVehicle);
                SetLabel(vehicleActionText, unlocked
                    ? (Locale.IsPersian ? "انتخاب خودرو" : "SELECT VEHICLE")
                    : (Locale.IsPersian ? "باز کردن  " : "UNLOCK  ") + owner.GetSelectedVehicleUnlockCost().ToString("N0"));
            }
            if (upgradeText != null)
            {
                UpgradeType type = owner.SelectedUpgrade;
                SetLabel(upgradeText, UpgradeName(type) + "  /  " + (Locale.IsPersian ? "سطح " : "LVL ") + owner.GetSelectedUpgradeLevel());
            }
            if (upgradeActionText != null)
            {
                int cost = owner.GetSelectedUpgradeCost();
                SetLabel(upgradeActionText, cost < 0 ? (Locale.IsPersian ? "حداکثر سطح" : "MAX LEVEL") :
                    (Locale.IsPersian ? "نصب  " : "INSTALL  ") + cost.ToString("N0"));
            }

            SetLabel(settingsLanguageText, Locale.IsPersian ? "زبان: فارسی" : "LANGUAGE: ENGLISH");
            SetLabel(settingsTiltText, (Locale.IsPersian ? "فرمان حرکتی: " : "TILT STEERING: ") + (PlayerProfile.TiltControls ? (Locale.IsPersian ? "روشن" : "ON") : (Locale.IsPersian ? "خاموش" : "OFF")));
            SetLabel(settingsSensitivityText, (Locale.IsPersian ? "حساسیت " : "SENSITIVITY ") + PlayerProfile.ControlSensitivity.ToString("0.0"));
            SetLabel(settingsVolumeText, (Locale.IsPersian ? "صدای اصلی " : "MASTER VOLUME ") + Mathf.RoundToInt(PlayerProfile.MasterVolume * 100f) + "%");
            SetLabel(settingsMusicText, (Locale.IsPersian ? "موسیقی " : "MUSIC VOLUME ") + Mathf.RoundToInt(PlayerProfile.MusicVolume * 100f) + "%");
            SetLabel(settingsSfxText, (Locale.IsPersian ? "جلوه صوتی " : "SFX VOLUME ") + Mathf.RoundToInt(PlayerProfile.SfxVolume * 100f) + "%");
            SetLabel(settingsLightingText, owner.IsNightLighting ? (Locale.IsPersian ? "نورپردازی: شب" : "LIGHTING: NIGHT") : (Locale.IsPersian ? "نورپردازی: روز" : "LIGHTING: DAY"));
            SetLabel(settingsRainText, owner.IsRainEnabled ? (Locale.IsPersian ? "باران: روشن" : "RAIN: ON") : (Locale.IsPersian ? "باران: خاموش" : "RAIN: OFF"));
            ApplyAllLabels();
        }

        private string UpgradeName(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Turbo: return Locale.IsPersian ? "توربو" : "TURBO";
                case UpgradeType.Brakes: return Locale.IsPersian ? "ترمز" : "BRAKES";
                case UpgradeType.Tires: return Locale.IsPersian ? "لاستیک" : "TIRES";
                case UpgradeType.Handling: return Locale.IsPersian ? "فرمان‌پذیری" : "HANDLING";
                case UpgradeType.Nitro: return Locale.IsPersian ? "نیترو" : "NITRO";
                default: return Locale.IsPersian ? "موتور" : "ENGINE";
            }
        }

        public void ShowMain()
        {
            Time.timeScale = 1f;
            mainPanel.SetActive(true);
            settingsPanel.SetActive(false);
            raceHud.SetActive(false);
            pausePanel.SetActive(false);
            resultsPanel.SetActive(false);
            RefreshMain();
        }

        public void ShowSettings()
        {
            mainPanel.SetActive(false);
            settingsPanel.SetActive(true);
            raceHud.SetActive(false);
            pausePanel.SetActive(false);
            resultsPanel.SetActive(false);
            RefreshMain();
        }

        public void ShowRace()
        {
            mainPanel.SetActive(false);
            settingsPanel.SetActive(false);
            raceHud.SetActive(true);
            pausePanel.SetActive(false);
            resultsPanel.SetActive(false);
            SetLabel(countdownText, string.Empty);
        }

        public void SetCountdown(string value)
        {
            SetLabel(countdownText, value);
        }

        public void RefreshRace(float time, int lap, int totalLaps, int position, float speed)
        {
            SetLabel(speedText, Mathf.RoundToInt(speed).ToString("000") + " " + (Locale.IsPersian ? "کیلومتر بر ساعت" : "KM/H"));
            SetLabel(timerText, FormatTime(time));
            SetLabel(lapText, (Locale.IsPersian ? "دور " : "LAP ") + Mathf.Max(1, lap) + " / " + totalLaps);
            SetLabel(positionText, (Locale.IsPersian ? "رتبه " : "POS ") + position + " / " + (owner.Race != null ? owner.Race.RacerCount : 1));
        }

        private static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float remainder = seconds - minutes * 60f;
            return minutes.ToString("00") + ":" + remainder.ToString("00.00");
        }

        public void ShowPause()
        {
            raceHud.SetActive(true);
            pausePanel.SetActive(true);
            mainPanel.SetActive(false);
            settingsPanel.SetActive(false);
            resultsPanel.SetActive(false);
        }

        public void ShowResults(bool won, string details, int reward, float time, int position)
        {
            Time.timeScale = 1f;
            raceHud.SetActive(false);
            pausePanel.SetActive(false);
            mainPanel.SetActive(false);
            settingsPanel.SetActive(false);
            resultsPanel.SetActive(true);
            SetLabel(resultTitleText, won ? (Locale.IsPersian ? "پیروزی" : "VICTORY") : (Locale.IsPersian ? "پایان مسابقه" : "RACE COMPLETE"));
            resultTitleText.color = won ? Cyan : Amber;
            SetLabel(resultDetailsText, details);
            SetLabel(resultRewardText, "+" + reward.ToString("N0") + (Locale.IsPersian ? " اعتبار" : " CREDITS"));
        }

        public void ShowToast(string message)
        {
            if (toastText == null) return;
            SetLabel(toastText, message);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideToastAfterDelay());
        }

        private IEnumerator HideToastAfterDelay()
        {
            yield return new WaitForSecondsRealtime(2.4f);
            SetLabel(toastText, string.Empty);
            toastRoutine = null;
        }
    }
}
