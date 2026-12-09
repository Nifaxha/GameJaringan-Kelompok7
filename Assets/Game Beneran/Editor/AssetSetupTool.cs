using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace GameBeneran.EditorTools
{
    [InitializeOnLoad]
    public static class AssetSetupTool
    {
        private const string AutoRunPrefKey = "GameBeneran_AssetSetup_v1_Done";

        private const string PngFolder = "Assets/Game Beneran/Asset/Versi PNG";
        private const string BgBackPath = "Assets/Game Beneran/Asset/bgb.jpeg";
        private const string AnimFolder = "Assets/Game Beneran/Animations";
        private const string PlayerPrefabPath = "Assets/Game Beneran/Prefab/Player.prefab";
        private const string LeaderboardItemPrefabPath = "Assets/Game Beneran/Prefab/LeaderboardItemPrefab.prefab";
        private const string GameplayScenePath = "Assets/Game Beneran/Scenes/Gameplay.unity";
        private const string LoginScenePath = "Assets/Game Beneran/Scenes/Login.unity";
        private const string MainMenuScenePath = "Assets/Game Beneran/Scenes/Main Menu.unity";

        static AssetSetupTool()
        {
            if (!EditorPrefs.GetBool(AutoRunPrefKey, false))
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorPrefs.GetBool(AutoRunPrefKey, false))
                    {
                        EditorPrefs.SetBool(AutoRunPrefKey, true);
                        ApplyAllVisualAssets();
                    }
                };
            }
        }

        [MenuItem("Game Beneran/Apply Visual Assets")]
        public static void ApplyAllVisualAssets()
        {
            if (!Directory.Exists(AnimFolder))
            {
                Directory.CreateDirectory(AnimFolder);
                AssetDatabase.Refresh();
            }

            // 1. Load all sliced sprites
            var playerSprites = LoadSprites($"{PngFolder}/player.png");
            var laserSprites = LoadSprites($"{PngFolder}/laser.png");
            var deviceLaserSprites = LoadSprites($"{PngFolder}/device laser.png");
            var gateSprites = LoadSprites($"{PngFolder}/gate.png");
            var buttonSprites = LoadSprites($"{PngFolder}/button.png");
            var panelSprites = LoadSprites($"{PngFolder}/panel.png");
            var platformUtamaSprites = LoadSprites($"{PngFolder}/platform utama.png");
            var platformGerakSprites = LoadSprites($"{PngFolder}/platform gerak.png");
            var timerSprites = LoadSprites($"{PngFolder}/timer.png");
            var leaderboardSprites = LoadSprites($"{PngFolder}/leaderboard.png");
            var bgfSprites = LoadSprites($"{PngFolder}/bgf.png");
            var bgmSprites = LoadSprites($"{PngFolder}/bgm.png");
            var bgbSprites = LoadSprites(BgBackPath);

            // 2. Create Animations & Animator Controllers
            var playerController = BuildPlayerAnimator(playerSprites);
            var laserController = BuildLaserAnimator(laserSprites);
            var gateController = BuildGateAnimator(gateSprites);

            AssetDatabase.SaveAssets();

            // 3. Update Prefabs
            UpdatePlayerPrefab(playerSprites, playerController, panelSprites);
            UpdateLeaderboardItemPrefab();

            // 4. Remember active scene to restore at the end
            string activeScenePath = SceneManager.GetActiveScene().path;

            // 5. Update Scenes
            UpdateGameplayScene(
                bgbSprites.FirstOrDefault(),
                bgmSprites.FirstOrDefault(),
                bgfSprites,
                platformUtamaSprites.FirstOrDefault(),
                platformGerakSprites,
                laserSprites,
                deviceLaserSprites,
                laserController,
                gateSprites,
                gateController,
                timerSprites.FirstOrDefault(),
                panelSprites,
                buttonSprites
            );

            UpdateLoginScene(
                bgbSprites.FirstOrDefault(),
                bgmSprites.FirstOrDefault(),
                panelSprites,
                buttonSprites
            );

            UpdateMainMenuScene(
                bgbSprites.FirstOrDefault(),
                bgmSprites.FirstOrDefault(),
                panelSprites,
                buttonSprites,
                leaderboardSprites.FirstOrDefault()
            );

            if (!string.IsNullOrEmpty(activeScenePath) && File.Exists(activeScenePath))
            {
                EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AssetSetupTool] Berhasil mengganti seluruh asset visual, animasi, dan UI pada Player, LeaderboardItem, Gameplay, Login, dan Main Menu.");
        }

        private static List<Sprite> LoadSprites(string assetPath)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToList();
            // Sort by trailing _index if present
            sprites.Sort((a, b) =>
            {
                int idxA = ExtractTrailingIndex(a.name);
                int idxB = ExtractTrailingIndex(b.name);
                return idxA.CompareTo(idxB);
            });
            return sprites;
        }

        private static int ExtractTrailingIndex(string name)
        {
            int lastUnderscore = name.LastIndexOf('_');
            if (lastUnderscore >= 0 && int.TryParse(name.Substring(lastUnderscore + 1), out int idx))
                return idx;
            return 0;
        }

        // ==========================================
        // ANIMATIONS & ANIMATOR CONTROLLERS
        // ==========================================
        private static AnimatorController BuildPlayerAnimator(List<Sprite> sprites)
        {
            string controllerPath = $"{AnimFolder}/PlayerAnimator.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            // Row 1 Idle: 0..3 | Row 2 Run: 4..9 | Row 3 Jump: 10..13 | Row 5 Death: 18,19,21,24,23
            var idleFrames = PickIndices(sprites, 0, 1, 2, 3);
            var runFrames = PickIndices(sprites, 4, 5, 6, 7, 8, 9);
            var jumpFrames = PickIndices(sprites, 10, 11, 12, 13);
            var deathFrames = PickIndices(sprites, 18, 19, 21, 24, 23);

            var idleClip = CreateSpriteClip($"{AnimFolder}/Player_Idle.anim", idleFrames, 6f, true);
            var runClip = CreateSpriteClip($"{AnimFolder}/Player_Run.anim", runFrames, 10f, true);
            var jumpClip = CreateSpriteClip($"{AnimFolder}/Player_Jump.anim", jumpFrames, 8f, false);
            var deathClip = CreateSpriteClip($"{AnimFolder}/Player_Death.anim", deathFrames, 8f, false);

            var sm = controller.layers[0].stateMachine;
            var idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            var runState = sm.AddState("Run");
            runState.motion = runClip;

            var jumpState = sm.AddState("Jump");
            jumpState.motion = jumpClip;

            var deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            // Transitions
            var toRun = idleState.AddTransition(runState);
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            toRun.hasExitTime = false;
            toRun.duration = 0.05f;

            var toIdle = runState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.05f;

            var idleToJump = idleState.AddTransition(jumpState);
            idleToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            idleToJump.hasExitTime = false;
            idleToJump.duration = 0.05f;

            var runToJump = runState.AddTransition(jumpState);
            runToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            runToJump.hasExitTime = false;
            runToJump.duration = 0.05f;

            var jumpToIdle = jumpState.AddTransition(idleState);
            jumpToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            jumpToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            jumpToIdle.hasExitTime = false;
            jumpToIdle.duration = 0.05f;

            var jumpToRun = jumpState.AddTransition(runState);
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            jumpToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            jumpToRun.hasExitTime = false;
            jumpToRun.duration = 0.05f;

            var anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0, "Death");
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0f;

            return controller;
        }

        private static AnimatorController BuildLaserAnimator(List<Sprite> sprites)
        {
            string controllerPath = $"{AnimFolder}/LaserAnimator.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var activeClip = CreateSpriteClip($"{AnimFolder}/Laser_Active.anim", PickIndices(sprites, 0, 1, 2, 3), 12f, true);
            var sm = controller.layers[0].stateMachine;
            var state = sm.AddState("Active");
            state.motion = activeClip;
            sm.defaultState = state;
            return controller;
        }

        private static AnimatorController BuildGateAnimator(List<Sprite> sprites)
        {
            string controllerPath = $"{AnimFolder}/GateAnimator.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Open", AnimatorControllerParameterType.Bool);

            // Index 0 is a 12x7 speck; real frames are 1..5
            var closedClip = CreateSpriteClip($"{AnimFolder}/Gate_Closed.anim", PickIndices(sprites, 1), 1f, false);
            var openClip = CreateSpriteClip($"{AnimFolder}/Gate_Open.anim", PickIndices(sprites, 1, 2, 3, 4, 5), 10f, false);

            var sm = controller.layers[0].stateMachine;
            var closedState = sm.AddState("Closed");
            closedState.motion = closedClip;
            sm.defaultState = closedState;

            var openState = sm.AddState("Open");
            openState.motion = openClip;

            var t = closedState.AddTransition(openState);
            t.AddCondition(AnimatorConditionMode.If, 0, "Open");
            t.hasExitTime = false;
            t.duration = 0f;

            return controller;
        }

        private static List<Sprite> PickIndices(List<Sprite> source, params int[] indices)
        {
            var list = new List<Sprite>();
            foreach (int i in indices)
            {
                if (i >= 0 && i < source.Count) list.Add(source[i]);
            }
            return list;
        }

        private static AnimationClip CreateSpriteClip(string path, List<Sprite> frames, float fps, bool loop)
        {
            var clip = new AnimationClip { frameRate = fps };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keyframes = new ObjectReferenceKeyframe[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = frames[i]
                };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // ==========================================
        // PREFABS
        // ==========================================
        private static void UpdatePlayerPrefab(List<Sprite> playerSprites, AnimatorController controller, List<Sprite> panelSprites)
        {
            if (!File.Exists(PlayerPrefabPath)) return;
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

            var sr = root.GetComponent<SpriteRenderer>();
            if (sr != null && playerSprites.Count > 0)
            {
                sr.sprite = playerSprites[0];
                sr.color = Color.white;
                sr.sortingOrder = 10;
            }

            var anim = root.GetComponent<Animator>();
            if (anim == null) anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            root.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            var cap = root.GetComponent<CapsuleCollider2D>();
            if (cap != null)
            {
                cap.size = new Vector2(1.1f, 2.5f);
                cap.offset = Vector2.zero;
            }

            // Style HUD text on Player prefab
            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp.name.Contains("Timer") || tmp.name.Contains("Score"))
                {
                    tmp.color = new Color(0.55f, 1f, 0.65f, 1f);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void UpdateLeaderboardItemPrefab()
        {
            if (!File.Exists(LeaderboardItemPrefabPath)) return;
            var root = PrefabUtility.LoadPrefabContents(LeaderboardItemPrefabPath);

            var img = root.GetComponent<Image>();
            if (img != null)
            {
                img.color = new Color(0.06f, 0.14f, 0.10f, 0.78f);
            }

            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.color = new Color(0.75f, 1f, 0.78f, 1f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, LeaderboardItemPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ==========================================
        // GAMEPLAY SCENE
        // ==========================================
        private static void UpdateGameplayScene(
            Sprite bgBack, Sprite bgMid, List<Sprite> bgFore,
            Sprite platformUtama, List<Sprite> platformGerak,
            List<Sprite> laserSprites, List<Sprite> deviceLaserSprites, AnimatorController laserCtrl,
            List<Sprite> gateSprites, AnimatorController gateCtrl,
            Sprite timerSprite, List<Sprite> panelSprites, List<Sprite> buttonSprites)
        {
            var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            // 1. Background layers
            SetupGameplayBackground(bgBack, bgMid, bgFore);

            // 2. Floors & Platforms
            ReplaceWorldSpriteAndFit("Lantai", platformUtama, sortingOrder: 0, matchHeight: true);
            ReplaceWorldSpriteAndFit("Lantai (1)", platformUtama, sortingOrder: 0, matchHeight: true);
            if (platformGerak.Count > 1)
                ReplaceWorldSpriteAndFit("Platform", platformGerak[1], sortingOrder: 1, matchHeight: true);
            else if (platformGerak.Count > 0)
                ReplaceWorldSpriteAndFit("Platform", platformGerak[0], sortingOrder: 1, matchHeight: true);

            // 3. Lasers + Emitters
            if (laserSprites.Count > 0)
            {
                SetupLaserObject("Laser", laserSprites[0], laserCtrl, deviceLaserSprites);
                SetupLaserObject("Laser (1)", laserSprites[0], laserCtrl, deviceLaserSprites);
            }

            // 4. IronGate
            if (gateSprites.Count > 1)
            {
                var gateGo = FindInactiveOrActive("IronGate");
                if (gateGo != null)
                {
                    ReplaceWorldSpriteAndFit("IronGate", gateSprites[1], sortingOrder: 2, matchHeight: true);
                    var anim = gateGo.GetComponent<Animator>();
                    if (anim == null) anim = gateGo.AddComponent<Animator>();
                    anim.runtimeAnimatorController = gateCtrl;
                }
            }

            // 5. Gameplay UI
            StyleGameplayUI(timerSprite, panelSprites, buttonSprites);

            EditorSceneManager.SaveScene(scene);
        }

        private static void SetupGameplayBackground(Sprite bgBack, Sprite bgMid, List<Sprite> bgFore)
        {
            var existing = GameObject.Find("Environment_Background");
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject("Environment_Background");
            Vector3 center = Vector3.zero;
            var cam = Camera.main;
            if (cam != null) center = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

            if (bgBack != null)
            {
                var backGo = CreateBgSprite("BG_Back", root.transform, bgBack, center, -30, new Vector3(1.6f, 1.6f, 1f), Color.white);
            }
            if (bgMid != null)
            {
                CreateBgSprite("BG_Mid", root.transform, bgMid, center + new Vector3(0, -0.5f, 0), -20, new Vector3(1.4f, 1.4f, 1f), new Color(0.85f, 0.85f, 0.85f, 1f));
            }
            if (bgFore != null && bgFore.Count >= 2)
            {
                CreateBgSprite("BG_Fore_Top", root.transform, bgFore[0], center + new Vector3(0, 6.2f, 0), 20, new Vector3(1.4f, 1.4f, 1f), Color.white);
                CreateBgSprite("BG_Fore_Bottom", root.transform, bgFore[1], center + new Vector3(0, -6.2f, 0), 20, new Vector3(1.4f, 1.4f, 1f), Color.white);
            }
        }

        private static GameObject CreateBgSprite(string name, Transform parent, Sprite sprite, Vector3 pos, int sortingOrder, Vector3 scale, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
            return go;
        }

        private static void ReplaceWorldSpriteAndFit(string objName, Sprite newSprite, int sortingOrder, bool matchHeight)
        {
            if (newSprite == null) return;
            var go = GameObject.Find(objName);
            if (go == null) return;

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) return;

            Vector2 origWorldSize = sr.bounds.size;
            if (origWorldSize.x < 0.01f) origWorldSize = new Vector2(go.transform.localScale.x, go.transform.localScale.y);

            sr.sprite = newSprite;
            sr.color = Color.white;
            sr.sortingOrder = sortingOrder;

            Vector2 spriteSize = newSprite.bounds.size;
            float scaleX = origWorldSize.x / Mathf.Max(0.01f, spriteSize.x);
            float scaleY = matchHeight ? (origWorldSize.y / Mathf.Max(0.01f, spriteSize.y)) : scaleX;

            sr.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            var box = sr.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = spriteSize;
                box.offset = Vector2.zero;
            }
        }

        private static void SetupLaserObject(string objName, Sprite laserSprite, AnimatorController laserCtrl, List<Sprite> deviceSprites)
        {
            var go = GameObject.Find(objName);
            if (go == null) return;

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) return;

            Vector2 origWorldSize = sr.bounds.size;
            if (origWorldSize.x < 0.01f) origWorldSize = new Vector2(go.transform.localScale.x, go.transform.localScale.y);

            sr.sprite = laserSprite;
            sr.color = Color.white;
            sr.sortingOrder = 5;

            Vector2 spriteSize = laserSprite.bounds.size;
            float scaleX = origWorldSize.x / Mathf.Max(0.01f, spriteSize.x);
            float targetH = Mathf.Max(origWorldSize.y, 0.5f);
            float scaleY = targetH / Mathf.Max(0.01f, spriteSize.y);
            sr.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            var box = sr.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = spriteSize;
                box.offset = Vector2.zero;
            }

            var anim = sr.GetComponent<Animator>();
            if (anim == null) anim = sr.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = laserCtrl;

            // Add emitter visual on left side if not already added
            if (deviceSprites != null && deviceSprites.Count > 0)
            {
                var emitterT = go.transform.Find("LaserEmitter");
                if (emitterT != null) Object.DestroyImmediate(emitterT.gameObject);

                var emitterGo = new GameObject("LaserEmitter");
                emitterGo.transform.SetParent(go.transform);
                emitterGo.transform.localPosition = new Vector3(-spriteSize.x * 0.5f, 0f, 0f);
                emitterGo.transform.localScale = new Vector3(0.12f / Mathf.Max(0.01f, scaleX), 0.12f / Mathf.Max(0.01f, scaleY), 1f);
                var esr = emitterGo.AddComponent<SpriteRenderer>();
                esr.sprite = deviceSprites.Count > 1 ? deviceSprites[1] : deviceSprites[0];
                esr.sortingOrder = 6;
            }
        }

        private static void StyleGameplayUI(Sprite timerSprite, List<Sprite> panelSprites, List<Sprite> buttonSprites)
        {
            // GlobalTimerText frame
            var timerTextGo = FindInactiveOrActive("GlobalTimerText");
            if (timerTextGo != null && timerSprite != null)
            {
                var tmp = timerTextGo.GetComponent<TMP_Text>();
                if (tmp != null) tmp.color = new Color(0.45f, 1f, 0.55f, 1f);

                var parent = timerTextGo.transform.parent;
                if (parent != null && parent.Find("TimerFrame") == null)
                {
                    var frameGo = new GameObject("TimerFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    frameGo.transform.SetParent(parent, false);
                    frameGo.transform.SetSiblingIndex(timerTextGo.transform.GetSiblingIndex());
                    var rt = frameGo.GetComponent<RectTransform>();
                    var textRt = timerTextGo.GetComponent<RectTransform>();
                    rt.anchorMin = textRt.anchorMin;
                    rt.anchorMax = textRt.anchorMax;
                    rt.anchoredPosition = textRt.anchoredPosition;
                    rt.sizeDelta = new Vector2(360f, 110f);
                    var img = frameGo.GetComponent<Image>();
                    img.sprite = timerSprite;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
            }

            // TerminalPanel & GameOverPanel (use dark industrial panel_1)
            Sprite darkPanel = panelSprites.Count > 1 ? panelSprites[1] : panelSprites.FirstOrDefault();
            ApplyImageSprite("TerminalPanel", darkPanel, false, new Color(1f, 1f, 1f, 0.96f));
            ApplyImageSprite("GameOverPanel", darkPanel, false, new Color(1f, 1f, 1f, 0.96f));

            // CommandInput dark terminal look
            var cmdInput = FindInactiveOrActive("CommandInput");
            if (cmdInput != null)
            {
                var img = cmdInput.GetComponent<Image>();
                if (img != null) img.color = new Color(0.05f, 0.12f, 0.08f, 0.95f);
            }

            // Buttons in GameOverPanel
            ApplyButtonSprites("RestartButton", buttonSprites, 0, 1, 2, Color.black); // Yellow
            ApplyButtonSprites("MainMenuButton", buttonSprites, 6, 7, 8, Color.white); // Red
        }

        // ==========================================
        // LOGIN SCENE
        // ==========================================
        private static void UpdateLoginScene(Sprite bgBack, Sprite bgMid, List<Sprite> panelSprites, List<Sprite> buttonSprites)
        {
            var scene = EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Single);

            EnsureCanvasBackdrop(bgBack, bgMid);

            // LoginPanel -> CRT Beige (panel_0)
            if (panelSprites.Count > 0)
            {
                ApplyImageSprite("LoginPanel", panelSprites[0], true, Color.white);
            }

            // Input fields dark green CRT tint
            foreach (string inputName in new[] { "UsernameInput", "PasswordInput" })
            {
                var go = FindInactiveOrActive(inputName);
                if (go != null)
                {
                    var img = go.GetComponent<Image>();
                    if (img != null) img.color = new Color(0.08f, 0.16f, 0.11f, 0.95f);
                    foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true))
                    {
                        tmp.color = new Color(0.72f, 1f, 0.78f, 1f);
                    }
                }
            }

            ApplyButtonSprites("LoginButton", buttonSprites, 0, 1, 2, Color.black);        // Yellow
            ApplyButtonSprites("RegisterButton ", buttonSprites, 3, 4, 5, Color.white);    // Dark Green

            EditorSceneManager.SaveScene(scene);
        }

        // ==========================================
        // MAIN MENU SCENE
        // ==========================================
        private static void UpdateMainMenuScene(Sprite bgBack, Sprite bgMid, List<Sprite> panelSprites, List<Sprite> buttonSprites, Sprite leaderboardSprite)
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            EnsureCanvasBackdrop(bgBack, bgMid);

            // MainMenu_Panel -> CRT Beige (panel_0)
            if (panelSprites.Count > 0)
            {
                ApplyImageSprite("MainMenu_Panel", panelSprites[0], true, Color.white);
            }

            // LeaderboardPanel -> leaderboard.png
            if (leaderboardSprite != null)
            {
                ApplyImageSprite("LeaderboardPanel", leaderboardSprite, true, Color.white);
            }

            // Buttons
            ApplyButtonSprites("HostButton", buttonSprites, 0, 1, 2, Color.black);         // Yellow
            ApplyButtonSprites("ClientButton ", buttonSprites, 3, 4, 5, Color.white);      // Dark Green
            ApplyButtonSprites("LEADERBOARDButton", buttonSprites, 3, 4, 5, Color.white);  // Dark Green
            ApplyButtonSprites("RefreshButton", buttonSprites, 3, 4, 5, Color.white);      // Dark Green
            ApplyButtonSprites("CloseButton", buttonSprites, 6, 7, 8, Color.white);        // Red

            EditorSceneManager.SaveScene(scene);
        }

        // ==========================================
        // UI HELPERS
        // ==========================================
        private static void EnsureCanvasBackdrop(Sprite bgBack, Sprite bgMid)
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            var oldBg = canvas.transform.Find("UI_Backdrop");
            if (oldBg != null) Object.DestroyImmediate(oldBg.gameObject);

            var backdrop = new GameObject("UI_Backdrop", typeof(RectTransform));
            backdrop.transform.SetParent(canvas.transform, false);
            backdrop.transform.SetAsFirstSibling();

            var rt = backdrop.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (bgBack != null)
            {
                CreateFullscreenUIImage("Backdrop_Back", backdrop.transform, bgBack, Color.white);
            }
            if (bgMid != null)
            {
                CreateFullscreenUIImage("Backdrop_Mid", backdrop.transform, bgMid, new Color(0.65f, 0.65f, 0.65f, 0.85f));
            }
        }

        private static void CreateFullscreenUIImage(string name, Transform parent, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = false;
            img.raycastTarget = false;
        }

        private static void ApplyImageSprite(string objName, Sprite sprite, bool preserveAspect, Color color)
        {
            if (sprite == null) return;
            var go = FindInactiveOrActive(objName);
            if (go == null) return;
            var img = go.GetComponent<Image>();
            if (img == null) return;
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            img.color = color;
        }

        private static void ApplyButtonSprites(string objName, List<Sprite> buttonSprites, int normalIdx, int hoverIdx, int pressedIdx, Color textColor)
        {
            if (buttonSprites == null || buttonSprites.Count <= pressedIdx) return;
            var go = FindInactiveOrActive(objName);
            if (go == null) return;

            var img = go.GetComponent<Image>();
            var btn = go.GetComponent<Button>();
            if (img != null)
            {
                img.sprite = buttonSprites[normalIdx];
                img.preserveAspect = true;
                img.color = Color.white;
            }
            if (btn != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = buttonSprites[hoverIdx],
                    pressedSprite = buttonSprites[pressedIdx],
                    selectedSprite = buttonSprites[hoverIdx]
                };
            }

            foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.color = textColor;
            }
        }

        private static GameObject FindInactiveOrActive(string name)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.scene.IsValid() && go.name == name)
                    return go;
            }
            return null;
        }
    }
}
