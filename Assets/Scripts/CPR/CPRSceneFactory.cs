using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CPRGame
{
    /// <summary>
    /// Builds the full CPR scene (patient, environment, UI, systems). Used by Editor setup and Play-mode fallback.
    /// </summary>
    public static class CPRSceneFactory
    {
        public static bool HasHumanoidPatient =>
            Object.FindAnyObjectByType<HumanoidPatientController>(FindObjectsInactive.Include) != null;

        public static bool SceneIsComplete =>
            CPRObjectFinder.FindFirst<CPRGameManager>() != null &&
            (GameObject.Find("Patient") != null || HasHumanoidPatient);

        public static void BuildIfNeeded()
        {
            if (SceneIsComplete)
                return;

            BuildComplete();
        }

        public static void BuildComplete()
        {
            ClearPreviousRuntimeObjects();

            BuildEnvironment();
            SetupCameraAndLight();

            ProceduralPatientFactory.PatientRig patient =
                ProceduralPatientFactory.Create(new Vector3(0f, 0.02f, 0f));

            var gameManagerGo = new GameObject("GameManager");
            var gameManager = gameManagerGo.AddComponent<CPRGameManager>();
            var scoring = gameManagerGo.AddComponent<CPRScoringSystem>();
            var metronome = gameManagerGo.AddComponent<CPRMetronome>();
            gameManagerGo.AddComponent<CPRAudioManager>();

            var compressionGo = new GameObject("CompressionSystem");
            var compression = compressionGo.AddComponent<CompressionController>();
            var rhythmMeter = compressionGo.AddComponent<CPRRhythmMeter>();
            compression.Configure(rhythmMeter, scoring, patient.ChestBone);

            var stepGo = new GameObject("StepSequence");
            var stepSequence = stepGo.AddComponent<CPRStepSequence>();

            // Animated rescuer hands + per-compression feedback, parented to the patient
            var handsGo = new GameObject("RescuerHands");
            handsGo.transform.SetParent(patient.Root.transform, false);
            var hands = handsGo.AddComponent<RescuerHandsController>();
            hands.Setup(patient.ChestBone);

            var feedbackGo = new GameObject("CPRFeedback");
            feedbackGo.transform.SetParent(patient.Root.transform, false);
            var feedback = feedbackGo.AddComponent<CompressionFeedback>();
            feedback.Setup(patient.ChestBone);

            var ui = BuildUI(out TextMeshProUGUI modeText, out TextMeshProUGUI messageText,
                out TextMeshProUGUI stepText, out TextMeshProUGUI statsText,
                out TextMeshProUGUI timerText, out TextMeshProUGUI resultsText,
                out Image rhythmFill, out Image depthFill,
                out TextMeshProUGUI titleText, out TextMeshProUGUI liveBpmText,
                out TextMeshProUGUI feedbackText);

            ui.Configure(compression, rhythmMeter, scoring, stepSequence,
                modeText, messageText, stepText, statsText, timerText, resultsText,
                rhythmFill, depthFill);
            ui.ConfigureExtra(titleText, liveBpmText, feedbackText, feedback);

            gameManager.Configure(compression, scoring, stepSequence, ui);
            metronome.GenerateProceduralTick();

            AttachCameraController();

            Debug.Log("[CPR] Complete 3D scene built — press Play and use SPACE to compress.");
        }

        private static void AttachCameraController()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            if (cam.GetComponent<CPRCameraController>() == null)
                cam.gameObject.AddComponent<CPRCameraController>();
        }

        private static readonly string[] ManagedObjects =
        {
            "Patient", "GameManager", "CompressionSystem", "StepSequence", "UI", "EventSystem",
            "Floor", "BackWall", "WallLeft", "WallRight", "Ceiling", "CeilingLight",
            "CPRMat", "PatientMat", "RoomLabel", "AEDStation", "MedicalCart", "[CPR Auto Setup]"
        };

        private static void ClearPreviousRuntimeObjects()
        {
            foreach (var name in ManagedObjects)
                DestroyIfExists(name);
        }

        private static void DestroyIfExists(string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(go);
            else
                Object.DestroyImmediate(go);
        }

        private static void BuildEnvironment()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
            floor.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(new Color(0.82f, 0.85f, 0.88f));

            BuildWall("BackWall", new Vector3(0f, 2.5f, 4f), new Vector3(12f, 5f, 0.2f), new Color(0.72f, 0.80f, 0.86f));
            BuildWall("WallLeft", new Vector3(-5f, 2.5f, 0f), new Vector3(0.2f, 5f, 9f), new Color(0.68f, 0.76f, 0.82f));
            BuildWall("WallRight", new Vector3(5f, 2.5f, 0f), new Vector3(0.2f, 5f, 9f), new Color(0.68f, 0.76f, 0.82f));

            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Ceiling";
            ceiling.transform.position = new Vector3(0f, 5f, 0f);
            ceiling.transform.localScale = new Vector3(12f, 0.2f, 9f);
            ceiling.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(new Color(0.9f, 0.92f, 0.94f));

            // Glowing ceiling light panel above the patient
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "CeilingLight";
            panel.transform.position = new Vector3(0f, 4.85f, 0f);
            panel.transform.localScale = new Vector3(1.6f, 0.1f, 2.4f);
            var panelMat = CPRShaderUtility.CreateColorMaterial(new Color(0.98f, 0.98f, 0.95f));
            if (panelMat.HasProperty("_EmissionColor"))
            {
                panelMat.EnableKeyword("_EMISSION");
                panelMat.SetColor("_EmissionColor", new Color(1f, 0.97f, 0.85f) * 0.35f);
            }
            panel.GetComponent<Renderer>().sharedMaterial = panelMat;

            var lightGo = new GameObject("CeilingLightSource");
            lightGo.transform.SetParent(panel.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.range = 7f;
            pl.intensity = 0.55f;
            pl.color = new Color(1f, 0.97f, 0.9f);
            pl.shadows = LightShadows.None;

            // Padded floor mat under the patient
            var mat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mat.name = "PatientMat";
            mat.transform.position = new Vector3(0f, 0.02f, -0.1f);
            mat.transform.localScale = new Vector3(1.0f, 0.05f, 2.5f);
            mat.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(new Color(0.16f, 0.32f, 0.45f));

            BuildAED();
            BuildMedicalCart();

            var labelGo = new GameObject("RoomLabel");
            labelGo.transform.position = new Vector3(0f, 3.6f, 3.88f);
            labelGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var textMesh = labelGo.AddComponent<TextMesh>();
            ApplyLegacyFont(textMesh);
            textMesh.text = "EMERGENCY  •  CPR TRAINING";
            textMesh.fontSize = 64;
            textMesh.characterSize = 0.06f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.color = new Color(0.15f, 0.35f, 0.55f);
        }

        private static void BuildWall(string name, Vector3 pos, Vector3 scale, Color color)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = CPRMaterialLibrary.GetColor(color);
        }

        private static void BuildAED()
        {
            var root = new GameObject("AEDStation");
            root.transform.position = new Vector3(-2.2f, 0f, 1.6f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "AEDBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localScale = new Vector3(0.5f, 0.35f, 0.4f);
            body.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(new Color(0.85f, 0.55f, 0.1f));

            var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "AEDStand";
            stand.transform.SetParent(root.transform, false);
            stand.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            stand.transform.localScale = new Vector3(0.1f, 0.4f, 0.1f);
            stand.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(new Color(0.3f, 0.3f, 0.33f));

            var cross = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cross.name = "AEDCross";
            cross.transform.SetParent(body.transform, false);
            cross.transform.localPosition = new Vector3(0f, 0f, 0.55f);
            cross.transform.localScale = new Vector3(0.5f, 0.2f, 0.1f);
            cross.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(Color.white);
        }

        private static void BuildMedicalCart()
        {
            var root = new GameObject("MedicalCart");
            root.transform.position = new Vector3(2.4f, 0f, 1.4f);

            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "CartTop";
            top.transform.SetParent(root.transform, false);
            top.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            top.transform.localScale = new Vector3(0.7f, 0.08f, 0.5f);
            top.GetComponent<Renderer>().sharedMaterial =
                CPRMaterialLibrary.GetColor(new Color(0.85f, 0.87f, 0.9f));

            for (int i = 0; i < 3; i++)
            {
                var drawer = GameObject.CreatePrimitive(PrimitiveType.Cube);
                drawer.name = "Drawer" + i;
                drawer.transform.SetParent(root.transform, false);
                drawer.transform.localPosition = new Vector3(0f, 0.7f - i * 0.22f, 0f);
                drawer.transform.localScale = new Vector3(0.66f, 0.2f, 0.46f);
                drawer.GetComponent<Renderer>().sharedMaterial =
                    CPRMaterialLibrary.GetColor(new Color(0.55f, 0.7f, 0.85f));
            }
        }

        private static void ApplyLegacyFont(TextMesh tm)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font != null)
            {
                tm.font = font;
                var mr = tm.GetComponent<MeshRenderer>();
                if (mr != null)
                    mr.sharedMaterial = font.material;
            }
        }

        private static void SetupCameraAndLight()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }

            cam.transform.position = new Vector3(1.9f, 1.55f, -1.5f);
            cam.transform.LookAt(new Vector3(0f, 0.28f, 0.05f));
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.8f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 47f;

            var lightGo = GameObject.Find("Directional Light");
            if (lightGo == null)
            {
                lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
            }

            lightGo.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            var dirLight = lightGo.GetComponent<Light>();
            dirLight.intensity = 0.95f;
            dirLight.color = new Color(1f, 0.98f, 0.94f);
            dirLight.shadows = LightShadows.Soft;

            // Soft, even ambient so nothing blows out to pure white.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.45f, 0.5f);
        }

        private static CPRUIManager BuildUI(out TextMeshProUGUI modeText, out TextMeshProUGUI messageText,
            out TextMeshProUGUI stepText, out TextMeshProUGUI statsText,
            out TextMeshProUGUI timerText, out TextMeshProUGUI resultsText,
            out Image rhythmFill, out Image depthFill,
            out TextMeshProUGUI titleText, out TextMeshProUGUI liveBpmText,
            out TextMeshProUGUI feedbackText)
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            var ui = canvasGo.AddComponent<CPRUIManager>();

            titleText = CreateLabel(canvasGo.transform, "Title", new Vector2(0.3f, 0.93f), new Vector2(0.7f, 0.995f), 44, TextAlignmentOptions.Center);
            titleText.text = "CPR SIMULATOR";
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = new Color(0.95f, 0.97f, 1f);

            modeText = CreateLabel(canvasGo.transform, "ModeText", new Vector2(0.02f, 0.92f), new Vector2(0.28f, 0.98f), 26, TextAlignmentOptions.Left);
            timerText = CreateLabel(canvasGo.transform, "TimerText", new Vector2(0.72f, 0.92f), new Vector2(0.98f, 0.98f), 30, TextAlignmentOptions.Right);
            liveBpmText = CreateLabel(canvasGo.transform, "LiveBPM", new Vector2(0.38f, 0.86f), new Vector2(0.62f, 0.92f), 30, TextAlignmentOptions.Center);
            liveBpmText.text = "-- BPM";

            statsText = CreateLabel(canvasGo.transform, "StatsText", new Vector2(0.02f, 0.5f), new Vector2(0.26f, 0.85f), 22, TextAlignmentOptions.TopLeft);
            messageText = CreateLabel(canvasGo.transform, "MessageText", new Vector2(0.26f, 0.79f), new Vector2(0.74f, 0.85f), 24, TextAlignmentOptions.Center);
            feedbackText = CreateLabel(canvasGo.transform, "FeedbackText", new Vector2(0.3f, 0.68f), new Vector2(0.7f, 0.78f), 46, TextAlignmentOptions.Center);
            feedbackText.fontStyle = FontStyles.Bold;
            stepText = CreateLabel(canvasGo.transform, "StepText", new Vector2(0.26f, 0.55f), new Vector2(0.74f, 0.67f), 20, TextAlignmentOptions.Center);
            resultsText = CreateLabel(canvasGo.transform, "ResultsText", new Vector2(0.32f, 0.33f), new Vector2(0.68f, 0.5f), 40, TextAlignmentOptions.Center);

            CreateMeter(canvasGo.transform, "RhythmBar", new Vector2(0.03f, 0.20f), new Vector2(0.31f, 0.26f), "RHYTHM  (100-120 BPM)", out rhythmFill);
            CreateMeter(canvasGo.transform, "DepthBar", new Vector2(0.03f, 0.28f), new Vector2(0.31f, 0.34f), "DEPTH  (5-6 cm)", out depthFill);

            CreateButton(canvasGo.transform, "Tutorial", new Vector2(0.02f, 0.02f), new Vector2(0.2f, 0.08f), ui.OnTutorialModeClicked);
            CreateButton(canvasGo.transform, "Practice", new Vector2(0.22f, 0.02f), new Vector2(0.4f, 0.08f), ui.OnPracticeModeClicked);
            CreateButton(canvasGo.transform, "Assessment", new Vector2(0.42f, 0.02f), new Vector2(0.64f, 0.08f), ui.OnAssessmentModeClicked);
            CreateButton(canvasGo.transform, "Restart", new Vector2(0.66f, 0.02f), new Vector2(0.84f, 0.08f), ui.OnRestartClicked);

            var hint = CreateLabel(canvasGo.transform, "Hint", new Vector2(0.02f, 0.1f), new Vector2(0.98f, 0.16f), 18, TextAlignmentOptions.Center);
            hint.text = "SPACE / Left-Click = compress   |   hold briefly for depth   |   E = next tutorial step";

            return ui;
        }

        private static void EnsureEventSystem()
        {
            if (CPRObjectFinder.FindFirst<EventSystem>() != null)
                return;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            float fontSize, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = Color.white;
            return tmp;
        }

        private static Sprite _whiteSprite;

        private static Sprite GetWhiteSprite()
        {
            if (_whiteSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                _whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f);
                _whiteSprite.name = "CPR_WhiteFill";
            }
            return _whiteSprite;
        }

        // Clean, reliable progress bar built from filled Images (no finicky Slider component).
        private static void CreateMeter(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            string label, out Image fillImage)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Track/background
            var bg = new GameObject("Track");
            bg.transform.SetParent(go.transform, false);
            var bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(0, 0);
            bgRect.offsetMax = new Vector2(0, -20);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.12f, 0.16f, 0.9f);

            // Fill (horizontal filled image, driven via fillAmount)
            var fill = new GameObject("Fill");
            fill.transform.SetParent(bg.transform, false);
            var fillRect = fill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3, 3);
            fillRect.offsetMax = new Vector2(-3, -3);
            fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.25f, 0.8f, 0.4f);
            fillImage.sprite = GetWhiteSprite();
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 0f;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0, 1);
            labelRect.anchorMax = new Vector2(1, 1);
            labelRect.pivot = new Vector2(0.5f, 0);
            labelRect.sizeDelta = new Vector2(0, 20);
            labelRect.anchoredPosition = new Vector2(0, -18);
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 16;
            tmp.color = new Color(0.9f, 0.93f, 0.97f);
            tmp.alignment = TextAlignmentOptions.Center;
        }

        private static void CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
            UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = new Color(0.12f, 0.42f, 0.72f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(action);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 18;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
        }
    }
}
