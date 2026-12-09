using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameBeneran.EditorTools
{
    [InitializeOnLoad]
    public static class LevelBuilderTool
    {
        private const string AutoRunPrefKey = "GameBeneran_Levels23_v1_Done";

        private const string Level1Path = "Assets/Game Beneran/Scenes/Gameplay.unity";
        private const string Level2Path = "Assets/Game Beneran/Scenes/Gameplay_Level2.unity";
        private const string Level3Path = "Assets/Game Beneran/Scenes/Gameplay_Level3.unity";

        static LevelBuilderTool()
        {
            if (!EditorPrefs.GetBool(AutoRunPrefKey, false))
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorPrefs.GetBool(AutoRunPrefKey, false))
                    {
                        EditorPrefs.SetBool(AutoRunPrefKey, true);
                        BuildLevels2And3();
                    }
                };
            }
        }

        [MenuItem("Game Beneran/Build Level 2 & 3")]
        public static void BuildLevels2And3()
        {
            if (!File.Exists(Level1Path))
            {
                Debug.LogError($"[LevelBuilderTool] Tidak menemukan {Level1Path}");
                return;
            }

            string prevScene = SceneManager.GetActiveScene().path;

            // 1. Set nextLevelSceneName on Level 1
            var s1 = EditorSceneManager.OpenScene(Level1Path, OpenSceneMode.Single);
            SetNextLevelName("Gameplay_Level2");
            EditorSceneManager.SaveScene(s1);

            // 2. Clone Level 1 -> Level 2 & Level 3
            CopySceneAsset(Level1Path, Level2Path);
            CopySceneAsset(Level1Path, Level3Path);
            AssetDatabase.Refresh();

            // 3. Configure Level 2
            BuildLevel2();

            // 4. Configure Level 3
            BuildLevel3();

            // 5. Register in Build Settings
            EnsureScenesInBuildSettings(new[] { Level2Path, Level3Path });

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[LevelBuilderTool] Level 2 (Gameplay_Level2) dan Level 3 (Gameplay_Level3) berhasil dibuat & didaftarkan di Build Settings!");
        }

        private static void CopySceneAsset(string src, string dst)
        {
            if (File.Exists(dst)) AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(src, dst);
        }

        private static void SetNextLevelName(string nextName)
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm == null) return;
            var so = new SerializedObject(gm);
            var prop = so.FindProperty("nextLevelSceneName");
            if (prop != null)
            {
                prop.stringValue = nextName;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ==========================================
        // LEVEL 2: SECTOR 02 - LASER GRID & HOLOGRAM GAP
        // ==========================================
        private static void BuildLevel2()
        {
            var scene = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Single);
            SetNextLevelName("Gameplay_Level3");

            // Templates from Level 1
            var floorTpl = GameObject.Find("Lantai");
            var extraFloor = GameObject.Find("Lantai (1)");
            var platTpl = GameObject.Find("Platform");
            var laserTpl = GameObject.Find("Laser");
            var extraLaser = GameObject.Find("Laser (1)");
            var gateTpl = GameObject.Find("IronGate");
            var mainframe = GameObject.Find("Mainframe");

            if (extraFloor != null) Object.DestroyImmediate(extraFloor);
            if (extraLaser != null) Object.DestroyImmediate(extraLaser);

            ExtendBackground(new float[] { 0f, 36f });

            // Section 1: Start Floor + Laser 1
            if (floorTpl != null)
            {
                floorTpl.name = "Lantai_Start";
                floorTpl.transform.position = new Vector3(-2f, -3.5f, 0f);
                SetWorldWidth(floorTpl, 18f);
            }
            if (laserTpl != null)
            {
                laserTpl.name = "Laser_1";
                laserTpl.transform.position = new Vector3(3.5f, -1.5f, 0f);
            }

            // Section 2: Hologram Bridge across pit (X = 7 to 18)
            if (platTpl != null)
            {
                platTpl.name = "HologramPlatform_1";
                platTpl.transform.position = new Vector3(10f, -1.8f, 0f);

                var p2 = Object.Instantiate(platTpl, platTpl.transform.parent);
                p2.name = "HologramPlatform_2";
                p2.transform.position = new Vector3(15f, -0.3f, 0f);
            }

            // Section 3: Mid Elevated Deck + Gate + Laser 2
            if (floorTpl != null)
            {
                var fMid = Object.Instantiate(floorTpl, floorTpl.transform.parent);
                fMid.name = "Lantai_Mid";
                fMid.transform.position = new Vector3(23.5f, 0.2f, 0f);
                SetWorldWidth(fMid, 13f);
            }
            if (gateTpl != null)
            {
                gateTpl.name = "IronGate_1";
                gateTpl.transform.position = new Vector3(24f, 2.3f, 0f);
            }
            if (laserTpl != null)
            {
                var l2 = Object.Instantiate(laserTpl, laserTpl.transform.parent);
                l2.name = "Laser_2";
                l2.transform.position = new Vector3(28f, 2.0f, 0f);
            }

            // Section 4: End Deck + Mainframe
            if (floorTpl != null)
            {
                var fEnd = Object.Instantiate(floorTpl, floorTpl.transform.parent);
                fEnd.name = "Lantai_End";
                fEnd.transform.position = new Vector3(37f, 0.8f, 0f);
                SetWorldWidth(fEnd, 11f);
            }
            if (mainframe != null)
            {
                mainframe.transform.position = new Vector3(40f, 2.6f, 0f);
            }

            EditorSceneManager.SaveScene(scene);
        }

        // ==========================================
        // LEVEL 3: SECTOR 03 - THE MAINFRAME CORE
        // ==========================================
        private static void BuildLevel3()
        {
            var scene = EditorSceneManager.OpenScene(Level3Path, OpenSceneMode.Single);
            SetNextLevelName(""); // Final level

            var floorTpl = GameObject.Find("Lantai");
            var extraFloor = GameObject.Find("Lantai (1)");
            var platTpl = GameObject.Find("Platform");
            var laserTpl = GameObject.Find("Laser");
            var extraLaser = GameObject.Find("Laser (1)");
            var gateTpl = GameObject.Find("IronGate");
            var mainframe = GameObject.Find("Mainframe");

            if (extraFloor != null) Object.DestroyImmediate(extraFloor);
            if (extraLaser != null) Object.DestroyImmediate(extraLaser);

            ExtendBackground(new float[] { 0f, 36f, 72f });

            // Section 1: Start Floor + Double Laser Gauntlet
            if (floorTpl != null)
            {
                floorTpl.name = "Lantai_Start";
                floorTpl.transform.position = new Vector3(-3f, -3.5f, 0f);
                SetWorldWidth(floorTpl, 16f);
            }
            if (laserTpl != null)
            {
                laserTpl.name = "Laser_1";
                laserTpl.transform.position = new Vector3(-0.5f, -1.5f, 0f);

                var l2 = Object.Instantiate(laserTpl, laserTpl.transform.parent);
                l2.name = "Laser_2";
                l2.transform.position = new Vector3(3.5f, -0.6f, 0f);
            }

            // Section 2: Ascending Hologram Staircase
            if (platTpl != null)
            {
                platTpl.name = "HologramPlatform_1";
                platTpl.transform.position = new Vector3(8.5f, -1.8f, 0f);

                var p2 = Object.Instantiate(platTpl, platTpl.transform.parent);
                p2.name = "HologramPlatform_2";
                p2.transform.position = new Vector3(13.5f, 0.0f, 0f);

                var p3 = Object.Instantiate(platTpl, platTpl.transform.parent);
                p3.name = "HologramPlatform_3";
                p3.transform.position = new Vector3(18.5f, 1.8f, 0f);
            }

            // Section 3: Upper Security Corridor (Gate 1 -> Laser 3 -> Gate 2)
            if (floorTpl != null)
            {
                var fUpper = Object.Instantiate(floorTpl, floorTpl.transform.parent);
                fUpper.name = "Lantai_Upper";
                fUpper.transform.position = new Vector3(27.5f, 2.0f, 0f);
                SetWorldWidth(fUpper, 15f);
            }
            if (gateTpl != null)
            {
                gateTpl.name = "IronGate_1";
                gateTpl.transform.position = new Vector3(23f, 4.1f, 0f);

                var g2 = Object.Instantiate(gateTpl, gateTpl.transform.parent);
                g2.name = "IronGate_2";
                g2.transform.position = new Vector3(32f, 4.1f, 0f);
            }
            if (laserTpl != null)
            {
                var l3 = Object.Instantiate(laserTpl, laserTpl.transform.parent);
                l3.name = "Laser_3";
                l3.transform.position = new Vector3(27.5f, 3.8f, 0f);
            }

            // Section 4: Final Leap + Core Laser + Mainframe
            if (platTpl != null)
            {
                var p4 = Object.Instantiate(platTpl, platTpl.transform.parent);
                p4.name = "HologramPlatform_4";
                p4.transform.position = new Vector3(38.5f, 2.3f, 0f);
            }
            if (floorTpl != null)
            {
                var fCore = Object.Instantiate(floorTpl, floorTpl.transform.parent);
                fCore.name = "Lantai_Core";
                fCore.transform.position = new Vector3(47f, 2.5f, 0f);
                SetWorldWidth(fCore, 12f);
            }
            if (laserTpl != null)
            {
                var l4 = Object.Instantiate(laserTpl, laserTpl.transform.parent);
                l4.name = "Laser_4";
                l4.transform.position = new Vector3(44.5f, 4.3f, 0f);
            }
            if (mainframe != null)
            {
                mainframe.transform.position = new Vector3(50.5f, 4.3f, 0f);
            }

            EditorSceneManager.SaveScene(scene);
        }

        private static void ExtendBackground(float[] xOffsets)
        {
            var bgRoot = GameObject.Find("Environment_Background");
            if (bgRoot == null) return;

            for (int i = 1; i < xOffsets.Length; i++)
            {
                var clone = Object.Instantiate(bgRoot, bgRoot.transform.parent);
                clone.name = $"Environment_Background_{i}";
                clone.transform.position = bgRoot.transform.position + new Vector3(xOffsets[i], 0f, 0f);
            }
        }

        private static void SetWorldWidth(GameObject go, float targetWidth)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;
            float spriteWidth = sr.sprite.bounds.size.x;
            if (spriteWidth <= 0.01f) return;
            var s = go.transform.localScale;
            s.x = targetWidth / spriteWidth;
            go.transform.localScale = s;
        }

        private static void EnsureScenesInBuildSettings(string[] scenePaths)
        {
            var list = EditorBuildSettings.scenes.ToList();
            foreach (string path in scenePaths)
            {
                if (!list.Any(s => s.path == path))
                {
                    list.Add(new EditorBuildSettingsScene(path, true));
                }
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
