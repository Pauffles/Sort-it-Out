using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Organizes Assets/Levels/ and redesigns the Robbery Bob-style House-to-House Neighborhood Map:
    /// 1. Creates Assets/Levels/ folder.
    /// 2. Safely moves/renames Assets/Scenes/SampleScene.unity -> Assets/Levels/Level 1 - Paul's House.unity
    ///    (preserving its GUID and leaving the map/contents 100% untouched).
    /// 3. Adds the Test Area as Assets/Levels/Tutorial.unity (stage 1 — must be cleared to unlock Level 1).
    /// 4. Paints a Robbery Bob house-to-house neighborhood street map (Tutorial -> Paul's -> MJ's -> Benggg's -> Adrianne's).
    /// 5. Rebuilds Assets/Scenes/LevelSelect.unity with all 5 house nodes, 0-3 stars each, 5-second Briefing,
    ///    and updates Build Settings cleanly.
    /// </summary>
    [InitializeOnLoad]
    public static class NeighborhoodLevelsBuilder
    {
        private const string LevelsFolder = "Assets/Levels";
        private const string OldSampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string Level1ScenePath = "Assets/Levels/Level 1 - Paul's House.unity";
        private const string TutorialScenePath = "Assets/Levels/Tutorial.unity";
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ShopScenePath = "Assets/Scenes/PowerupsShop.unity";
        private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string BlackScenePath = "Assets/Scenes/Black.unity";

        private const string MapArtFolder = "Assets/Interaction/Sprites/Menu";
        private const string MapArtPath = MapArtFolder + "/house_to_house_map.png";
        private const string MapPinPath = MapArtFolder + "/map_pin.png";
        private const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        private const string StarFilledPath = "Assets/Interaction/Sprites/Sorting/star_filled.png";
        private const string StarEmptyPath = "Assets/Interaction/Sprites/Sorting/star_empty.png";
        private const string LockIconPath = "Assets/Interaction/Sprites/Sorting/icon_lock.png";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string AutoBuildPrefKey = "SortItOut_HouseToHouseLevelsBuilt_v1";

        private static readonly Color32 Ink = new Color32(34, 28, 26, 255);

        static NeighborhoodLevelsBuilder()
        {
            if (Application.isBatchMode) return;
            if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty && (active.path == OldSampleScenePath || active.path == Level1ScenePath))
                {
                    Debug.Log("[NeighborhoodLevelsBuilder] Scripts compiled! Save your open Level 1 scene, then run 'Tools > Sort It Out > Setup Levels Folder & House-to-House Map'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Setup Levels Folder & House-to-House Map")]
        public static void BuildAll()
        {
            // 1. Create Assets/Levels folder
            if (!AssetDatabase.IsValidFolder(LevelsFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Levels");
            }

            // 2. Safely move/rename SampleScene.unity -> Assets/Levels/Level 1 - Paul's House.unity (contents untouched!)
            if (File.Exists(OldSampleScenePath) && !File.Exists(Level1ScenePath))
            {
                // Make sure SampleScene is not the active scene during MoveAsset
                if (SceneManager.GetActiveScene().path == OldSampleScenePath && File.Exists(MainMenuScenePath))
                {
                    EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
                }

                string moveErr = AssetDatabase.MoveAsset(OldSampleScenePath, Level1ScenePath);
                if (!string.IsNullOrEmpty(moveErr))
                {
                    Debug.LogError("[NeighborhoodLevelsBuilder] Failed to move SampleScene: " + moveErr);
                }
                else
                {
                    Debug.Log("[NeighborhoodLevelsBuilder] Moved SampleScene.unity -> Assets/Levels/Level 1 - Paul's House.unity (contents untouched).");
                }
            }

            // 3. Create Assets/Levels/Tutorial.unity from the Test Area (Interaction.unity)
            SetupTutorialSceneInLevelsFolder();

            // 4. Generate the Robbery Bob House-to-House Neighborhood Map sprite
            Sprite mapSprite = GenerateHouseToHouseMapSprite();
            Sprite mapPin = AssetDatabase.LoadAssetAtPath<Sprite>(MapPinPath);
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            Sprite starFilled = AssetDatabase.LoadAssetAtPath<Sprite>(StarFilledPath);
            Sprite starEmpty = AssetDatabase.LoadAssetAtPath<Sprite>(StarEmptyPath);
            Sprite lockIcon = AssetDatabase.LoadAssetAtPath<Sprite>(LockIconPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            // 5. Rebuild Assets/Scenes/LevelSelect.unity with all 5 house-to-house nodes
            BuildHouseToHouseLevelSelectScene(mapSprite, mapPin, whiteSprite, starFilled, starEmpty, lockIcon, font);

            // 6. Update Build Settings cleanly
            EnsureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(LevelSelectScenePath, OpenSceneMode.Single);
            Debug.Log("[NeighborhoodLevelsBuilder] Created Assets/Levels/ (Tutorial + Level 1 - Paul's House) and rebuilt House-to-House Neighborhood Map!");
        }

        // ---------------- 1. TUTORIAL SCENE IN ASSETS/LEVELS/ ----------------

        private static void SetupTutorialSceneInLevelsFolder()
        {
            if (File.Exists(InteractionScenePath))
            {
                if (File.Exists(TutorialScenePath))
                {
                    AssetDatabase.DeleteAsset(TutorialScenePath);
                }
                AssetDatabase.CopyAsset(InteractionScenePath, TutorialScenePath);
                AssetDatabase.Refresh();
            }

            if (!File.Exists(TutorialScenePath)) return;

            Scene tutScene = EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
            LevelCollectionTimer timer = Object.FindFirstObjectByType<LevelCollectionTimer>();
            if (timer != null)
            {
                SerializedObject so = new SerializedObject(timer);
                so.FindProperty("levelIndex").intValue = 1; // 1 = Tutorial (completing unlocks 2 = Level 1: Paul's House!)
                so.FindProperty("replaySceneNameOverride").stringValue = "Tutorial";
                so.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
                so.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(tutScene);
            EditorSceneManager.SaveScene(tutScene, TutorialScenePath);
        }

        // ---------------- 2. ROBBERY BOB HOUSE-TO-HOUSE MAP ART (640x360) ----------------

        private static Sprite GenerateHouseToHouseMapSprite()
        {
            Directory.CreateDirectory(MapArtFolder);
            Texture2D tex = PaintHouseToHouseNeighborhood(640, 360);
            File.WriteAllBytes(MapArtPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.Refresh();

            TextureImporter ti = AssetImporter.GetAtPath(MapArtPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.spritePixelsToUnits = 16f;
                ti.wrapMode = TextureWrapMode.Clamp;

                TextureImporterSettings st = new TextureImporterSettings();
                ti.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect;
                st.spriteAlignment = (int)SpriteAlignment.Center;
                ti.SetTextureSettings(st);
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(MapArtPath);
        }

        private static Texture2D PaintHouseToHouseNeighborhood(int w, int h)
        {
            Color32 lawn = new Color32(132, 178, 98, 255);
            Color32 lawnDark = new Color32(118, 162, 86, 255);
            Color32 sidewalk = new Color32(216, 208, 190, 255);
            Color32 road = new Color32(76, 80, 88, 255);
            Color32 roadDash = new Color32(242, 214, 118, 255);
            Color32 driveway = new Color32(194, 188, 176, 255);
            Color32 fence = new Color32(236, 232, 222, 255);
            Color32 trailGold = new Color32(254, 224, 82, 255);

            Texture2D t = NewTex(w, h, lawn);
            System.Random rng = new System.Random(2026);
            for (int i = 0; i < 900; i++)
            {
                Rect(t, rng.Next(0, w - 4), rng.Next(0, h - 3), 4, 2, lawnDark);
            }

            // Main curved residential neighborhood street running left -> right across the middle
            for (int x = 0; x < w; x++)
            {
                float wave = Mathf.Sin((x / (float)w) * Mathf.PI * 2f) * 14f;
                int roadCenterY = Mathf.RoundToInt(h * 0.49f + wave);
                Rect(t, x, roadCenterY - 26, 1, 52, sidewalk);
                Rect(t, x, roadCenterY - 19, 1, 38, road);
                if ((x / 12) % 2 == 0)
                {
                    Rect(t, x, roadCenterY - 1, 1, 3, roadDash);
                }
            }

            // 5 House Lot positions matching the exact 5 Level Nodes!
            // Normalized centers:
            // 0: Tutorial         (0.11, 0.30) -> South-West yard
            // 1: Paul's House     (0.30, 0.67) -> North-West house
            // 2: MJ's House       (0.50, 0.30) -> South-Center house
            // 3: Benggg's House   (0.70, 0.67) -> North-East house
            // 4: Adrianne's House (0.89, 0.30) -> South-East corner house
            Vector2[] houseCenters =
            {
                new Vector2(w * 0.11f, h * 0.30f),
                new Vector2(w * 0.30f, h * 0.67f),
                new Vector2(w * 0.50f, h * 0.30f),
                new Vector2(w * 0.70f, h * 0.67f),
                new Vector2(w * 0.89f, h * 0.30f)
            };

            // Draw driveways connecting every house lot straight onto the residential street
            for (int i = 0; i < houseCenters.Length; i++)
            {
                int cx = Mathf.RoundToInt(houseCenters[i].x);
                int cy = Mathf.RoundToInt(houseCenters[i].y);
                bool isNorth = (i % 2 == 1);
                int roadY = Mathf.RoundToInt(h * 0.49f + Mathf.Sin((cx / (float)w) * Mathf.PI * 2f) * 14f);

                // Driveway paving
                int yMin = isNorth ? roadY + 18 : cy + 16;
                int yMax = isNorth ? cy - 16 : roadY - 18;
                Rect(t, cx - 10, Mathf.Min(yMin, yMax), 20, Mathf.Abs(yMax - yMin) + 8, driveway);

                // Yard lawn border / picket fence accents
                Rect(t, cx - 48, cy - 36, 96, 2, fence);
                Rect(t, cx - 48, cy + 34, 96, 2, fence);
                Rect(t, cx - 48, cy - 36, 2, 72, fence);
                Rect(t, cx + 46, cy - 36, 2, 72, fence);
            }

            // Paint the 5 distinct Top-Down Houses!
            // 0. Tutorial Starter Cottage (Green trim + trash bin yard)
            DrawHouse(t, Mathf.RoundToInt(houseCenters[0].x), Mathf.RoundToInt(houseCenters[0].y), 66, 46,
                new Color32(114, 152, 84, 255), new Color32(84, 118, 62, 255), new Color32(236, 228, 206, 255));
            // 1. Level 1: Paul's House (Warm brown family house)
            DrawHouse(t, Mathf.RoundToInt(houseCenters[1].x), Mathf.RoundToInt(houseCenters[1].y), 78, 52,
                new Color32(168, 108, 62, 255), new Color32(128, 78, 42, 255), new Color32(244, 238, 224, 255));
            // 2. Level 2: MJ's House (Modern slate-teal roof)
            DrawHouse(t, Mathf.RoundToInt(houseCenters[2].x), Mathf.RoundToInt(houseCenters[2].y), 78, 52,
                new Color32(68, 134, 154, 255), new Color32(46, 98, 118, 255), new Color32(236, 240, 244, 255));
            // 3. Level 3: Benggg's House (Cheerful terracotta red roof)
            DrawHouse(t, Mathf.RoundToInt(houseCenters[3].x), Mathf.RoundToInt(houseCenters[3].y), 80, 54,
                new Color32(192, 82, 68, 255), new Color32(148, 58, 48, 255), new Color32(246, 236, 218, 255));
            // 4. Level 4: Adrianne's House (Grand royal plum corner home)
            DrawHouse(t, Mathf.RoundToInt(houseCenters[4].x), Mathf.RoundToInt(houseCenters[4].y), 82, 54,
                new Color32(124, 78, 154, 255), new Color32(90, 54, 118, 255), new Color32(246, 242, 234, 255));

            // Lush neighborhood trees & bushes framing the yards
            Vector2Int[] trees =
            {
                new Vector2Int(26, 244), new Vector2Int(94, 260), new Vector2Int(134, 100),
                new Vector2Int(246, 282), new Vector2Int(268, 86), new Vector2Int(382, 264),
                new Vector2Int(390, 96), new Vector2Int(512, 276), new Vector2Int(516, 86),
                new Vector2Int(610, 252), new Vector2Int(614, 116), new Vector2Int(22, 92)
            };
            foreach (Vector2Int p in trees)
            {
                Circle(t, p.x + 2, p.y - 2, 10, new Color32(0, 0, 0, 50));
                Circle(t, p.x, p.y, 10, new Color32(58, 108, 50, 255));
                Circle(t, p.x - 2, p.y + 2, 6, new Color32(94, 154, 74, 255));
            }

            // Robbery Bob golden dotted stealth trail going HOUSE-TO-HOUSE across the street!
            for (int i = 0; i < houseCenters.Length - 1; i++)
            {
                Vector2 a = houseCenters[i];
                Vector2 b = houseCenters[i + 1];
                Vector2 ctrl = new Vector2((a.x + b.x) * 0.5f, h * 0.49f);
                DrawDottedRoute(t, a, ctrl, b, trailGold);
            }

            // Subtle top/bottom vignette so Header and Star Trays pop cleanly
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float ny = (y / (float)h) * 2f - 1f;
                    float vig = Mathf.Clamp01((ny * ny) - 0.55f);
                    if (vig > 0f)
                    {
                        Color c = t.GetPixel(x, y);
                        t.SetPixel(x, y, Color.Lerp(c, new Color(0.08f, 0.10f, 0.14f, 1f), vig * 0.55f));
                    }
                }
            }

            t.Apply();
            return t;
        }

        private static void DrawHouse(Texture2D t, int cx, int cy, int w, int h, Color32 roofMain, Color32 roofDark, Color32 wall)
        {
            int x0 = cx - w / 2;
            int y0 = cy - h / 2;

            // Drop shadow
            Rect(t, x0 + 4, y0 - 4, w, h, new Color32(0, 0, 0, 62));
            // Wall trim peek at bottom
            Rect(t, x0 + 3, y0, w - 6, 8, wall);
            // Pitched Roof (two halves + crisp ridge)
            Rect(t, x0, y0 + 6, w, h - 6, roofMain);
            Rect(t, x0, y0 + 6, w, (h - 6) / 2, roofDark);
            Rect(t, x0 + 2, y0 + 6 + (h - 6) / 2 - 1, w - 4, 3, new Color32(236, 230, 216, 175));
            // Cute chimney
            Rect(t, x0 + w - 14, y0 + h - 14, 8, 8, new Color32(138, 82, 66, 255));
            Rect(t, x0 + w - 12, y0 + h - 12, 4, 4, new Color32(48, 42, 40, 255));
            // Crisp dark border
            Rect(t, x0, y0, w, 2, Ink);
            Rect(t, x0, y0 + h - 2, w, 2, Ink);
            Rect(t, x0, y0, 2, h, Ink);
            Rect(t, x0 + w - 2, y0, 2, h, Ink);
        }

        private static void DrawDottedRoute(Texture2D t, Vector2 p0, Vector2 ctrl, Vector2 p2, Color32 dotColor)
        {
            int steps = 14;
            for (int i = 2; i <= steps - 2; i++)
            {
                float u = i / (float)steps;
                float inv = 1f - u;
                Vector2 pt = inv * inv * p0 + 2f * inv * u * ctrl + u * u * p2;
                int px = Mathf.RoundToInt(pt.x);
                int py = Mathf.RoundToInt(pt.y);
                Circle(t, px, py, 4, Ink);
                Circle(t, px, py, 3, dotColor);
            }
        }

        // ---------------- 3. REBUILD LEVEL SELECT SCENE (5 HOUSES) ----------------

        private static void BuildHouseToHouseLevelSelectScene(
            Sprite mapSprite,
            Sprite pinSprite,
            Sprite whiteSprite,
            Sprite starFilled,
            Sprite starEmpty,
            Sprite lockIcon,
            TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.10f, 0.14f, 0.12f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            GameObject canvasGo = new GameObject("LevelSelectCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            LevelSelectController mapCtrl = canvasGo.AddComponent<LevelSelectController>();
            LevelBriefingUI briefingUI = canvasGo.AddComponent<LevelBriefingUI>();

            // House-to-House Neighborhood Map Background
            RectTransform mapBg = CreateUIPanel("HouseToHouseMapBG", canvasGo.transform, mapSprite, Color.white);
            SetStretch(mapBg, Vector2.zero, Vector2.zero);

            // Top Header Bar
            RectTransform header = CreateUIPanel("HeaderBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.94f));
            SetAnchored(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 96f));

            UnityEngine.UI.Button backBtn = CreateButton("BackToMenuButton", header, whiteSprite, font, "< MAIN MENU", 22f, new Color(0.28f, 0.34f, 0.44f, 1f));
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(220f, 54f));

            TextMeshProUGUI mapTitle = CreateTMP("MapTitle", header, font, "NEIGHBORHOOD MAP — HOUSE TO HOUSE", 32f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(mapTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(920f, 40f));

            TextMeshProUGUI mapSub = CreateTMP("ProgressSubtitle", header, font, "Finish Tutorial with 1+ Star to unlock Level 1: Paul's House!", 18f, FontStyles.Normal, new Color(0.84f, 0.90f, 0.96f, 1f), TextAlignmentOptions.Center);
            SetAnchored(mapSub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(960f, 26f));

            // Total Stars Counter Pill (Top-Right: X / 15 STARS)
            RectTransform totalPill = CreateUIPanel("TotalStarsPill", header, whiteSprite, new Color(0.16f, 0.20f, 0.28f, 0.96f));
            SetAnchored(totalPill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(262f, 56f));
            AddOutline(totalPill.gameObject, new Color(0.95f, 0.78f, 0.26f, 0.85f), new Vector2(2f, -2f));

            RectTransform totalStarIcon = CreateUIPanel("StarIcon", totalPill, starFilled, Color.white);
            totalStarIcon.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(totalStarIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f));

            TextMeshProUGUI totalStarsTxt = CreateTMP("TotalStarsText", totalPill, font, "0 / 15 STARS", 24f, FontStyles.Bold, new Color(0.98f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Right);
            totalStarsTxt.rectTransform.anchorMin = Vector2.zero;
            totalStarsTxt.rectTransform.anchorMax = Vector2.one;
            totalStarsTxt.rectTransform.offsetMin = new Vector2(56f, 0f);
            totalStarsTxt.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // ---- 5 HOUSE-TO-HOUSE LEVEL NODES ----
            List<LevelNodeUI> nodes = new List<LevelNodeUI>
            {
                CreateHouseNode("Node_Tutorial", canvasGo.transform, 1, "T", "Tutorial", "Tutorial", new Vector2(0.11f, 0.27f), pinSprite, whiteSprite, starFilled, starEmpty, lockIcon, font),
                CreateHouseNode("Node_Level1_PaulsHouse", canvasGo.transform, 2, "1", "Level 1: Paul's House", "Level 1 - Paul's House", new Vector2(0.30f, 0.65f), pinSprite, whiteSprite, starFilled, starEmpty, lockIcon, font),
                CreateHouseNode("Node_Level2_MJsHouse", canvasGo.transform, 3, "2", "Level 2: MJ's House", "Level 2 - MJ's House", new Vector2(0.50f, 0.27f), pinSprite, whiteSprite, starFilled, starEmpty, lockIcon, font),
                CreateHouseNode("Node_Level3_BengggsHouse", canvasGo.transform, 4, "3", "Level 3: Benggg's House", "Level 3 - Benggg's House", new Vector2(0.70f, 0.65f), pinSprite, whiteSprite, starFilled, starEmpty, lockIcon, font),
                CreateHouseNode("Node_Level4_AdriannesHouse", canvasGo.transform, 5, "4", "Level 4: Adrianne's House", "Level 4 - Adrianne's House", new Vector2(0.89f, 0.27f), pinSprite, whiteSprite, starFilled, starEmpty, lockIcon, font)
            };

            // Map Notice Banner (shown if clicking a coming-soon house whose map isn't added yet)
            RectTransform noticeBanner = CreateUIPanel("MapNoticeBanner", canvasGo.transform, whiteSprite, new Color(0.12f, 0.16f, 0.24f, 0.96f));
            SetAnchored(noticeBanner, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(960f, 54f));
            AddOutline(noticeBanner.gameObject, new Color(0.96f, 0.80f, 0.28f, 0.9f), new Vector2(2f, -2f));
            TextMeshProUGUI noticeTxt = CreateTMP("NoticeText", noticeBanner, font, "Map coming soon!", 21f, FontStyles.Bold, new Color(0.98f, 0.90f, 0.44f, 1f), TextAlignmentOptions.Center);
            SetStretch(noticeTxt.rectTransform, new Vector2(18f, 4f), new Vector2(-18f, -4f));
            noticeBanner.gameObject.SetActive(false);

            // 5-Second Pre-Level Briefing Modal
            BuildBriefingModal(canvasGo.transform, briefingUI, whiteSprite, starFilled, font);

            // Wire LevelSelectController
            SerializedObject ctrlSo = new SerializedObject(mapCtrl);
            ctrlSo.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            ctrlSo.FindProperty("totalStarsText").objectReferenceValue = totalStarsTxt;
            ctrlSo.FindProperty("progressSubtitleText").objectReferenceValue = mapSub;
            ctrlSo.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            ctrlSo.FindProperty("briefingUI").objectReferenceValue = briefingUI;
            ctrlSo.FindProperty("mapNoticeBanner").objectReferenceValue = noticeBanner.gameObject;
            ctrlSo.FindProperty("mapNoticeText").objectReferenceValue = noticeTxt;

            SerializedProperty nodesProp = ctrlSo.FindProperty("levelNodes");
            nodesProp.arraySize = nodes.Count;
            for (int i = 0; i < nodes.Count; i++) nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = nodes[i];
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LevelSelectScenePath);
        }

        private static LevelNodeUI CreateHouseNode(
            string objName,
            Transform parent,
            int progressionIndex,
            string pinShortLabel,
            string displayName,
            string targetScene,
            Vector2 normalizedPos,
            Sprite pinSprite,
            Sprite whiteSprite,
            Sprite starFilled,
            Sprite starEmpty,
            Sprite lockIcon,
            TMP_FontAsset font)
        {
            RectTransform root = CreateEmptyRect(objName, parent);
            SetAnchored(root, normalizedPos, normalizedPos, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 224f));
            LevelNodeUI comp = root.gameObject.AddComponent<LevelNodeUI>();

            // Circular Map Pin Button
            RectTransform pinRect = CreateUIPanel("PinButton", root, pinSprite, new Color(0.20f, 0.72f, 0.38f, 1f));
            UnityEngine.UI.Image pinImg = pinRect.GetComponent<UnityEngine.UI.Image>();
            pinImg.preserveAspect = true;
            pinImg.raycastTarget = true;
            SetAnchored(pinRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(102f, 102f));

            UnityEngine.UI.Button btn = pinRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = pinImg;

            TextMeshProUGUI numTxt = CreateTMP("PinLabel", pinRect, font, pinShortLabel, 46f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(numTxt.rectTransform, Vector2.zero, Vector2.zero);

            RectTransform lockRect = CreateUIPanel("LockIcon", pinRect, lockIcon, Color.white);
            lockRect.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(lockRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            lockRect.gameObject.SetActive(false);

            // House Name Plaque below pin
            RectTransform plaque = CreateUIPanel("NamePlaque", root, whiteSprite, new Color(0.09f, 0.11f, 0.16f, 0.94f));
            SetAnchored(plaque, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(284f, 54f));
            AddOutline(plaque.gameObject, new Color(0.95f, 0.80f, 0.32f, 0.75f), new Vector2(1.5f, -1.5f));

            TextMeshProUGUI nameTxt = CreateTMP("HouseName", plaque, font, displayName, 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(nameTxt.rectTransform, new Vector2(8f, 2f), new Vector2(-8f, -2f));

            // 3 Earned Stars Row underneath the plaque
            RectTransform starsRow = CreateUIPanel("StarsTray", root, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.88f));
            SetAnchored(starsRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(168f, 44f));
            UnityEngine.UI.HorizontalLayoutGroup hlg = starsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 4, 4);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            UnityEngine.UI.Image[] starImgs = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform sRect = CreateUIPanel($"Star_{i + 1}", starsRow, starEmpty, Color.white);
                UnityEngine.UI.Image sImg = sRect.GetComponent<UnityEngine.UI.Image>();
                sImg.preserveAspect = true;
                starImgs[i] = sImg;
            }

            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("levelIndex").intValue = progressionIndex;
            so.FindProperty("pinShortLabel").stringValue = pinShortLabel;
            so.FindProperty("levelDisplayName").stringValue = displayName;
            so.FindProperty("gameplaySceneName").stringValue = targetScene;
            so.FindProperty("nodeButton").objectReferenceValue = btn;
            so.FindProperty("pinImage").objectReferenceValue = pinImg;
            so.FindProperty("levelNumberText").objectReferenceValue = numTxt;
            so.FindProperty("levelNameText").objectReferenceValue = nameTxt;
            so.FindProperty("lockIconObject").objectReferenceValue = lockRect.gameObject;
            so.FindProperty("starFilledSprite").objectReferenceValue = starFilled;
            so.FindProperty("starEmptySprite").objectReferenceValue = starEmpty;

            SerializedProperty starsProp = so.FindProperty("starImages");
            starsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starsProp.GetArrayElementAtIndex(i).objectReferenceValue = starImgs[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return comp;
        }

        private static void BuildBriefingModal(Transform parent, LevelBriefingUI briefingUI, Sprite whiteSprite, Sprite starFilled, TMP_FontAsset font)
        {
            RectTransform backdrop = CreateUIPanel("BriefingModal", parent, whiteSprite, new Color(0f, 0f, 0f, 0.78f));
            SetStretch(backdrop, Vector2.zero, Vector2.zero);
            backdrop.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform card = CreateUIPanel("BriefingCard", backdrop, whiteSprite, new Color(0.11f, 0.14f, 0.19f, 0.96f));
            SetAnchored(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 620f));
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(card.gameObject, new Color(0.95f, 0.80f, 0.30f, 0.85f), new Vector2(3f, -3f));

            TextMeshProUGUI hdrTxt = CreateTMP("MissionHeader", card, font, "MISSION BRIEFING", 36f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(hdrTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(-48f, 48f));

            TextMeshProUGUI titleTxt = CreateTMP("LevelTitle", card, font, "Tutorial", 26f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(-48f, 36f));

            RectTransform goalsBox = CreateUIPanel("StarConditionsBox", card, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.92f));
            SetAnchored(goalsBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(780f, 248f));
            AddOutline(goalsBox.gameObject, new Color(0.26f, 0.30f, 0.38f, 0.9f), new Vector2(1.5f, -1.5f));

            TextMeshProUGUI goalsHdr = CreateTMP("GoalsHeader", goalsBox, font, "3-STAR WINNING CONDITIONS", 18f, FontStyles.Bold, new Color(0.62f, 0.84f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(goalsHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(-48f, 26f));

            TextMeshProUGUI cond1 = CreateBriefingRow("Condition1", goalsBox, starFilled, font, "1. Collect all trash  (ground sparkles & interactable props)", -56f);
            TextMeshProUGUI cond2 = CreateBriefingRow("Condition2", goalsBox, starFilled, font, "2. Finish under 01:00  (real-time stopwatch)", -118f);
            TextMeshProUGUI cond3 = CreateBriefingRow("Condition3", goalsBox, starFilled, font, "3. Perfect sorting  (0 sorting mistakes, at least 1 item)", -180f);

            TextMeshProUGUI countdownTxt = CreateTMP("CountdownText", card, font, "STARTING IN  5...", 42f, FontStyles.Bold, new Color(0.32f, 0.90f, 0.48f, 1f), TextAlignmentOptions.Center);
            SetAnchored(countdownTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(-48f, 52f));

            RectTransform barBg = CreateUIPanel("CountdownBarBG", card, whiteSprite, new Color(0.20f, 0.24f, 0.30f, 1f));
            SetAnchored(barBg, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(680f, 20f));

            RectTransform barFillRect = CreateUIPanel("CountdownBarFill", barBg, whiteSprite, new Color(0.96f, 0.76f, 0.20f, 1f));
            SetStretch(barFillRect, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image barFill = barFillRect.GetComponent<UnityEngine.UI.Image>();
            barFill.type = UnityEngine.UI.Image.Type.Filled;
            barFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            barFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            barFill.fillAmount = 1f;

            UnityEngine.UI.Button cancelBtn = CreateButton("CancelBriefingButton", card, whiteSprite, font, "CANCEL", 22f, new Color(0.42f, 0.24f, 0.26f, 1f));
            SetAnchored(cancelBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(220f, 54f));

            backdrop.gameObject.SetActive(false);

            SerializedObject so = new SerializedObject(briefingUI);
            so.FindProperty("countdownDuration").floatValue = 5f;
            so.FindProperty("modalRoot").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("levelHeaderText").objectReferenceValue = hdrTxt;
            so.FindProperty("levelTitleText").objectReferenceValue = titleTxt;
            so.FindProperty("condition1Text").objectReferenceValue = cond1;
            so.FindProperty("condition2Text").objectReferenceValue = cond2;
            so.FindProperty("condition3Text").objectReferenceValue = cond3;
            so.FindProperty("countdownText").objectReferenceValue = countdownTxt;
            so.FindProperty("countdownFillBar").objectReferenceValue = barFill;
            so.FindProperty("cancelButton").objectReferenceValue = cancelBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI CreateBriefingRow(string name, Transform parent, Sprite starSprite, TMP_FontAsset font, string label, float yOffset)
        {
            RectTransform row = CreateEmptyRect(name, parent);
            SetAnchored(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, yOffset), new Vector2(-48f, 48f));

            RectTransform star = CreateUIPanel("Star", row, starSprite, Color.white);
            star.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(star, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f));

            TextMeshProUGUI txt = CreateTMP("Text", row, font, label, 23f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(56f, 0f);
            txt.rectTransform.offsetMax = Vector2.zero;
            return txt;
        }

        // ---------------- 4. BUILD SETTINGS ----------------

        private static void EnsureBuildSettings()
        {
            string[] ordered =
            {
                MainMenuScenePath,
                ShopScenePath,
                LevelSelectScenePath,
                TutorialScenePath,
                Level1ScenePath,
                SortingScenePath,
                InteractionScenePath,
                BlackScenePath
            };

            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
            foreach (string p in ordered)
            {
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            }
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (File.Exists(existing.path) && !list.Exists(s => s.path == existing.path))
                {
                    list.Add(existing);
                }
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ---------------- PIXEL & UI HELPERS ----------------

        private static Texture2D NewTex(int w, int h, Color32 fill)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] arr = new Color32[w * h];
            for (int i = 0; i < arr.Length; i++) arr[i] = fill;
            t.SetPixels32(arr);
            return t;
        }

        private static void Rect(Texture2D t, int x, int y, int w, int h, Color32 c)
        {
            for (int py = Mathf.Max(0, y); py < Mathf.Min(t.height, y + h); py++)
                for (int px = Mathf.Max(0, x); px < Mathf.Min(t.width, x + w); px++)
                    t.SetPixel(px, py, c);
        }

        private static void Circle(Texture2D t, int cx, int cy, int r, Color32 c)
        {
            int r2 = r * r;
            for (int py = Mathf.Max(0, cy - r); py <= Mathf.Min(t.height - 1, cy + r); py++)
                for (int px = Mathf.Max(0, cx - r); px <= Mathf.Min(t.width - 1, cx + r); px++)
                    if ((px - cx) * (px - cx) + (py - cy) * (py - cy) <= r2)
                        t.SetPixel(px, py, c);
        }

        private static RectTransform CreateEmptyRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateUIPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateButton(string name, Transform parent, Sprite whiteSprite, TMP_FontAsset font, string label, float size, Color bgColor)
        {
            RectTransform rect = CreateUIPanel(name, parent, whiteSprite, bgColor);
            UnityEngine.UI.Image img = rect.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            AddOutline(rect.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));
            UnityEngine.UI.Button btn = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            TextMeshProUGUI txt = CreateTMP("Label", rect, font, label, size, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(txt.rectTransform, new Vector2(10f, 4f), new Vector2(-10f, -4f));
            return btn;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 dist)
        {
            UnityEngine.UI.Outline o = go.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = color;
            o.effectDistance = dist;
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetStretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
