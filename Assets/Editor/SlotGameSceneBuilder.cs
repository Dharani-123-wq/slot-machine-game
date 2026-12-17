using System.IO;
using SlotGame.Core;
using SlotGame.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Builds the whole playable project from the imported art with ONE menu click:
    /// sprite import settings -> config asset -> animation clip -> prefabs -> scene -> build settings.
    /// <para>
    /// Why generate the scene from code instead of hand-editing it? The layout is fully reproducible
    /// (re-run the menu item to reset it), the numbers that line the reels up with the artwork are
    /// documented in one place (see <see cref="MachineLayout"/>), and a reviewer can read how the
    /// scene is composed in a diff instead of in a binary-ish YAML file.
    /// </para>
    /// </summary>
    public static class SlotGameSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/SlotMachine.unity";
        public const string ConfigPath = "Assets/Data/SlotGameConfig.asset";
        private const string ClipPath = "Assets/Animations/WinBannerPulse.anim";
        private const string ReelPrefabPath = "Assets/Prefabs/Reel.prefab";
        private const string PopupPrefabPath = "Assets/Prefabs/Popup.prefab";
        private const string WinBannerPrefabPath = "Assets/Prefabs/WinBanner.prefab";

        /// <summary>
        /// All measurements come from the supplied artwork. The four machine layers
        /// (frame, reel background, lever up, lever down) were drawn on the same 816 x 624 canvas, so stacking
        /// them at the same position makes them line up with no manual nudging.
        /// Coordinates below are pixels of that canvas measured from its centre (+y = up).
        /// </summary>
        private static class MachineLayout
        {
            public static readonly Vector2 CanvasSize = new Vector2(816f, 624f);

            // Three reel windows are 108 x 210 px: 3 rows of 70 px each.
            public static readonly Vector2 WindowSize = new Vector2(108f, 210f);
            public const float CellHeight = 70f;
            public const float SymbolSize = 66f; // the 96 px symbol art is shown at 66 px so three rows fit the window
            public static readonly float[] WindowCentreX = { -125f, 5f, 135f };
            public const float WindowCentreY = -39f;

            // Lever: the shaft is 28 px wide, centred at x = 718.5 (of 816); its base is at y = 565 (of 624).
            public static readonly Vector2 LeverPivot = new Vector2(718.5f / 816f, (624f - 565f) / 624f);
            public static readonly Vector2 LeverHitCentre = new Vector2(310.5f, -136f);
            public static readonly Vector2 LeverHitSize = new Vector2(130f, 340f);

            public const float DisplayScale = 1.3f;
            public static readonly Vector2 RootPosition = new Vector2(-385f, -10f);
        }

        [MenuItem("Slot Game/1. Setup Project (sprites, config, prefabs, scene)")]
        public static void BuildAll()
        {
            EnsureFolders();
            AssetDatabase.Refresh();
            ConfigureSprites();

            SlotGameConfig config = CreateOrUpdateConfig();
            AnimationClip pulseClip = CreateOrLoadPulseClip();
            GameObject reelPrefab = CreateReelPrefab();
            GameObject popupPrefab = CreatePopupPrefab();
            GameObject bannerPrefab = CreateWinBannerPrefab(pulseClip);

            CreateScene(config, reelPrefab, popupPrefab, bannerPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotGame] Project set up. Open " + ScenePath + " and press Play.");
        }

        // ------------------------------------------------------------------ assets

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { "Assets/Scenes", "Assets/Data", "Assets/Prefabs", "Assets/Animations" })
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
                }
            }
        }

        private static void ConfigureSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites", "Assets/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && SpriteImportSettings.Apply(importer, path)) importer.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new FileNotFoundException("Sprite not found or not imported as a Sprite: " + path);
            return sprite;
        }

        private static SlotGameConfig CreateOrUpdateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SlotGameConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotGameConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            // Take the numbers from the tested default rules so the asset and the unit tests can never disagree.
            SlotRules rules = SlotRules.CreateDefault();
            config.startingCredits = rules.StartingCredits;
            config.betOptions = new int[rules.BetOptions.Count];
            for (int i = 0; i < config.betOptions.Length; i++) config.betOptions[i] = rules.BetOptions[i];

            config.symbols = new[]
            {
                CreateEntry(rules, SymbolType.Seven, "Assets/Sprites/Symbols/symbol_seven.png"),
                CreateEntry(rules, SymbolType.Cherry, "Assets/Sprites/Symbols/symbol_cherry.png"),
                CreateEntry(rules, SymbolType.Bell, "Assets/Sprites/Symbols/symbol_bell.png"),
                CreateEntry(rules, SymbolType.Bar, "Assets/Sprites/Symbols/symbol_bar.png")
            };

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        private static SlotGameConfig.SymbolEntry CreateEntry(SlotRules rules, SymbolType symbol, string spritePath)
        {
            return new SlotGameConfig.SymbolEntry
            {
                symbol = symbol,
                sprite = LoadSprite(spritePath),
                stopsOnReel = rules.StopsOf(symbol),
                payoutMultiplier = rules.PayTable.GetMultiplier(symbol)
            };
        }

        /// <summary>A gentle looping scale pulse for the prize amount, played by a legacy Animation component.</summary>
        private static AnimationClip CreateOrLoadPulseClip()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (existing != null) return existing;

            var clip = new AnimationClip { name = "WinBannerPulse", legacy = true, wrapMode = WrapMode.Loop };
            var pulse = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 1.12f), new Keyframe(0.7f, 1f));
            clip.SetCurve("Amount", typeof(Transform), "localScale.x", pulse);
            clip.SetCurve("Amount", typeof(Transform), "localScale.y", pulse);
            AssetDatabase.CreateAsset(clip, ClipPath);
            return clip;
        }

        // ------------------------------------------------------------------ prefabs

        private static GameObject CreateReelPrefab()
        {
            var root = UiBuilder.CreateRect("Reel", null);
            UiBuilder.Place(root, Vector2.zero, MachineLayout.WindowSize);
            root.gameObject.AddComponent<RectMask2D>(); // clips symbols to the window

            var cells = new Image[5];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = UiBuilder.CreateImage(root, "Symbol" + i, null, Vector2.zero,
                    new Vector2(MachineLayout.SymbolSize, MachineLayout.SymbolSize));
                cells[i].preserveAspect = true;
            }

            var view = root.gameObject.AddComponent<ReelView>();
            UiBuilder.SetReferences(view, "cells", cells);
            UiBuilder.SetFloat(view, "cellHeight", MachineLayout.CellHeight);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, ReelPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        private static GameObject CreatePopupPrefab()
        {
            Sprite panelSprite = LoadSprite("Assets/UI/panel_popup.png");

            var root = UiBuilder.CreateRect("Popup", null);
            UiBuilder.Stretch(root);
            var group = root.gameObject.AddComponent<CanvasGroup>();

            // Full-screen dimmer; it also swallows clicks aimed at the game behind the popup.
            Image dim = UiBuilder.CreateImage(root, "Dimmer", null, Vector2.zero, Vector2.zero, true);
            UiBuilder.Stretch(dim.rectTransform);
            dim.color = new Color(0f, 0f, 0f, 0.7f);

            Image panel = UiBuilder.CreateImage(root, "Panel", panelSprite, Vector2.zero, new Vector2(900f, 520f),
                false, Image.Type.Sliced, 1.2f);

            Text title = UiBuilder.CreateText(panel.transform, "Title", "TITLE", 60, UiBuilder.Gold,
                new Vector2(0f, 150f), new Vector2(780f, 90f));
            Text message = UiBuilder.CreateText(panel.transform, "Message", "Message", 38, Color.white,
                new Vector2(0f, 30f), new Vector2(760f, 160f), TextAnchor.MiddleCenter, false);

            Button yes = UiBuilder.CreateSpriteButton(panel.transform, "YesButton",
                LoadSprite("Assets/UI/Buttons/yes_normal.png"), LoadSprite("Assets/UI/Buttons/yes_highlight.png"),
                LoadSprite("Assets/UI/Buttons/yes_pressed.png"), null, new Vector2(-190f, -150f), new Vector2(300f, 115f));
            Button no = UiBuilder.CreateSpriteButton(panel.transform, "NoButton",
                LoadSprite("Assets/UI/Buttons/no_normal.png"), LoadSprite("Assets/UI/Buttons/no_highlight.png"),
                LoadSprite("Assets/UI/Buttons/no_pressed.png"), null, new Vector2(190f, -150f), new Vector2(300f, 115f));

            var view = root.gameObject.AddComponent<PopupView>();
            UiBuilder.SetReference(view, "canvasGroup", group);
            UiBuilder.SetReference(view, "panel", panel.rectTransform);
            UiBuilder.SetReference(view, "titleText", title);
            UiBuilder.SetReference(view, "messageText", message);
            UiBuilder.SetReference(view, "yesButton", yes);
            UiBuilder.SetReference(view, "noButton", no);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, PopupPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        private static GameObject CreateWinBannerPrefab(AnimationClip pulseClip)
        {
            var root = UiBuilder.CreateRect("WinBanner", null);
            UiBuilder.Place(root, Vector2.zero, new Vector2(560f, 170f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; // never blocks the lever or buttons
            group.interactable = false;

            Image panel = UiBuilder.CreateImage(root, "Panel", LoadSprite("Assets/UI/panel_popup.png"), Vector2.zero,
                new Vector2(560f, 170f), false, Image.Type.Sliced, 1.6f);
            Text title = UiBuilder.CreateText(panel.transform, "Title", "YOU WIN!", 44, UiBuilder.Gold,
                new Vector2(0f, 40f), new Vector2(520f, 60f));
            UiBuilder.CreateText(panel.transform, "Amount", "+0", 64, Color.white,
                new Vector2(0f, -28f), new Vector2(520f, 80f));
            Text amount = panel.transform.Find("Amount").GetComponent<Text>();

            // Legacy Animation component plays the looping pulse on the "Amount" child.
            var animation = panel.gameObject.AddComponent<Animation>();
            animation.clip = pulseClip;
            animation.playAutomatically = true;

            var view = root.gameObject.AddComponent<WinBannerView>();
            UiBuilder.SetReference(view, "canvasGroup", group);
            UiBuilder.SetReference(view, "panel", panel.rectTransform);
            UiBuilder.SetReference(view, "titleText", title);
            UiBuilder.SetReference(view, "amountText", amount);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, WinBannerPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        // ------------------------------------------------------------------ scene

        private static void CreateScene(SlotGameConfig config, GameObject reelPrefab, GameObject popupPrefab, GameObject bannerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // --- Canvas: 1920 x 1080 reference resolution, scales with the window
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvasTransform = canvasGo.transform;

            // --- Background
            Image background = UiBuilder.CreateImage(canvasTransform, "Background",
                LoadSprite("Assets/UI/background_gradient.png"), Vector2.zero, Vector2.zero);
            UiBuilder.Stretch(background.rectTransform);

            // --- Machine
            SlotMachineView machineView;
            LeverView lever;
            CreateMachine(canvasTransform, config, reelPrefab, out machineView, out lever);

            // --- HUD, banner, popup (popup last = drawn on top of everything)
            HudView hud = CreateHud(canvasTransform);

            var banner = (GameObject)PrefabUtility.InstantiatePrefab(bannerPrefab, canvasTransform);
            UiBuilder.Place((RectTransform)banner.transform, new Vector2(-330f, -330f), new Vector2(560f, 170f));

            var popup = (GameObject)PrefabUtility.InstantiatePrefab(popupPrefab, canvasTransform);
            UiBuilder.Stretch((RectTransform)popup.transform);

            // --- Audio
            AudioManager audioManager = CreateAudio();

            // --- Controller wires everything together
            var controllerGo = new GameObject("GameController");
            var controller = controllerGo.AddComponent<SlotGameController>();
            UiBuilder.SetReference(controller, "config", config);
            UiBuilder.SetReference(controller, "machineView", machineView);
            UiBuilder.SetReference(controller, "lever", lever);
            UiBuilder.SetReference(controller, "hud", hud);
            UiBuilder.SetReference(controller, "popup", popup.GetComponent<PopupView>());
            UiBuilder.SetReference(controller, "winBanner", banner.GetComponent<WinBannerView>());
            UiBuilder.SetReference(controller, "audioManager", audioManager);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void CreateCamera()
        {
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.04f, 0.18f, 1f);
            camera.orthographic = true;
        }

        private static void CreateMachine(Transform canvas, SlotGameConfig config, GameObject reelPrefab,
            out SlotMachineView machineView, out LeverView lever)
        {
            RectTransform root = UiBuilder.CreateRect("SlotMachine", canvas);
            UiBuilder.Place(root, MachineLayout.RootPosition, MachineLayout.CanvasSize);
            root.localScale = new Vector3(MachineLayout.DisplayScale, MachineLayout.DisplayScale, 1f);

            // Back to front: reel background -> reels -> pay line -> frame (has see-through windows) -> lever.
            UiBuilder.CreateImage(root, "ReelBackground", LoadSprite("Assets/Sprites/Machine/machine_reel_background.png"),
                Vector2.zero, MachineLayout.CanvasSize);

            var reels = new ReelView[SlotRules.ReelCount];
            for (int i = 0; i < reels.Length; i++)
            {
                var reelGo = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, root);
                reelGo.name = "Reel" + (i + 1);
                UiBuilder.Place((RectTransform)reelGo.transform,
                    new Vector2(MachineLayout.WindowCentreX[i], MachineLayout.WindowCentreY), MachineLayout.WindowSize);
                reels[i] = reelGo.GetComponent<ReelView>();
            }

            // The pay line spans the three windows (x from 229 to 596 on the art canvas).
            Image payline = UiBuilder.CreateImage(root, "PaylineMarker", null,
                new Vector2(4.5f, MachineLayout.WindowCentreY), new Vector2(367f, 5f));

            UiBuilder.CreateImage(root, "Frame", LoadSprite("Assets/Sprites/Machine/machine_frame.png"),
                Vector2.zero, MachineLayout.CanvasSize);

            // Lever: both poses share the pivot at the base of the shaft so the pull can be a simple vertical squash.
            Vector2 pivotOffset = new Vector2(
                (MachineLayout.LeverPivot.x - 0.5f) * MachineLayout.CanvasSize.x,
                (MachineLayout.LeverPivot.y - 0.5f) * MachineLayout.CanvasSize.y);
            Image leverUp = UiBuilder.CreateImage(root, "LeverUp", LoadSprite("Assets/Sprites/Machine/lever_up.png"),
                Vector2.zero, MachineLayout.CanvasSize);
            leverUp.rectTransform.pivot = MachineLayout.LeverPivot;
            leverUp.rectTransform.anchoredPosition = pivotOffset;

            Image leverDown = UiBuilder.CreateImage(root, "LeverDown", LoadSprite("Assets/Sprites/Machine/lever_down.png"),
                Vector2.zero, MachineLayout.CanvasSize);
            leverDown.enabled = false;

            Image hitArea = UiBuilder.CreateImage(root, "LeverHitArea", null, MachineLayout.LeverHitCentre,
                MachineLayout.LeverHitSize, true);
            hitArea.color = new Color(1f, 1f, 1f, 0f); // invisible but still clickable
            lever = hitArea.gameObject.AddComponent<LeverView>();
            UiBuilder.SetReference(lever, "leverUp", leverUp.rectTransform);
            UiBuilder.SetReference(lever, "leverDownImage", leverDown);

            machineView = root.gameObject.AddComponent<SlotMachineView>();
            UiBuilder.SetReference(machineView, "config", config);
            UiBuilder.SetReferences(machineView, "reels", reels);
            UiBuilder.SetReference(machineView, "paylineMarker", payline);
        }

        private static HudView CreateHud(Transform canvas)
        {
            RectTransform root = UiBuilder.CreateRect("HUD", canvas);
            UiBuilder.Stretch(root);

            const float panelX = 560f;
            Text credits = CreateInfoPanel(root, "CreditsPanel", "CREDITS", "1000", new Vector2(panelX, 300f));
            Text bet = CreateInfoPanel(root, "BetPanel", "BET", "10", new Vector2(panelX, 90f));
            Text lastWin = CreateInfoPanel(root, "LastWinPanel", "LAST WIN", "0", new Vector2(panelX, -120f));

            // Bet arrows sit on both sides of the bet panel.
            Button betDown = CreateArrowButton(root, "BetDownButton", "arrow_left", new Vector2(panelX - 290f, 90f));
            Button betUp = CreateArrowButton(root, "BetUpButton", "arrow_right", new Vector2(panelX + 290f, 90f));

            // SPIN uses the orange bar sprite as a tinted button.
            Button spin = UiBuilder.CreateTintButton(root, "SpinButton", LoadSprite("Assets/UI/panel_info_bar.png"),
                new Vector2(panelX, -320f), new Vector2(440f, 150f), Image.Type.Sliced, 1.4f);
            UiBuilder.CreateText(spin.transform, "Label", "SPIN", 72, Color.white, Vector2.zero, new Vector2(420f, 120f));

            Text status = UiBuilder.CreateText(root, "StatusText", "", 32, UiBuilder.Gold,
                new Vector2(panelX, -450f), new Vector2(760f, 60f));

            // The X button restarts the game (after confirmation).
            Button reset = UiBuilder.CreateSpriteButton(root, "RestartButton",
                LoadSprite("Assets/UI/Buttons/close_normal.png"), LoadSprite("Assets/UI/Buttons/close_highlight.png"),
                LoadSprite("Assets/UI/Buttons/close_pressed.png"), LoadSprite("Assets/UI/Buttons/close_disabled.png"),
                new Vector2(890f, 470f), new Vector2(80f, 80f));

            var hud = root.gameObject.AddComponent<HudView>();
            UiBuilder.SetReference(hud, "creditsText", credits);
            UiBuilder.SetReference(hud, "betText", bet);
            UiBuilder.SetReference(hud, "lastWinText", lastWin);
            UiBuilder.SetReference(hud, "statusText", status);
            UiBuilder.SetReference(hud, "betUpButton", betUp);
            UiBuilder.SetReference(hud, "betDownButton", betDown);
            UiBuilder.SetReference(hud, "spinButton", spin);
            UiBuilder.SetReference(hud, "resetButton", reset);
            return hud;
        }

        /// <summary>A dark rounded panel with a small caption on top and a large value underneath. Returns the value Text.</summary>
        private static Text CreateInfoPanel(Transform parent, string name, string caption, string initialValue, Vector2 position)
        {
            Image panel = UiBuilder.CreateImage(parent, name, LoadSprite("Assets/UI/panel_popup.png"), position,
                new Vector2(440f, 170f), false, Image.Type.Sliced, 2.2f);
            UiBuilder.CreateText(panel.transform, "Caption", caption, 28, UiBuilder.Gold,
                new Vector2(0f, 52f), new Vector2(400f, 40f));
            return UiBuilder.CreateText(panel.transform, "Value", initialValue, 72, Color.white,
                new Vector2(0f, -15f), new Vector2(400f, 100f));
        }

        private static Button CreateArrowButton(Transform parent, string name, string spritePrefix, Vector2 position)
        {
            string folder = "Assets/UI/Buttons/" + spritePrefix;
            return UiBuilder.CreateSpriteButton(parent, name,
                LoadSprite(folder + "_normal.png"), LoadSprite(folder + "_highlight.png"),
                LoadSprite(folder + "_pressed.png"), LoadSprite(folder + "_disabled.png"),
                position, new Vector2(90f, 90f));
        }

        private static AudioManager CreateAudio()
        {
            var go = new GameObject("Audio");
            var manager = go.AddComponent<AudioManager>();

            AudioSource effects = CreateSource(go.transform, "Effects");
            AudioSource loop = CreateSource(go.transform, "SpinLoop");
            UiBuilder.SetReference(manager, "effectsSource", effects);
            UiBuilder.SetReference(manager, "spinLoopSource", loop);

            UiBuilder.SetReference(manager, "leverPull", LoadClip("lever_pull"));
            UiBuilder.SetReference(manager, "reelSpinLoop", LoadClip("reel_spin"));
            UiBuilder.SetReference(manager, "reelStop", LoadClip("reel_stop"));
            UiBuilder.SetReference(manager, "win", LoadClip("win"));
            UiBuilder.SetReference(manager, "jackpot", LoadClip("jackpot"));
            UiBuilder.SetReference(manager, "lose", LoadClip("lose"));
            UiBuilder.SetReference(manager, "click", LoadClip("ui_click"));
            return manager;
        }

        private static AudioSource CreateSource(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private static AudioClip LoadClip(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/" + name + ".wav");
        }
    }
}
