#if UNITY_EDITOR
using System.Collections.Generic;
using SlotGame.Core;
using SlotGame.Data;
using SlotGame.Reels;
using SlotGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-click Editor utility that:
    ///   1. Converts all Assets/UI textures to Sprite (2D and UI) and creates balanced ScriptableObjects.
    ///   2. Builds and wires a complete playable MainScene using the exact measured cabinet coordinates.
    /// </summary>
    public static class SlotGameSetupWizard
    {
        private const string DataFolder = "Assets/ScriptableObjects";
        private const string ScenesFolder = "Assets/Scenes";

        // Exact reel window center offsets relative to the 816x624 cabinet center (408, 312)
        // Measured from Assets/UI/Cabinet/slot-machine5.png:
        //   Reel 1: x=229..336 (cx=282.5 -> -125.5), y=246..455 (cy=350.5 -> -38.5 inverted Y)
        //   Reel 2: x=359..466 (cx=412.5 -> +4.5)
        //   Reel 3: x=489..596 (cx=542.5 -> +134.5)
        private static readonly float[] ReelLocalX = { -125.5f, 4.5f, 134.5f };
        private const float ReelLocalY = -38.5f;
        private const float ReelWidth = 108f;
        private const float ReelHeight = 210f;
        private const float SymbolSpacing = 110f;

        [MenuItem("Tools/Slot Game/1. Generate ScriptableObject Assets")]
        public static void GenerateAssets()
        {
            EnsureFolder("Assets", "ScriptableObjects");

            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" });
            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.SaveAndReimport();
                }
            }

            var symbols = new List<SymbolData>
            {
                CreateOrUpdateSymbol("Lucky7", SymbolType.Lucky7, "Lucky 7",
                    "Assets/UI/Symbols/slot-symbol1.png", new Color(1f, 0.28f, 0.28f),
                    dropWeight: 12, threeMatchMult: 50, twoMatchMult: 0, freeSpins: 0, jackpot: true),

                CreateOrUpdateSymbol("Bar", SymbolType.Bar, "Triple BAR",
                    "Assets/UI/Symbols/slot-symbol4.png", new Color(0.55f, 0.72f, 1f),
                    dropWeight: 20, threeMatchMult: 22, twoMatchMult: 0, freeSpins: 0, jackpot: false),

                CreateOrUpdateSymbol("Bell", SymbolType.Bell, "Golden Bell",
                    "Assets/UI/Symbols/slot-symbol3.png", new Color(1f, 0.82f, 0.25f),
                    dropWeight: 28, threeMatchMult: 12, twoMatchMult: 0, freeSpins: 3, jackpot: false),

                CreateOrUpdateSymbol("Cherry", SymbolType.Cherry, "Cherries",
                    "Assets/UI/Symbols/slot-symbol2.png", new Color(1f, 0.35f, 0.45f),
                    dropWeight: 40, threeMatchMult: 4, twoMatchMult: 1, freeSpins: 0, jackpot: false),
            };

            string configPath = $"{DataFolder}/SlotConfig.asset";
            SlotConfig config = AssetDatabase.LoadAssetAtPath<SlotConfig>(configPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotConfig>();
                AssetDatabase.CreateAsset(config, configPath);
            }
            config.SetSymbols(symbols);
            EditorUtility.SetDirty(config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotGameSetupWizard] Generated 4 SymbolData assets and SlotConfig in Assets/ScriptableObjects/.");
        }

        [MenuItem("Tools/Slot Game/2. Build MainScene (One-Click)")]
        public static void BuildMainScene()
        {
            GenerateAssets();
            EnsureFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SlotConfig config = AssetDatabase.LoadAssetAtPath<SlotConfig>($"{DataFolder}/SlotConfig.asset");

            // EventSystem
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            // Root Canvas (1920x1080 reference)
            GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Background Gradient
            CreateImage("Background", canvasObj.transform, LoadSprite("Assets/UI/Cabinet/bg_gradient.png"),
                Vector2.zero, Vector2.zero, Vector2.one, Vector2.zero, preserveAspect: false);

            // Cabinet Root (816x624)
            GameObject cabinetObj = new GameObject("SlotCabinet", typeof(RectTransform));
            cabinetObj.transform.SetParent(canvasObj.transform, false);
            RectTransform cabRt = cabinetObj.GetComponent<RectTransform>();
            cabRt.sizeDelta = new Vector2(816f, 624f);
            cabRt.anchoredPosition = new Vector2(0f, 40f);

            // Reel Backing (slot-machine5.png)
            CreateFixedImage("ReelBacking", cabinetObj.transform, LoadSprite("Assets/UI/Cabinet/slot-machine5.png"),
                Vector2.zero, new Vector2(816f, 624f));

            // 3 Masked Reels
            ReelController[] reelControllers = new ReelController[3];
            Sprite defaultSym = LoadSprite("Assets/UI/Symbols/slot-symbol1.png");
            for (int r = 0; r < 3; r++)
            {
                GameObject reelWindow = new GameObject($"Reel_{r + 1}", typeof(RectTransform), typeof(RectMask2D), typeof(ReelController));
                reelWindow.transform.SetParent(cabinetObj.transform, false);
                RectTransform winRt = reelWindow.GetComponent<RectTransform>();
                winRt.sizeDelta = new Vector2(ReelWidth, ReelHeight);
                winRt.anchoredPosition = new Vector2(ReelLocalX[r], ReelLocalY);

                GameObject stripObj = new GameObject("ReelStrip", typeof(RectTransform));
                stripObj.transform.SetParent(reelWindow.transform, false);
                RectTransform stripRt = stripObj.GetComponent<RectTransform>();
                stripRt.sizeDelta = new Vector2(ReelWidth, SymbolSpacing * 5f);

                Image[] slots = new Image[5];
                for (int s = 0; s < 5; s++)
                {
                    Image slotImg = CreateFixedImage($"Slot_{s}", stripObj.transform, defaultSym,
                        new Vector2(0f, (2 - s) * SymbolSpacing), new Vector2(94f, 94f));
                    slotImg.preserveAspect = true;
                    slots[s] = slotImg;
                }

                ReelController rc = reelWindow.GetComponent<ReelController>();
                SerializedObject so = new SerializedObject(rc);
                so.FindProperty("reelStrip").objectReferenceValue = stripRt;
                SerializedProperty slotsProp = so.FindProperty("symbolSlots");
                slotsProp.arraySize = 5;
                for (int s = 0; s < 5; s++) slotsProp.GetArrayElementAtIndex(s).objectReferenceValue = slots[s];
                so.FindProperty("centerSlotIndex").intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                reelControllers[r] = rc;
            }

            // Cabinet Foreground Frame (slot-machine4.png)
            CreateFixedImage("CabinetFrame", cabinetObj.transform, LoadSprite("Assets/UI/Cabinet/slot-machine4.png"),
                Vector2.zero, new Vector2(816f, 624f));

            // Clickable Lever (slot-machine2.png / slot-machine3.png)
            Image leverImg = CreateFixedImage("Lever", cabinetObj.transform, LoadSprite("Assets/UI/Cabinet/slot-machine2.png"),
                Vector2.zero, new Vector2(816f, 624f));
            Button leverBtn = leverImg.gameObject.AddComponent<Button>();
            LeverAnimator leverAnim = leverImg.gameObject.AddComponent<LeverAnimator>();
            leverAnim.Configure(leverImg, LoadSprite("Assets/UI/Cabinet/slot-machine2.png"), LoadSprite("Assets/UI/Cabinet/slot-machine3.png"));

            // Managers GameObject
            GameObject sysObj = new GameObject("GameSystems");
            AudioManager audioMgr = sysObj.AddComponent<AudioManager>();
            audioMgr.ConfigureClips(
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/lever_pull.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_tick.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_stop.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/win_chime.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/jackpot.wav"));

            SlotMachineController machineCtrl = cabinetObj.AddComponent<SlotMachineController>();
            SerializedObject smSo = new SerializedObject(machineCtrl);
            SerializedProperty reelsProp = smSo.FindProperty("reels");
            reelsProp.arraySize = 3;
            for (int r = 0; r < 3; r++) reelsProp.GetArrayElementAtIndex(r).objectReferenceValue = reelControllers[r];
            smSo.FindProperty("leverAnimator").objectReferenceValue = leverAnim;
            smSo.ApplyModifiedPropertiesWithoutUndo();

            GameManager gm = sysObj.AddComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("config").objectReferenceValue = config;
            gmSo.FindProperty("slotMachine").objectReferenceValue = machineCtrl;
            gmSo.FindProperty("audioManager").objectReferenceValue = audioMgr;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            // Attach WinEffectsController (Payline Flash + Coin Burst + Jackpot Banner)
            GameObject fxLayer = new GameObject("WinEffectsLayer", typeof(RectTransform), typeof(WinEffectsController));
            fxLayer.transform.SetParent(cabinetObj.transform, false);
            fxLayer.GetComponent<RectTransform>().sizeDelta = new Vector2(816f, 624f);
            Image paylineFlash = CreateFixedImage("PaylineFlash", fxLayer.transform, null,
                new Vector2(4.5f, ReelLocalY), new Vector2(378f, 102f));
            paylineFlash.color = new Color(1f, 0.84f, 0.32f, 0.45f);
            paylineFlash.enabled = false;
            WinEffectsController winFx = fxLayer.GetComponent<WinEffectsController>();
            SerializedObject fxSo = new SerializedObject(winFx);
            fxSo.FindProperty("paylineFlashImage").objectReferenceValue = paylineFlash;
            fxSo.FindProperty("particleRoot").objectReferenceValue = fxLayer.GetComponent<RectTransform>();
            fxSo.ApplyModifiedPropertiesWithoutUndo();

            // Build top-level Paytable & Reset Modals (pre-wired to popup.png)
            GameObject paytableModal = new GameObject("PaytableModal", typeof(RectTransform), typeof(Image), typeof(PaytableUI));
            paytableModal.transform.SetParent(canvasObj.transform, false);
            paytableModal.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 390f);
            paytableModal.GetComponent<Image>().sprite = LoadSprite("Assets/UI/Panels/popup.png");
            PaytableUI paytableUI = paytableModal.GetComponent<PaytableUI>();
            SerializedObject ptSo = new SerializedObject(paytableUI);
            ptSo.FindProperty("panelRoot").objectReferenceValue = paytableModal;
            ptSo.ApplyModifiedPropertiesWithoutUndo();
            paytableModal.SetActive(false);

            GameObject resetModal = new GameObject("ResetConfirmModal", typeof(RectTransform), typeof(Image), typeof(ConfirmPopupUI));
            resetModal.transform.SetParent(canvasObj.transform, false);
            resetModal.GetComponent<RectTransform>().sizeDelta = new Vector2(540f, 300f);
            resetModal.GetComponent<Image>().sprite = LoadSprite("Assets/UI/Panels/popup.png");
            ConfirmPopupUI resetUI = resetModal.GetComponent<ConfirmPopupUI>();
            SerializedObject rcSo = new SerializedObject(resetUI);
            rcSo.FindProperty("panelRoot").objectReferenceValue = resetModal;
            rcSo.ApplyModifiedPropertiesWithoutUndo();
            resetModal.SetActive(false);

            // Auto-wired Status Banner (slot_machine_Middle_box.png)
            Image bannerImg = CreateFixedImage("StatusBanner", canvasObj.transform,
                LoadSprite("Assets/UI/Panels/slot_machine_Middle_box.png"),
                new Vector2(0f, -310f), new Vector2(540f, 68f));

            // Spin button anchored below banner
            GameObject spinBtnObj = new GameObject("SpinButton", typeof(RectTransform), typeof(Image), typeof(Button));
            spinBtnObj.transform.SetParent(canvasObj.transform, false);
            RectTransform spinRt = spinBtnObj.GetComponent<RectTransform>();
            spinRt.anchoredPosition = new Vector2(0f, -395f);
            spinRt.sizeDelta = new Vector2(220f, 64f);
            spinBtnObj.GetComponent<Image>().color = new Color(0.96f, 0.77f, 0.33f);
            Button spinBtn = spinBtnObj.GetComponent<Button>();

            // UIManager stub wired to GameManager, lever, Spin button & modals
            UIManager uiMgr = canvasObj.AddComponent<UIManager>();
            SerializedObject uiSo = new SerializedObject(uiMgr);
            uiSo.FindProperty("gameManager").objectReferenceValue = gm;
            uiSo.FindProperty("leverButton").objectReferenceValue = leverBtn;
            uiSo.FindProperty("spinButton").objectReferenceValue = spinBtn;
            uiSo.FindProperty("paytableUI").objectReferenceValue = paytableUI;
            uiSo.FindProperty("resetPopupUI").objectReferenceValue = resetUI;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            string scenePath = $"{ScenesFolder}/MainScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[SlotGameSetupWizard] Built and saved {scenePath}. Ready to play or export WebGL!");
        }

                [MenuItem("Tools/Slot Game/3. Build WebGL (One-Click)")]
        public static void BuildWebGL()
        {
            string scenePath = $"{ScenesFolder}/MainScene.unity";
            if (!System.IO.File.Exists(scenePath))
            {
                BuildMainScene();
            }

            // Configure WebGL settings for safe GitHub / local HTTP server hosting
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            string outputDir = "Build/WebGL";
            System.IO.Directory.CreateDirectory(outputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"[SlotGameSetupWizard] WebGL build succeeded at {outputDir} ({report.summary.totalSize / (1024 * 1024)} MB).");
            }
            else
            {
                Debug.LogError($"[SlotGameSetupWizard] WebGL build failed: {report.summary.result}");
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Image CreateImage(string name, Transform parent, Sprite sprite,
            Vector2 anchoredPos, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta, bool preserveAspect)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            Image img = obj.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            return img;
        }

        private static Image CreateFixedImage(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            return CreateImage(name, parent, sprite, pos, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, false);
        }

        private static SymbolData CreateOrUpdateSymbol(
            string fileName,
            SymbolType type,
            string displayName,
            string spritePath,
            Color tint,
            int dropWeight,
            int threeMatchMult,
            int twoMatchMult,
            int freeSpins,
            bool jackpot)
        {
            string assetPath = $"{DataFolder}/Symbol_{fileName}.asset";
            SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SymbolData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            Sprite sprite = LoadSprite(spritePath);
            asset.Configure(type, displayName, sprite, tint, dropWeight, threeMatchMult, twoMatchMult, freeSpins, jackpot);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
#endif
