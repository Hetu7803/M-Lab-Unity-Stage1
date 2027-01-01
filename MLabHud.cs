using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MLab
{
    public sealed class MLabHud : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color(
            0.035f,
            0.055f,
            0.055f,
            1f
        );
        private static readonly Color PanelColor = new Color(
            0.07f,
            0.10f,
            0.10f,
            0.96f
        );
        private static readonly Color AccentColor = new Color(
            0.76f,
            0.94f,
            0.41f,
            1f
        );
        private static readonly Color SecondaryTextColor = new Color(
            0.72f,
            0.79f,
            0.76f,
            1f
        );

        private MLabGameManager _game;
        private MLabPlayerController _player;
        private MLabWeaponController _weapon;
        private MLabProfile _profile;
        private Canvas _canvas;
        private Text _timerText;
        private Text _hitsText;
        private Text _accuracyText;
        private Text _ammoText;
        private Text _statusText;
        private Text _weaponText;
        private Text _gyroButtonText;
        private Button _gyroButton;
        private Text _scopeButtonText;
        private Text _hitMarkerText;
        private GameObject _scopeOverlay;
        private GameObject _pauseOverlay;
        private GameObject _settingsOverlay;
        private GameObject _resultsOverlay;
        private Coroutine _hitMarkerRoutine;
        private Coroutine _saveRoutine;
        private bool _settingsOpenedFromPause;
        private string _profileLoadError;

        public void Initialize(
            MLabGameManager game,
            MLabPlayerController player,
            MLabWeaponController weapon,
            MLabProfile profile,
            string profileLoadError
        )
        {
            _game = game;
            _player = player;
            _weapon = weapon;
            _profile = profile;
            _profileLoadError = profileLoadError;

            CreateCanvas();
            CreateLookSurface();
            CreateTopHud();
            CreateReticle();
            CreateScopeOverlay();
            CreateMovementAndWeaponControls();
            CreatePauseOverlay();
            CreateSettingsOverlay();
            CreateResultsOverlay();
            ApplyScopeSettings();
            Refresh();

            if (!string.IsNullOrEmpty(_profileLoadError))
            {
                SetStatus(_profileLoadError);
            }
            else
            {
                SetStatus("DRAG TO AIM  ·  TARGETS SPAWN THROUGHOUT THE RANGE");
            }
        }

        private void Update()
        {
            if (_timerText == null || _game == null)
            {
                return;
            }

            var seconds = Mathf.CeilToInt(_game.RemainingTime);
            _timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        public void Refresh()
        {
            if (_game == null || _hitsText == null)
            {
                return;
            }

            _hitsText.text = $"HITS  {_game.Hits}  /  SHOTS  {_game.Shots}";
            _accuracyText.text = $"ACCURACY  {_game.Accuracy:0}%";
            _ammoText.text = _weapon.IsReloading
                ? "RELOADING"
                : $"{_weapon.MagazineAmmo} / {_weapon.ReserveAmmo}";
            _weaponText.text = _weapon.CurrentWeaponName;
            _gyroButtonText.text = _player.GyroEnabled
                ? "GYRO ON"
                : "GYRO OFF";
            if (_scopeButtonText != null)
            {
                _scopeButtonText.text = _player.ViewCamera.fieldOfView
                    < 71.9f
                    ? "SCOPE ON"
                    : "SCOPE";
            }
            _gyroButton.GetComponent<Image>().color = _player.GyroEnabled
                ? new Color(0.30f, 0.41f, 0.21f, 0.97f)
                : PanelColor;

            if (_statusText != null)
            {
                _statusText.color = _statusText.text.StartsWith("ERROR")
                    ? new Color(1f, 0.58f, 0.43f)
                    : SecondaryTextColor;
            }
        }

        public void SetStatus(string status)
        {
            if (_statusText != null)
            {
                _statusText.text = status;
                _statusText.color = status.StartsWith("ERROR")
                    ? new Color(1f, 0.58f, 0.43f)
                    : SecondaryTextColor;
            }
        }

        public void PlayMuzzleFlash()
        {
            _weapon.ShowMuzzleFlash();
        }

        public void ShowScopeOverlay(bool visible)
        {
            if (_scopeOverlay != null)
            {
                _scopeOverlay.SetActive(visible);
            }
        }

        public void ShowHitMarker(bool headshot)
        {
            if (_hitMarkerText == null)
            {
                return;
            }

            _hitMarkerText.text = headshot ? "HEADSHOT" : "HIT";
            _hitMarkerText.color = headshot
                ? new Color(1f, 0.78f, 0.27f)
                : new Color(0.52f, 1f, 0.62f);
            _hitMarkerText.gameObject.SetActive(true);
            if (_hitMarkerRoutine != null)
            {
                StopCoroutine(_hitMarkerRoutine);
            }
            _hitMarkerRoutine = StartCoroutine(HideHitMarker());
        }

        public void ShowPauseOverlay(bool visible)
        {
            if (_pauseOverlay != null)
            {
                _pauseOverlay.SetActive(visible);
            }
        }

        public void ShowResultsOverlay()
        {
            if (_resultsOverlay == null)
            {
                return;
            }

            var result = _resultsOverlay.transform.Find("Panel/ResultSummary")
                ?.GetComponent<Text>();
            if (result != null)
            {
                var hitShotStats =
                    $"HITS  {_game.Hits}  /  SHOTS  {_game.Shots}";
                var accuracyStats = $"ACCURACY  {_game.Accuracy:0}%";
                result.text =
                    $"{_game.CurrentDrill.ToString().ToUpperInvariant()} DRILL\n"
                    + $"{hitShotStats}  ·  {accuracyStats}\n"
                    + $"HEADSHOTS  {_game.Headshots}  ·  "
                    + $"{_game.ElapsedSeconds} SECONDS PRACTICED";
            }

            _resultsOverlay.SetActive(true);
        }

        private void CreateCanvas()
        {
            var canvasObject = new GameObject(
                "MLab Mobile HUD",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            scaler.referencePixelsPerUnit = 100f;
        }

        private void CreateLookSurface()
        {
            var lookObject = CreateImage(
                _canvas.transform,
                "Touch look surface",
                new Color(0f, 0f, 0f, 0f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero
            );
            lookObject.GetComponent<Image>().raycastTarget = true;
            lookObject.AddComponent<MLabLookSurface>().Initialize(_player);
        }

        private void CreateTopHud()
        {
            CreateText(
                _canvas.transform,
                "M LAB",
                42,
                AccentColor,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(37f, -28f),
                new Vector2(360f, 52f),
                TextAnchor.MiddleLeft,
                FontStyle.Bold
            );
            CreateText(
                _canvas.transform,
                "FIRST-PERSON TRAINING RANGE  ·  v0.2.0",
                18,
                SecondaryTextColor,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(39f, -72f),
                new Vector2(500f, 30f),
                TextAnchor.MiddleLeft,
                FontStyle.Bold
            );

            _timerText = CreateText(
                _canvas.transform,
                "01:00",
                37,
                Color.white,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-38f, -35f),
                new Vector2(150f, 48f),
                TextAnchor.MiddleRight,
                FontStyle.Bold
            );
            CreateButton(
                _canvas.transform,
                "Pause",
                "Ⅱ",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-62f, -93f),
                new Vector2(70f, 58f),
                TogglePause
            );
            CreateButton(
                _canvas.transform,
                "Settings",
                "⚙",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-150f, -93f),
                new Vector2(70f, 58f),
                () => OpenSettings(false)
            );

            _hitsText = CreateText(
                _canvas.transform,
                "HITS  0  /  SHOTS  0",
                19,
                Color.white,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(-285f, -77f),
                new Vector2(370f, 36f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
            _accuracyText = CreateText(
                _canvas.transform,
                "ACCURACY  0%",
                19,
                AccentColor,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(115f, -77f),
                new Vector2(290f, 36f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );

            var modeLabels = new[]
            {
                ("FLICK", MLabDrill.Flick),
                ("TRACKING", MLabDrill.Tracking),
                ("RECOIL", MLabDrill.Recoil)
            };
            for (var index = 0; index < modeLabels.Length; index++)
            {
                var mode = modeLabels[index].Item2;
                CreateButton(
                    _canvas.transform,
                    $"{mode} drill",
                    modeLabels[index].Item1,
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2((index - 1) * 170f, -137f),
                    new Vector2(156f, 48f),
                    () => StartDrill(mode)
                );
            }

            _statusText = CreateText(
                _canvas.transform,
                string.Empty,
                18,
                SecondaryTextColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -344f),
                new Vector2(720f, 36f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
        }

        private void CreateReticle()
        {
            var center = new RectTransform[]
            {
                CreateImage(
                    _canvas.transform,
                    "Reticle left",
                    AccentColor,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(-16f, 0f),
                    new Vector2(12f, 2f)
                ).GetComponent<RectTransform>(),
                CreateImage(
                    _canvas.transform,
                    "Reticle right",
                    AccentColor,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(16f, 0f),
                    new Vector2(12f, 2f)
                ).GetComponent<RectTransform>(),
                CreateImage(
                    _canvas.transform,
                    "Reticle top",
                    AccentColor,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 16f),
                    new Vector2(2f, 12f)
                ).GetComponent<RectTransform>(),
                CreateImage(
                    _canvas.transform,
                    "Reticle bottom",
                    AccentColor,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -16f),
                    new Vector2(2f, 12f)
                ).GetComponent<RectTransform>()
            };

            for (var index = 0; index < center.Length; index++)
            {
                center[index].GetComponent<Image>().raycastTarget = false;
                center[index].SetAsLastSibling();
            }

            var dot = CreateImage(
                _canvas.transform,
                "Reticle center",
                Color.white,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(4f, 4f)
            );
            dot.GetComponent<Image>().raycastTarget = false;
            dot.GetComponent<RectTransform>().SetAsLastSibling();
            _hitMarkerText = CreateText(
                _canvas.transform,
                string.Empty,
                22,
                Color.white,
                new Vector2(0.5f, 0.43f),
                new Vector2(0.5f, 0.43f),
                new Vector2(0f, 48f),
                new Vector2(200f, 36f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
            _hitMarkerText.gameObject.SetActive(false);
        }

        private void CreateScopeOverlay()
        {
            const int textureWidth = 512;
            const int textureHeight = 288;
            var texture = new Texture2D(
                textureWidth,
                textureHeight,
                TextureFormat.RGBA32,
                false
            );
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[textureWidth * textureHeight];
            var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            for (var y = 0; y < textureHeight; y++)
            {
                for (var x = 0; x < textureWidth; x++)
                {
                    var dx = ((x + 0.5f) / textureWidth - 0.5f) * aspect;
                    var dy = (y + 0.5f) / textureHeight - 0.5f;
                    var radius = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = radius < 0.35f
                        ? 0f
                        : radius < 0.36f
                            ? 0.95f
                            : 0.88f;
                    pixels[y * textureWidth + x] = new Color(0f, 0f, 0f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();

            _scopeOverlay = CreateImage(
                _canvas.transform,
                "Scope lens overlay",
                Color.white,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero
            );
            var image = _scopeOverlay.GetComponent<Image>();
            image.sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, textureWidth, textureHeight),
                new Vector2(0.5f, 0.5f)
            );
            image.raycastTarget = false;
            _scopeOverlay.transform.SetAsFirstSibling();
            _scopeOverlay.SetActive(false);
        }

        private void CreateMovementAndWeaponControls()
        {
            var joystick = CreateImage(
                _canvas.transform,
                "Movement joystick",
                new Color(0.06f, 0.09f, 0.09f, 0.84f),
                Vector2.zero,
                Vector2.zero,
                new Vector2(150f, 150f),
                new Vector2(176f, 176f)
            );
            joystick.GetComponent<Image>().sprite = GetCircleSprite();
            joystick.GetComponent<Image>().type = Image.Type.Simple;
            joystick.GetComponent<Image>().raycastTarget = true;
            var joystickHandle = CreateImage(
                joystick.transform,
                "Joystick handle",
                AccentColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(68f, 68f)
            );
            joystickHandle.GetComponent<Image>().sprite = GetCircleSprite();
            joystickHandle.GetComponent<Image>().raycastTarget = false;
            joystick.AddComponent<MLabJoystick>().Initialize(
                _player,
                joystickHandle.GetComponent<RectTransform>()
            );

            CreateText(
                _canvas.transform,
                "MOVE",
                15,
                SecondaryTextColor,
                Vector2.zero,
                Vector2.zero,
                new Vector2(150f, 38f),
                new Vector2(120f, 24f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );

            CreateButton(
                _canvas.transform,
                "Reload",
                "↻\nRELOAD",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-320f, 120f),
                new Vector2(100f, 82f),
                _weapon.StartReload
            );

            _gyroButton = CreateButton(
                _canvas.transform,
                "Toggle gyro",
                "GYRO",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-320f, 335f),
                new Vector2(100f, 78f),
                ToggleGyro
            );
            _gyroButtonText = _gyroButton.GetComponentInChildren<Text>();

            var scopeButton = CreateButton(
                _canvas.transform,
                "Scope",
                "SCOPE",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-195f, 335f),
                new Vector2(100f, 78f),
                ToggleScope
            );
            _scopeButtonText = scopeButton.GetComponentInChildren<Text>();

            var fireButton = CreateButton(
                _canvas.transform,
                "Hold to fire",
                "FIRE",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-145f, 145f),
                new Vector2(152f, 152f),
                null
            );
            fireButton.gameObject.AddComponent<MLabFireTrigger>().Initialize(
                _weapon
            );
            fireButton.GetComponent<Image>().color = new Color(
                0.67f,
                0.84f,
                0.34f,
                0.95f
            );
            var fireColors = fireButton.colors;
            fireColors.normalColor = new Color(0.67f, 0.84f, 0.34f, 0.95f);
            fireColors.highlightedColor = new Color(
                0.76f,
                0.94f,
                0.41f,
                0.98f
            );
            fireColors.pressedColor = new Color(0.50f, 0.68f, 0.25f, 1f);
            fireColors.selectedColor = fireColors.normalColor;
            fireButton.colors = fireColors;
            fireButton.GetComponentInChildren<Text>().color = BackgroundColor;

            _weaponText = CreateText(
                _canvas.transform,
                "AR-7",
                20,
                AccentColor,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 116f),
                new Vector2(340f, 32f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
            _ammoText = CreateText(
                _canvas.transform,
                "30 / 120",
                24,
                Color.white,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-352f, 53f),
                new Vector2(170f, 32f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );

            var weaponButtons = new[]
            {
                ("AR-7", 0),
                ("SM-4", 1),
                ("MR-2", 2)
            };
            for (var index = 0; index < weaponButtons.Length; index++)
            {
                var weaponIndex = weaponButtons[index].Item2;
                CreateButton(
                    _canvas.transform,
                    $"Select {weaponButtons[index].Item1}",
                    weaponButtons[index].Item1,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2((index - 1) * 145f, 54f),
                    new Vector2(132f, 42f),
                    () => _weapon.SelectWeapon(weaponIndex)
                );
            }
        }

        private void CreatePauseOverlay()
        {
            _pauseOverlay = CreateOverlay("Pause overlay");
            var panel = CreateImage(
                _pauseOverlay.transform,
                "Panel",
                PanelColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(860f, 650f)
            );
            AddPanelTitle(panel.transform, "PRACTICE PAUSED");
            CreateText(
                panel.transform,
                "Your timer is paused. Take a breath, adjust your controls, or resume.",
                22,
                SecondaryTextColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 104f),
                new Vector2(720f, 95f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal
            );
            CreateButton(
                panel.transform,
                "Resume training",
                "RESUME TRAINING",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 5f),
                new Vector2(600f, 90f),
                ResumeTraining
            );
            CreateButton(
                panel.transform,
                "Pause settings",
                "AIM & GYRO SETTINGS",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -112f),
                new Vector2(600f, 80f),
                () => OpenSettings(true)
            );
            CreateButton(
                panel.transform,
                "Finish training",
                "SAVE RESULTS & FINISH",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -222f),
                new Vector2(600f, 80f),
                _game.FinishSession
            );
            _pauseOverlay.SetActive(false);
        }

        private void CreateSettingsOverlay()
        {
            _settingsOverlay = CreateOverlay("Settings overlay");
            var panel = CreateImage(
                _settingsOverlay.transform,
                "Settings panel",
                PanelColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(1500f, 970f)
            );
            CreateText(
                panel.transform,
                "AIM & GYRO",
                36,
                AccentColor,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -45f),
                new Vector2(780f, 58f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
            CreateText(
                panel.transform,
                "Saved on this device · drag up to aim up, right to aim right",
                17,
                SecondaryTextColor,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -96f),
                new Vector2(850f, 40f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal
            );

            AddSensitivitySlider(
                panel.transform,
                "CAMERA SENSITIVITY",
                _profile.settings.cameraSensitivity,
                0.15f,
                1.8f,
                300f,
                value => _profile.settings.cameraSensitivity = value
            );
            AddSensitivitySlider(
                panel.transform,
                "AIM-DOWN-SIGHT SENSITIVITY",
                _profile.settings.adsSensitivity,
                0.1f,
                1.3f,
                185f,
                value => _profile.settings.adsSensitivity = value
            );
            AddSensitivitySlider(
                panel.transform,
                "GYROSCOPE SENSITIVITY",
                _profile.settings.gyroSensitivity,
                0.2f,
                2.5f,
                70f,
                value => _profile.settings.gyroSensitivity = value
            );
            AddSensitivitySlider(
                panel.transform,
                "SCOPE MAGNIFICATION",
                _profile.settings.scopeMagnification,
                1.25f,
                3.0f,
                -45f,
                UpdateScopeMagnification
            );

            AddToggleButton(
                panel.transform,
                "Invert touch horizontal",
                new Vector2(-208f, -135f),
                () => _profile.settings.invertTouchX,
                value => _profile.settings.invertTouchX = value
            );
            AddToggleButton(
                panel.transform,
                "Invert touch vertical",
                new Vector2(208f, -135f),
                () => _profile.settings.invertTouchY,
                value => _profile.settings.invertTouchY = value
            );
            AddToggleButton(
                panel.transform,
                "Invert gyro horizontal",
                new Vector2(-208f, -225f),
                () => _profile.settings.invertGyroX,
                value => _profile.settings.invertGyroX = value
            );
            AddToggleButton(
                panel.transform,
                "Invert gyro vertical",
                new Vector2(208f, -225f),
                () => _profile.settings.invertGyroY,
                value => _profile.settings.invertGyroY = value
            );

            CreateButton(
                panel.transform,
                "Calibrate gyro",
                "CALIBRATE GYROSCOPE  ·  HOLD STILL",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -310f),
                new Vector2(770f, 70f),
                StartGyroscopeCalibration
            );
            CreateButton(
                panel.transform,
                "Save and return",
                "SAVE & RETURN TO TRAINING",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -440f),
                new Vector2(770f, 70f),
                CloseSettings
            );
            CreateText(
                panel.transform,
                _profileLoadError ?? "Settings and results are stored locally on this phone.",
                15,
                SecondaryTextColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -370f),
                new Vector2(820f, 38f),
                TextAnchor.MiddleCenter,
                FontStyle.Normal
            );

            _settingsOverlay.SetActive(false);
        }

        private void AddSensitivitySlider(
            Transform parent,
            string label,
            float initialValue,
            float minValue,
            float maxValue,
            float topY,
            System.Action<float> applyValue
        )
        {
            var labelText = CreateText(
                parent,
                label,
                19,
                Color.white,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-140f, topY),
                new Vector2(650f, 38f),
                TextAnchor.MiddleLeft,
                FontStyle.Bold
            );
            var valueText = CreateText(
                parent,
                $"{initialValue:0.00}×",
                19,
                AccentColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(390f, topY),
                new Vector2(140f, 38f),
                TextAnchor.MiddleRight,
                FontStyle.Bold
            );

            var sliderObject = CreateImage(
                parent,
                $"{label} slider",
                new Color(0.12f, 0.16f, 0.15f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, topY - 43f),
                new Vector2(770f, 23f)
            );
            var slider = sliderObject.AddComponent<Slider>();
            slider.minValue = minValue;
            slider.maxValue = maxValue;
            slider.wholeNumbers = false;
            slider.value = initialValue;
            slider.targetGraphic = sliderObject.GetComponent<Image>();

            var fillArea = CreateImage(
                sliderObject.transform,
                "Fill area",
                AccentColor,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 4f),
                new Vector2(0f, -8f)
            );
            fillArea.GetComponent<RectTransform>().offsetMin = new Vector2(
                4f,
                4f
            );
            fillArea.GetComponent<RectTransform>().offsetMax = new Vector2(
                -4f,
                -4f
            );
            slider.fillRect = fillArea.GetComponent<RectTransform>();

            var handleArea = new GameObject(
                "Handle slide area",
                typeof(RectTransform)
            );
            handleArea.transform.SetParent(sliderObject.transform, false);
            var handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(14f, 0f);
            handleAreaRect.offsetMax = new Vector2(-14f, 0f);
            var handle = CreateImage(
                handleArea.transform,
                "Handle",
                Color.white,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(32f, 32f)
            );
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.onValueChanged.AddListener(value =>
            {
                applyValue(value);
                valueText.text = $"{value:0.00}×";
                labelText.color = Color.white;
                ApplyScopeSettings();
                RequestProfileSave();
            });
        }

        private void AddToggleButton(
            Transform parent,
            string label,
            Vector2 position,
            System.Func<bool> getValue,
            System.Action<bool> setValue
        )
        {
            Button button = null;
            button = CreateButton(
                parent,
                label,
                $"{label}: {(getValue() ? "ON" : "OFF")}",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                position,
                new Vector2(415f, 72f),
                () =>
                {
                    setValue(!getValue());
                    button.GetComponentInChildren<Text>().text =
                        $"{label}: {(getValue() ? "ON" : "OFF")}";
                    RequestProfileSave();
                }
            );
        }

        private void CreateResultsOverlay()
        {
            _resultsOverlay = CreateOverlay("Results overlay");
            var panel = CreateImage(
                _resultsOverlay.transform,
                "Panel",
                PanelColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(850f, 580f)
            );
            AddPanelTitle(panel.transform, "DRILL COMPLETE");
            var summary = CreateText(
                panel.transform,
                "Your session results are saved on this device.",
                24,
                SecondaryTextColor,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 73f),
                new Vector2(740f, 130f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
            summary.gameObject.name = "ResultSummary";
            CreateButton(
                panel.transform,
                "Run another drill",
                "TRAIN AGAIN",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -92f),
                new Vector2(600f, 90f),
                () =>
                {
                    _resultsOverlay.SetActive(false);
                    _game.StartSession(_game.CurrentDrill);
                }
            );
            _resultsOverlay.SetActive(false);
        }

        private GameObject CreateOverlay(string objectName)
        {
            return CreateImage(
                _canvas.transform,
                objectName,
                new Color(0.015f, 0.025f, 0.025f, 0.88f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero
            );
        }

        private GameObject CreateImage(
            Transform parent,
            string objectName,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size
        )
        {
            var imageObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );
            imageObject.transform.SetParent(parent, false);
            var rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(
                (anchorMin.x + anchorMax.x) * 0.5f,
                (anchorMin.y + anchorMax.y) * 0.5f
            );
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a > 0f;
            image.sprite = GetBuiltinSprite();
            return imageObject;
        }

        private Text CreateText(
            Transform parent,
            string content,
            int fontSize,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size,
            TextAnchor alignment,
            FontStyle fontStyle
        )
        {
            var textObject = new GameObject(
                "Text",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text)
            );
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(
                (anchorMin.x + anchorMax.x) * 0.5f,
                (anchorMin.y + anchorMax.y) * 0.5f
            );
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var text = textObject.GetComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(10, fontSize - 4);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(
            Transform parent,
            string objectName,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 position,
            Vector2 size,
            UnityEngine.Events.UnityAction onClick
        )
        {
            var buttonObject = CreateImage(
                parent,
                objectName,
                PanelColor,
                anchorMin,
                anchorMax,
                position,
                size
            );
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = PanelColor,
                highlightedColor = new Color(0.17f, 0.24f, 0.19f, 1f),
                pressedColor = new Color(0.38f, 0.52f, 0.25f, 1f),
                selectedColor = PanelColor,
                disabledColor = new Color(0.15f, 0.18f, 0.16f, 0.55f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            var text = CreateText(
                buttonObject.transform,
                label,
                Mathf.RoundToInt(Mathf.Min(22f, size.y * 0.26f)),
                Color.white,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
            text.resizeTextForBestFit = true;
            return button;
        }

        private void AddPanelTitle(Transform parent, string title)
        {
            CreateText(
                parent,
                title,
                33,
                AccentColor,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -72f),
                new Vector2(720f, 60f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );
        }

        private void TogglePause()
        {
            _game.TogglePause();
        }

        private void ResumeTraining()
        {
            _game.SetPausedForSettings(false);
            _pauseOverlay.SetActive(false);
        }

        private void OpenSettings(bool openedFromPause)
        {
            _settingsOpenedFromPause = openedFromPause;
            _game.SetPausedForSettings(true);
            _pauseOverlay.SetActive(false);
            _settingsOverlay.SetActive(true);
        }

        private void CloseSettings()
        {
            _settingsOverlay.SetActive(false);
            _game.SaveProfile();
            if (_settingsOpenedFromPause)
            {
                _game.SetPausedForSettings(true);
                _pauseOverlay.SetActive(true);
            }
            else
            {
                _game.SetPausedForSettings(false);
            }
        }

        private void ToggleGyro()
        {
            _player.SetGyroEnabled(!_player.GyroEnabled);
            RequestProfileSave();
            SetStatus(
                _player.GyroEnabled
                    ? "GYRO AIM ENABLED  ·  RIGHT TURN LOOKS RIGHT"
                    : "GYRO AIM DISABLED  ·  DRAG TO AIM"
            );
            Refresh();
        }

        private void ToggleScope()
        {
            var isAimingDownSights = _player.ViewCamera.fieldOfView >= 71.9f;
            _weapon.SetAimingDownSights(isAimingDownSights);
            Refresh();
            SetStatus(
                isAimingDownSights
                    ? $"SCOPE ON  ·  {_profile.settings.scopeMagnification:0.0}×"
                    : "SCOPE OFF  ·  FULL FIELD OF VIEW"
            );
        }

        private void ApplyScopeSettings()
        {
            if (_player == null)
            {
                return;
            }

            _player.ApplyScopeMagnification(
                Mathf.Clamp(_profile.settings.scopeMagnification, 1.25f, 3f)
            );
        }

        private void UpdateScopeMagnification(float value)
        {
            _profile.settings.scopeMagnification = value;
        }

        private void StartDrill(MLabDrill drill)
        {
            if (_settingsOverlay.activeSelf)
            {
                return;
            }

            if (_resultsOverlay.activeSelf)
            {
                _resultsOverlay.SetActive(false);
            }

            _game.StartSession(drill);
        }

        private void StartGyroscopeCalibration()
        {
            if (!_player.GyroSupported)
            {
                SetStatus("ERROR  ·  THIS DEVICE HAS NO AVAILABLE GYROSCOPE");
                return;
            }

            if (_player.IsCalibrating)
            {
                SetStatus("GYROSCOPE CALIBRATION IS ALREADY RUNNING");
                return;
            }

            StartCoroutine(
                _player.CalibrateGyroscope(status =>
                {
                    SetStatus(status);
                    Refresh();
                    if (_profile.settings.gyroCalibrated)
                    {
                        RequestProfileSave();
                    }
                })
            );
        }

        private void RequestProfileSave()
        {
            if (_saveRoutine != null)
            {
                StopCoroutine(_saveRoutine);
            }

            _saveRoutine = StartCoroutine(SaveAfterSliderDrag());
        }

        private IEnumerator SaveAfterSliderDrag()
        {
            yield return new WaitForSecondsRealtime(0.55f);
            if (_game.SaveProfile())
            {
                SetStatus("SETTINGS SAVED ON THIS DEVICE");
            }
            _saveRoutine = null;
        }

        private IEnumerator HideHitMarker()
        {
            yield return new WaitForSecondsRealtime(0.35f);
            if (_hitMarkerText != null)
            {
                _hitMarkerText.gameObject.SetActive(false);
            }
            _hitMarkerRoutine = null;
        }

        private static Sprite GetBuiltinSprite()
        {
            return Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        }

        private static Sprite _circleSprite;

        private static Sprite GetCircleSprite()
        {
            if (_circleSprite != null)
            {
                return _circleSprite;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) / size * 2f - 1f;
                    var dy = (y + 0.5f) / size * 2f - 1f;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = 1f - Mathf.SmoothStep(0.94f, 1f, distance);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            _circleSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f)
            );
            return _circleSprite;
        }
    }

    public sealed class MLabLookSurface : MonoBehaviour, IDragHandler
    {
        private MLabPlayerController _player;

        public void Initialize(MLabPlayerController player)
        {
            _player = player;
        }

        public void OnDrag(PointerEventData eventData)
        {
            _player.ApplyTouchLook(eventData.delta);
        }
    }

    public sealed class MLabJoystick : MonoBehaviour,
        IPointerDownHandler,
        IDragHandler,
        IPointerUpHandler,
        IEndDragHandler
    {
        private MLabPlayerController _player;
        private RectTransform _handle;
        private RectTransform _area;
        private Canvas _canvas;

        public void Initialize(
            MLabPlayerController player,
            RectTransform handle
        )
        {
            _player = player;
            _handle = handle;
            _area = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateMovement(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateMovement(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetMovement();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            ResetMovement();
        }

        private void UpdateMovement(PointerEventData eventData)
        {
            if (
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _area,
                    eventData.position,
                    _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                        ? null
                        : _canvas.worldCamera,
                    out var localPoint
                )
            )
            {
                var radius = _area.rect.width * 0.39f;
                var movement = Vector2.ClampMagnitude(
                    localPoint / Mathf.Max(1f, radius),
                    1f
                );
                _handle.anchoredPosition = movement * radius * 0.65f;
                _player.SetMovement(movement);
            }
        }

        private void ResetMovement()
        {
            if (_handle != null)
            {
                _handle.anchoredPosition = Vector2.zero;
            }
            _player?.SetMovement(Vector2.zero);
        }
    }

    public sealed class MLabFireTrigger : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerExitHandler
    {
        private MLabWeaponController _weapon;

        public void Initialize(MLabWeaponController weapon)
        {
            _weapon = weapon;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _weapon.BeginFiring();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _weapon.StopFiring();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _weapon.StopFiring();
        }

        private void OnDisable()
        {
            _weapon?.StopFiring();
        }
    }
}
