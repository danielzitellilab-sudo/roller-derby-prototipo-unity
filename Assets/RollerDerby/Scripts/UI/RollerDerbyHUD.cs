using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace RollerDerby
{
    public class RollerDerbyHUD : MonoBehaviour
    {
        private PlayerInputRouter input;
        private Text statusText;
        private Text passesText;
        private Text matchTimeText;
        private Text messageText;
        private Text staminaLabel;
        private Image staminaFill;
        private Text playerTeamIdentityText;
        private Text opponentTeamIdentityText;
        private Image playerTeamColorSwatch;
        private Image opponentTeamColorSwatch;
        private float messageTimer;
        private Canvas canvas;
        private Font uiFont;
        private Sprite uiSquareSprite;
        private Sprite uiCircleSprite;
        private GameObject challengeOverlay;
        private GameObject matchResultOverlay;
        private Text challengePromptText;
        private Text challengeTimerText;
        private Image challengeTimeFill;
        private GestureChallengeSurface challengeSurface;
        private Action<bool> challengeCallback;
        private bool gestureChallengeActive;
        private float challengeRemaining;
        private float challengeDuration;
        private float previousTimeScale = 1f;
        private TeamManager teams;
        private TrackWorldLoop trackWorld;
        private RectTransform trackMapRoot;
        private readonly Dictionary<SkaterController, Image> trackMapMarkers = new Dictionary<SkaterController, Image>();
        // The HUD is a stateless projection of each skater's actual rendered Transform.
        // These are presentation radii only; marker positions never use inferred velocity,
        // jammer-relative coordinates, per-skater offsets, or predicted lap progress.
        private const float TrackMapCenterlineRadius = 80.5f;

        public bool IsGestureChallengeActive => gestureChallengeActive;

        public void Configure(PlayerInputRouter router, TeamManager teamManager = null,
            TrackWorldLoop trackWorldController = null)
        {
            input = router;
            teams = teamManager;
            trackWorld = trackWorldController;
            BuildUI();
            BuildTrackMap();
        }

        private void BuildUI()
        {
            if (canvas != null) return;
            EnsureEventSystem();
            GameObject canvasObject = new GameObject("Roller Derby HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiSquareSprite = CreateMaskSprite(false);
            uiCircleSprite = CreateMaskSprite(true);

            passesText = CreateText("AZUL 0   |   ROJO 0", new Vector2(0.19f, 0.95f), new Vector2(560f, 74f), 29, TextAnchor.MiddleLeft);
            matchTimeText = CreateText("01:00", new Vector2(0.50f, 0.95f), new Vector2(260f, 74f), 36, TextAnchor.MiddleCenter);
            statusText = CreateText("ROLLER DERBY", new Vector2(0.82f, 0.95f), new Vector2(560f, 70f), 23, TextAnchor.MiddleRight);
            messageText = CreateText("", new Vector2(0.50f, 0.84f), new Vector2(1050f, 82f), 32, TextAnchor.MiddleCenter);

            CreateJoystick();
            CreateHoldButton("ACELERAR", new Vector2(0.86f, 0.19f), new Vector2(190f, 126f), new Color(0.08f, 0.55f, 0.52f, 0.94f), value => input?.SetTouchAccelerate(value));
            CreateHoldButton("FRENAR", new Vector2(0.69f, 0.17f), new Vector2(170f, 112f), new Color(0.68f, 0.31f, 0.2f, 0.94f), value => input?.SetTouchBrake(value));
            CreateActionButton("TRANSFERIR A PIVOT", new Vector2(0.67f, 0.37f), new Vector2(250f, 86f), new Color(0.18f, 0.35f, 0.55f, 0.94f), () => input?.TransferJammer());
            CreateStaminaDisplay();
            CreateText("W/S o joystick: profundidad     SPACE: acelerar     SHIFT: frenar     TAB: transferir a la Pivot     Los gestos aparecen durante algunos choques",
                new Vector2(0.50f, 0.035f), new Vector2(1580f, 42f), 17, TextAnchor.MiddleCenter);
            CreateGestureChallengeOverlay();
        }

        /// <summary>
        /// Adds the actual team names and the on-track side color reference after the match
        /// rosters have been resolved. Blue/Red labels match the colors used by the skater sprites.
        /// </summary>
        public void SetTeamIdentity()
        {
            if (canvas == null || teams == null) return;

            RollerDerbyGameRuntime runtime = RollerDerbyGameRuntime.Instance;
            DerbyTeamData homeTeam = runtime != null && runtime.Save != null
                ? runtime.FindTeam(runtime.Save.homeTeamId) : null;
            DerbyTeamData opponentTeam = runtime != null && !string.IsNullOrEmpty(runtime.CurrentOpponentTeamId)
                ? runtime.FindTeam(runtime.CurrentOpponentTeamId) : null;

            string playerName = homeTeam != null && !string.IsNullOrWhiteSpace(homeTeam.name)
                ? homeTeam.name.ToUpperInvariant() : "TU EQUIPO";
            string opponentName = opponentTeam != null && !string.IsNullOrWhiteSpace(opponentTeam.name)
                ? opponentTeam.name.ToUpperInvariant() : "RIVAL";

            Color playerSideColor = GetSideColor(teams.PlayerTeam);
            Color opponentSideColor = GetSideColor(teams.OpponentTeam);
            string playerSideName = GetSideName(teams.PlayerTeam);
            string opponentSideName = GetSideName(teams.OpponentTeam);

            if (playerTeamColorSwatch == null)
            {
                playerTeamColorSwatch = CreateImage("Player Team Color Reference", new Vector2(0.035f, 0.89f),
                    new Vector2(22f, 22f), playerSideColor, null, true);
                playerTeamColorSwatch.raycastTarget = false;
            }
            else playerTeamColorSwatch.color = playerSideColor;

            if (opponentTeamColorSwatch == null)
            {
                opponentTeamColorSwatch = CreateImage("Opponent Team Color Reference", new Vector2(0.965f, 0.89f),
                    new Vector2(22f, 22f), opponentSideColor, null, true);
                opponentTeamColorSwatch.raycastTarget = false;
            }
            else opponentTeamColorSwatch.color = opponentSideColor;

            string playerLabel = playerName + " (" + playerSideName + ")";
            string opponentLabel = opponentName + " (" + opponentSideName + ")";
            if (playerTeamIdentityText == null)
            {
                playerTeamIdentityText = CreateText(playerLabel, new Vector2(0.195f, 0.89f),
                    new Vector2(560f, 34f), 22, TextAnchor.MiddleLeft);
                playerTeamIdentityText.fontStyle = FontStyle.Bold;
            }
            else playerTeamIdentityText.text = playerLabel;

            if (opponentTeamIdentityText == null)
            {
                opponentTeamIdentityText = CreateText(opponentLabel, new Vector2(0.805f, 0.89f),
                    new Vector2(560f, 34f), 22, TextAnchor.MiddleRight);
                opponentTeamIdentityText.fontStyle = FontStyle.Bold;
            }
            else opponentTeamIdentityText.text = opponentLabel;

            // Keep the existing status field useful without duplicating the home-team name.
            if (statusText != null) statusText.text = "PARTIDO EN CURSO";
        }

        private static string GetSideName(DerbyTeam team)
        {
            return team == DerbyTeam.Blue ? "AZUL" : "ROJO";
        }

        private static Color GetSideColor(DerbyTeam team)
        {
            return team == DerbyTeam.Blue
                ? new Color(0.12f, 0.72f, 0.90f, 1f)
                : new Color(0.94f, 0.31f, 0.29f, 1f);
        }

        private void BuildTrackMap()
        {
            if (trackMapRoot != null || canvas == null) return;

            GameObject root = new GameObject("Circular Track Map", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            trackMapRoot = root.GetComponent<RectTransform>();
            trackMapRoot.anchorMin = new Vector2(0.875f, 0.72f);
            trackMapRoot.anchorMax = new Vector2(0.875f, 0.72f);
            trackMapRoot.pivot = new Vector2(0.5f, 0.5f);
            trackMapRoot.anchoredPosition = Vector2.zero;
            float pixelsPerWorldUnit = TrackMapCenterlineRadius * (Mathf.PI * 2f) / trackWorld.LapLength;
            float radialTrackHalfWidth = trackWorld.LaneHalfWidth * pixelsPerWorldUnit;
            float outerDiameter = (TrackMapCenterlineRadius + radialTrackHalfWidth) * 2f;
            float innerDiameter = (TrackMapCenterlineRadius - radialTrackHalfWidth) * 2f;
            float backingDiameter = outerDiameter + 24f;
            trackMapRoot.sizeDelta = new Vector2(backingDiameter + 12f, backingDiameter + 12f);

            Image backing = CreateImage("Track Map Backing", new Vector2(0.5f, 0.5f), new Vector2(backingDiameter, backingDiameter), new Color(0.025f, 0.045f, 0.07f, 0.88f), trackMapRoot, true);
            backing.raycastTarget = false;
            Image outer = CreateImage("Track Map Outer Rail", new Vector2(0.5f, 0.5f), new Vector2(outerDiameter, outerDiameter), new Color(0.28f, 0.76f, 0.78f, 0.95f), trackMapRoot, true);
            outer.raycastTarget = false;
            Image inner = CreateImage("Track Map Inner Field", new Vector2(0.5f, 0.5f), new Vector2(innerDiameter, innerDiameter), new Color(0.035f, 0.065f, 0.09f, 1f), trackMapRoot, true);
            inner.raycastTarget = false;
            Image center = CreateImage("Track Map Center", new Vector2(0.5f, 0.5f), new Vector2(5f, 5f), new Color(0.65f, 0.76f, 0.82f, 0.7f), trackMapRoot, true);
            center.raycastTarget = false;
            Text caption = CreateText("PISTA", new Vector2(0.875f, 0.855f), new Vector2(220f, 28f), 17, TextAnchor.MiddleCenter);
            caption.fontStyle = FontStyle.Bold;
        }

        private void LateUpdate()
        {
            if (teams == null || trackWorld == null || trackMapRoot == null) return;
            IReadOnlyList<SkaterController> skaters = teams.AllSkaters;

            HashSet<SkaterController> alive = new HashSet<SkaterController>();
            for (int i = 0; i < skaters.Count; i++)
            {
                SkaterController skater = skaters[i];
                if (skater == null) continue;
                alive.Add(skater);

                // Direct source of truth: this skater's current rendered world-space position.
                // The same Transform drives the sprite and collider in the playable scene.
                // No speed integration, per-skater offset, or second position is maintained.
                Vector3 worldPosition = skater.transform.position;

                if (!trackMapMarkers.TryGetValue(skater, out Image marker) || marker == null)
                {
                    float size = skater.Role == SkaterRole.Jammer ? 15f : 10f;
                    marker = CreateImage("Track Map " + skater.name, new Vector2(0.5f, 0.5f), new Vector2(size, size), Color.white, trackMapRoot, true);
                    marker.raycastTarget = false;
                    trackMapMarkers[skater] = marker;
                }

                marker.color = skater.Role == SkaterRole.Jammer
                    ? (skater.Team == teams.PlayerTeam
                        ? new Color(0.20f, 0.92f, 1f, 1f)
                        : new Color(1f, 0.86f, 0.20f, 1f))
                    : (skater.Team == teams.PlayerTeam
                        ? new Color(0.20f, 0.72f, 1f, 1f)
                        : new Color(1f, 0.28f, 0.27f, 1f));

                // One source of truth: the physical track block and this HUD projection
                // share TrackWorldLoop.LapLength. The point comes directly from Transform.position.
                marker.rectTransform.anchoredPosition = trackWorld.ProjectWorldPositionToMap(
                    worldPosition, TrackMapCenterlineRadius);
                marker.transform.SetAsLastSibling();
            }

            List<SkaterController> stale = new List<SkaterController>();
            foreach (KeyValuePair<SkaterController, Image> pair in trackMapMarkers)
                if (pair.Key == null || !alive.Contains(pair.Key)) stale.Add(pair.Key);
            for (int i = 0; i < stale.Count; i++)
            {
                if (trackMapMarkers.TryGetValue(stale[i], out Image marker) && marker != null)
                    Destroy(marker.gameObject);
                trackMapMarkers.Remove(stale[i]);
            }
        }

        private void CreateStaminaDisplay()
        {
            staminaLabel = CreateText("STAMINA", new Vector2(0.50f, 0.125f), new Vector2(460f, 28f), 18, TextAnchor.MiddleCenter);
            staminaLabel.fontStyle = FontStyle.Bold;
            Image background = CreateImage("Stamina Bar Background", new Vector2(0.50f, 0.092f), new Vector2(470f, 22f), new Color(0.04f, 0.06f, 0.08f, 0.86f));
            staminaFill = CreateImage("Stamina Bar Fill", new Vector2(0.5f, 0.5f), new Vector2(466f, 18f), new Color(0.22f, 0.82f, 0.58f, 1f), background.transform);
            RectTransform fillRect = staminaFill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = new Vector2(2f, 1f);
            fillRect.offsetMax = new Vector2(-2f, -1f);
            staminaFill.type = Image.Type.Filled;
            staminaFill.fillMethod = Image.FillMethod.Horizontal;
            staminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        public void SetStamina(float normalized, float current, float maximum, bool exhausted)
        {
            if (staminaFill != null)
            {
                staminaFill.fillAmount = Mathf.Clamp01(normalized);
                staminaFill.color = exhausted
                    ? new Color(0.88f, 0.22f, 0.20f, 1f)
                    : normalized < 0.3f
                        ? new Color(0.95f, 0.58f, 0.18f, 1f)
                        : new Color(0.22f, 0.82f, 0.58f, 1f);
            }
            if (staminaLabel != null)
                staminaLabel.text = exhausted
                    ? "AGOTADA  " + current.ToString("0") + " / " + maximum.ToString("0")
                    : "STAMINA  " + current.ToString("0") + " / " + maximum.ToString("0");
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private Text CreateText(string value, Vector2 anchor, Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject go = new GameObject("HUD Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(canvas.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            Text text = go.GetComponent<Text>();
            text.font = uiFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Image CreateImage(string name, Vector2 anchor, Vector2 size, Color color, Transform parent = null, bool circle = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent != null ? parent : canvas.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.sprite = circle ? uiCircleSprite : uiSquareSprite;
            image.type = Image.Type.Simple;
            image.color = color;
            return image;
        }


        private Sprite CreateMaskSprite(bool circle)
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool visible = !circle || (new Vector2(x, y) - center).sqrMagnitude <= 31f * 31f;
                    texture.SetPixel(x, y, visible ? Color.white : new Color(1f, 1f, 1f, 0f));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private void CreateJoystick()
        {
            Image baseImage = CreateImage("Depth Joystick", new Vector2(0.14f, 0.19f), new Vector2(230f, 230f), new Color(0.12f, 0.15f, 0.2f, 0.72f), null, true);
            RectTransform baseRect = baseImage.rectTransform;
            Image knob = CreateImage("Joystick Knob", new Vector2(0.5f, 0.5f), new Vector2(92f, 92f), new Color(0.35f, 0.85f, 0.82f, 0.95f), baseRect, true);
            knob.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            VirtualJoystick joystick = baseImage.gameObject.AddComponent<VirtualJoystick>();
            joystick.Configure(baseRect, knob.rectTransform, 75f, value => input?.SetTouchDepth(value));
            CreateText("PROFUNDIDAD", new Vector2(0.14f, 0.33f), new Vector2(230f, 35f), 18, TextAnchor.MiddleCenter);
        }

        private void CreateHoldButton(string label, Vector2 anchor, Vector2 size, Color color, System.Action<bool> callback)
        {
            Image image = CreateImage(label, anchor, size, color);
            TouchHoldButton hold = image.gameObject.AddComponent<TouchHoldButton>();
            hold.Configure(callback);
            CreateChildLabel(image.rectTransform, label, 22);
        }

        private void CreateActionButton(string label, Vector2 anchor, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(label, anchor, size, color);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            CreateChildLabel(image.rectTransform, label, 20);
        }

        private void CreateChildLabel(RectTransform parent, string label, int size)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Text text = go.GetComponent<Text>();
            text.font = uiFont;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
            text.raycastTarget = false;
        }

        private void CreateGestureChallengeOverlay()
        {
            challengeOverlay = new GameObject("Random Gesture Challenge", typeof(RectTransform), typeof(Image));
            challengeOverlay.transform.SetParent(canvas.transform, false);
            RectTransform overlayRect = challengeOverlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image shade = challengeOverlay.GetComponent<Image>();
            shade.color = new Color(0.025f, 0.035f, 0.055f, 0.94f);
            shade.raycastTarget = true;

            challengePromptText = CreateChildText(challengeOverlay.transform, "GESTO ALEATORIO", new Vector2(0.5f, 0.84f), new Vector2(900f, 84f), 38, TextAnchor.MiddleCenter);
            Text hint = CreateChildText(challengeOverlay.transform, "DIBUJÁ EL MISMO TRAZO CON EL DEDO", new Vector2(0.5f, 0.75f), new Vector2(900f, 50f), 22, TextAnchor.MiddleCenter);
            hint.color = new Color(0.78f, 0.84f, 0.92f, 1f);

            Image drawArea = CreateImage("Gesture Drawing Area", new Vector2(0.5f, 0.48f), new Vector2(690f, 310f), new Color(0.12f, 0.16f, 0.22f, 0.98f), challengeOverlay.transform);
            drawArea.raycastTarget = true;
            challengeSurface = drawArea.gameObject.AddComponent<GestureChallengeSurface>();

            challengeTimerText = CreateChildText(challengeOverlay.transform, "TIEMPO: 0.0", new Vector2(0.5f, 0.245f), new Vector2(500f, 54f), 28, TextAnchor.MiddleCenter);
            Image timerBack = CreateImage("Gesture Timer Background", new Vector2(0.5f, 0.19f), new Vector2(620f, 18f), new Color(1f, 1f, 1f, 0.16f), challengeOverlay.transform);
            Image timerFill = CreateImage("Gesture Timer Fill", new Vector2(0.5f, 0.5f), new Vector2(620f, 18f), new Color(0.23f, 0.88f, 0.71f, 1f), timerBack.transform);
            RectTransform fillRect = timerFill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Horizontal;
            timerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            challengeTimeFill = timerFill;

            Text footer = CreateChildText(challengeOverlay.transform, "Si completás el dibujo, ejecutás un movimiento especial. Si se acaba el tiempo, fallás.",
                new Vector2(0.5f, 0.105f), new Vector2(1100f, 48f), 18, TextAnchor.MiddleCenter);
            footer.color = new Color(0.72f, 0.77f, 0.86f, 1f);
            challengeOverlay.SetActive(false);
        }

        private Text CreateChildText(Transform parent, string value, Vector2 anchor, Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject go = new GameObject("Challenge Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            Text text = go.GetComponent<Text>();
            text.font = uiFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public void BeginGestureChallenge(GesturePattern pattern, float duration, Action<bool> onComplete)
        {
            if (gestureChallengeActive || challengeOverlay == null || challengeSurface == null)
                return;

            challengeCallback = onComplete;
            challengeDuration = Mathf.Clamp(duration, 1.5f, 3.6f);
            challengeRemaining = challengeDuration;
            gestureChallengeActive = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            challengeCurrentPattern = pattern;
            challengePromptText.text = "COPIÁ ESTE TRAZO: " + (pattern != null ? pattern.displayName : "GESTO");
            challengeTimerText.text = "TIEMPO: " + challengeRemaining.ToString("0.0") + " s";
            challengeTimeFill.fillAmount = 1f;
            challengeSurface.Configure(pattern, uiCircleSprite, OnGestureDrawingCompleted);
            challengeOverlay.SetActive(true);
        }

        private void OnGestureDrawingCompleted(List<Vector2> drawnPoints)
        {
            if (!gestureChallengeActive) return;
            // The active pattern is retained by the surface visuals and supplied to the matcher here.
            GesturePattern currentPattern = challengeCurrentPattern;
            bool success = currentPattern != null && GesturePatternLibrary.Matches(drawnPoints, currentPattern.points);
            if (success)
            {
                FinishGestureChallenge(true);
            }
            else
            {
                FinishGestureChallenge(false);
            }
        }

        private GesturePattern challengeCurrentPattern;

        private void FinishGestureChallenge(bool success)
        {
            if (!gestureChallengeActive) return;
            gestureChallengeActive = false;
            if (challengeOverlay != null) challengeOverlay.SetActive(false);
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            Action<bool> callback = challengeCallback;
            challengeCallback = null;
            callback?.Invoke(success);
        }

        public void SetMatchScore(int playerPasses, int opponentPasses, float remainingSeconds, DerbyTeam playerTeam)
        {
            if (passesText != null)
            {
                int bluePasses = playerTeam == DerbyTeam.Blue ? playerPasses : opponentPasses;
                int redPasses = playerTeam == DerbyTeam.Red ? playerPasses : opponentPasses;
                passesText.text = "AZUL " + bluePasses + "   |   ROJO " + redPasses;
            }

            if (matchTimeText != null)
            {
                int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
                int minutes = totalSeconds / 60;
                int seconds = totalSeconds % 60;
                matchTimeText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
            }
        }

        public void ShowMatchResult(string title, string detail)
        {
            ShowMatchResult(title, detail, 0);
        }

        public void ShowMatchResult(string title, string detail, int wheelReward)
        {
            if (canvas == null || matchResultOverlay != null) return;

            matchResultOverlay = new GameObject("Match Result Overlay", typeof(RectTransform), typeof(Image));
            matchResultOverlay.transform.SetParent(canvas.transform, false);
            RectTransform overlayRect = matchResultOverlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image shade = matchResultOverlay.GetComponent<Image>();
            shade.color = new Color(0.015f, 0.025f, 0.045f, 0.90f);
            shade.raycastTarget = true;

            Image panel = CreateImage("Match Result Panel", new Vector2(0.5f, 0.53f), new Vector2(980f, 500f), new Color(0.08f, 0.12f, 0.18f, 0.98f), matchResultOverlay.transform);
            panel.raycastTarget = false;
            Text heading = CreateChildText(matchResultOverlay.transform, title, new Vector2(0.5f, 0.67f), new Vector2(900f, 96f), 50, TextAnchor.MiddleCenter);
            heading.fontStyle = FontStyle.Bold;
            Text score = CreateChildText(matchResultOverlay.transform, detail, new Vector2(0.5f, 0.53f), new Vector2(800f, 72f), 32, TextAnchor.MiddleCenter);
            score.color = new Color(0.46f, 0.95f, 0.88f, 1f);
            Text reward = CreateChildText(matchResultOverlay.transform,
                wheelReward > 0 ? "+" + wheelReward + " RUEDAS" : "SIN RECOMPENSA DE RUEDAS",
                new Vector2(0.5f, 0.39f), new Vector2(800f, 54f), 27, TextAnchor.MiddleCenter);
            reward.color = wheelReward > 0 ? new Color(1f, 0.82f, 0.34f, 1f) : new Color(0.72f, 0.78f, 0.88f, 1f);
            Text footer = CreateChildText(matchResultOverlay.transform, "FIN DEL PARTIDO", new Vector2(0.5f, 0.28f), new Vector2(700f, 40f), 18, TextAnchor.MiddleCenter);
            footer.color = new Color(0.72f, 0.78f, 0.88f, 1f);
            CreateActionButton("VOLVER AL MENÚ", new Vector2(0.5f, 0.15f), new Vector2(330f, 64f),
                new Color(0.06f, 0.58f, 0.62f, 1f), () =>
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(RollerDerbyGameRuntime.MenuSceneName);
                });
        }

        public void SetPassCount(int value, string message)
        {
            if (passesText != null) passesText.text = "PASES: " + value;
            ShowMessage(message);
        }

        public void ShowMessage(string value)
        {
            if (messageText == null) return;
            messageText.text = value;
            messageTimer = 1.7f;
        }

        public void SetStatus(string value)
        {
            if (statusText != null) statusText.text = value;
        }

        private void Update()
        {
            float unscaledDelta = Time.unscaledDeltaTime;
            if (messageTimer > 0f)
            {
                messageTimer -= unscaledDelta;
                if (messageTimer <= 0f && messageText != null && !gestureChallengeActive) messageText.text = "";
            }

            if (gestureChallengeActive)
            {
                challengeRemaining -= unscaledDelta;
                challengeTimerText.text = "TIEMPO: " + Mathf.Max(0f, challengeRemaining).ToString("0.0") + " s";
                challengeTimeFill.fillAmount = challengeDuration <= 0f ? 0f : Mathf.Clamp01(challengeRemaining / challengeDuration);
                if (challengeRemaining <= 0f)
                    FinishGestureChallenge(false);
            }
        }

        private void OnDestroy()
        {
            if (gestureChallengeActive)
            {
                gestureChallengeActive = false;
                Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            }
        }
    }
}
