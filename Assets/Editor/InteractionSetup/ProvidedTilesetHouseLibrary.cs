using System;
using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Shared Paul's-House-concept house builder using ONLY the Provided Tilesets/Tilemaps:
    /// - Floors, Carpets & 3-to-4-tile Plaster Walls:
    ///     * Assets/Imported tile maps/floors/floorswalls_LRK_*.asset
    ///     * Assets/Imported tile maps/Livingroom/livingroom_LRK_{260,261,286,287,326,327,347,348}.asset (exact Paul's House Red & Cream Carpets!)
    /// - Thin Architectural Wall Caps (Hoz & Vert):
    ///     * Assets/Cainos/Pixel Art Top Down - Basic/Tile Palette/TP Wall/TX Tileset Wall_*.asset
    /// - Front Exterior House Facade (4 tiles tall with brown wooden Front Door + white Double Windows)
    /// - Real Doorway Arch Frames (door_arch_wood / door_arch_gray) + Cropped Props strictly from Assets/Imported tile maps/*.png
    /// Used consistently by Tutorial, Level 2, Level 3, and Level 4 (Level 1 is NEVER modified).
    /// </summary>
    public static class ProvidedTilesetHouseLibrary
    {
        public const string ImportedTilemapsRoot = "Assets/Imported tile maps";
        public const string FloorsTileFolder = ImportedTilemapsRoot + "/floors";
        public const string LivingroomTileFolder = ImportedTilemapsRoot + "/Livingroom";
        public const string TpWallTileFolder = "Assets/Cainos/Pixel Art Top Down - Basic/Tile Palette/TP Wall";
        public const string ProvidedPropsFolder = "Assets/Map/ProvidedHouseProps";

        public const string PlayerVariantPrefabPath = "Assets/PREFABS/Idle Variant.prefab";
        public const string FallbackPlayerPrefabPath = "Assets/PREFABS/Idle.prefab";
        public const string HudPrefabPath = "Assets/PREFABS/Interaction/TrashHUD.prefab";
        public const string InventoryPrefabPath = "Assets/PREFABS/Interaction/TrashInventoryManager.prefab";
        public const string TimerPrefabPath = "Assets/PREFABS/Interaction/LevelCollectionTimer.prefab";
        public const string SparklePrefabPath = "Assets/PREFABS/Interaction/SparkleTrashPickup.prefab";
        public const string TrashBinPrefabPath = "Assets/PREFABS/Interaction/TrashBagBin.prefab";
        public const string GuardDogPrefabPath = "Assets/PREFABS/GuardDogObstacle.prefab";

        public const string PromptESpritePath = "Assets/Interaction/Sprites/prompt_e.png";
        public const string SparkleGlintSpritePath = "Assets/Interaction/Sprites/sparkle_glint.png";
        public const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        public const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const string SfxFurnitureOpenPath = "Assets/Resources/Audio/sfx_furniture_open.wav";
        public const string SfxFurnitureTakePath = "Assets/Resources/Audio/sfx_furniture_take.wav";

        private struct PropCropDef
        {
            public string Name;
            public string SheetRelPath;
            public int Col;
            public int Row;
            public int WidthTiles;
            public int HeightTiles;

            public PropCropDef(string name, string sheetRelPath, int col, int row, int w, int h)
            {
                Name = name;
                SheetRelPath = sheetRelPath;
                Col = col;
                Row = row;
                WidthTiles = w;
                HeightTiles = h;
            }
        }

        public struct DoorGap
        {
            public int Min;
            public int Max;
            public bool UseGrayFrame;

            public DoorGap(int minInclusive, int maxInclusive, bool useGrayFrame = false)
            {
                Min = minInclusive;
                Max = maxInclusive;
                UseGrayFrame = useGrayFrame;
            }
        }

        public struct WallFacePalette
        {
            public Tile Top;
            public Tile BodyA;
            public Tile BodyB;

            public WallFacePalette(Tile top, Tile bodyA, Tile bodyB = null)
            {
                Top = top;
                BodyA = bodyA;
                BodyB = bodyB != null ? bodyB : bodyA;
            }
        }

        public class HouseCanvas
        {
            public Scene Scene;
            public Transform GridRoot;
            public Tilemap FloorMap;
            public Tilemap WallFaceMap;
            public Tilemap HozWallMap;
            public Tilemap VertWallMap;
            public Transform WallCollidersRoot;
            public Transform PropsRoot;
            public Dictionary<string, Sprite> Props;

            // Provided Floors & Carpets (100% matching Level 1: Paul's House!)
            public Tile[] GrayDiamond;      // Paul's House main living/kitchen floor
            public Tile[] CharcoalSlate;    // Paul's House front entry vestibule mat
            public Tile[] OffWhiteBath;     // Paul's House bathroom floor
            public Tile[] RedCarpet;        // Paul's House bedroom red patterned carpet
            public Tile[] CreamCarpet;      // Paul's House closet/bedroom cream dotted carpet
            public Tile[] WarmWood;         // Provided floorswalls_LRK warm wood planks
            public Tile[] StoneBrick;       // Provided floorswalls_LRK pale stone tile
            public Tile[] DarkWood;         // Provided floorswalls_LRK dark wood planks

            // Provided Plaster & Wainscot Walls (100% matching Level 1: Paul's House!)
            public WallFacePalette WallPaulWhite; // Exact Paul's House light-gray/off-white plaster (164/165)
            public WallFacePalette WallMint;      // Exact Paul's House mint bathroom wall (20/34)
            public WallFacePalette WallCream;
            public WallFacePalette WallOffWhite;
            public WallFacePalette WallPink;
            public WallFacePalette WallSage;
            public WallFacePalette WainscotGray;
            public WallFacePalette WainscotTan;
            public WallFacePalette WainscotDark;

            // Thin Architectural Wall Caps from TP Wall (exact Level 1 Hoz & Vert!)
            public Tile HozTopA;
            public Tile HozTopB;
            public Tile HozBottomA;
            public Tile HozBottomB;
            public Tile VertLeft;
            public Tile VertRight;
            public Tile VertInner;
            public Tile CornerTopLeft;
            public Tile CornerTopRight;
            public Tile CornerBotLeft;
            public Tile CornerBotRight;
        }

        public static HouseCanvas CreateHouseCanvas(Scene scene, Dictionary<string, Sprite> props)
        {
            GameObject lightGo = new GameObject("Global Light 2D");
            SceneManager.MoveGameObjectToScene(lightGo, scene);
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = Color.white;

            GameObject gridGo = new GameObject("Grid");
            SceneManager.MoveGameObjectToScene(gridGo, scene);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject wallColGo = new GameObject("WallColliders");
            SceneManager.MoveGameObjectToScene(wallColGo, scene);

            GameObject propsGo = new GameObject("HouseFurnitureAndProps");
            SceneManager.MoveGameObjectToScene(propsGo, scene);

            Tile[] redCarpet = LoadLivingQuad(260, 261, 286, 287);
            Tile[] creamCarpet = LoadLivingQuad(326, 327, 347, 348);

            HouseCanvas hc = new HouseCanvas
            {
                Scene = scene,
                GridRoot = gridGo.transform,
                FloorMap = CreateTilemapLayer("Floor", gridGo.transform, 0),
                WallFaceMap = CreateTilemapLayer("Walls", gridGo.transform, 2),
                HozWallMap = CreateTilemapLayer("Hoz", gridGo.transform, 8),
                VertWallMap = CreateTilemapLayer("Vert", gridGo.transform, 8),
                WallCollidersRoot = wallColGo.transform,
                PropsRoot = propsGo.transform,
                Props = props,

                GrayDiamond = LoadFloorQuad(188, 189, 202, 203),
                CharcoalSlate = LoadFloorQuad(192, 193, 206, 207),
                OffWhiteBath = LoadFloorQuad(184, 185, 198, 199),
                RedCarpet = redCarpet,
                CreamCarpet = creamCarpet,
                WarmWood = LoadFloorQuad(86, 87, 100, 101),
                StoneBrick = LoadFloorQuad(90, 91, 104, 105),
                DarkWood = LoadFloorQuad(94, 95, 108, 109),

                // Exact Paul's House crisp off-white/light-gray wall plaster (floorswalls_LRK_164 & 165)
                WallPaulWhite = new WallFacePalette(LoadFloorTile(164), LoadFloorTile(164), LoadFloorTile(165)),
                WallMint = new WallFacePalette(LoadFloorTile(20), LoadFloorTile(34), LoadFloorTile(34)),
                WallCream = new WallFacePalette(LoadFloorTile(16), LoadFloorTile(30), LoadFloorTile(30)),
                WallOffWhite = new WallFacePalette(LoadFloorTile(24), LoadFloorTile(38), LoadFloorTile(38)),
                WallPink = new WallFacePalette(LoadFloorTile(142), LoadFloorTile(156), LoadFloorTile(156)),
                WallSage = new WallFacePalette(LoadFloorTile(146), LoadFloorTile(160), LoadFloorTile(160)),
                WainscotGray = new WallFacePalette(LoadFloorTile(44), LoadFloorTile(58), LoadFloorTile(58)),
                WainscotTan = new WallFacePalette(LoadFloorTile(48), LoadFloorTile(62), LoadFloorTile(62)),
                WainscotDark = new WallFacePalette(LoadFloorTile(52), LoadFloorTile(66), LoadFloorTile(66)),

                HozTopA = LoadTpWallTile(1),
                HozTopB = LoadTpWallTile(2),
                HozBottomA = LoadTpWallTile(19),
                HozBottomB = LoadTpWallTile(21),
                VertLeft = LoadTpWallTile(26),
                VertRight = LoadTpWallTile(27),
                VertInner = LoadTpWallTile(10),
                CornerTopLeft = LoadTpWallTile(3),
                CornerTopRight = LoadTpWallTile(14),
                CornerBotLeft = LoadTpWallTile(18),
                CornerBotRight = LoadTpWallTile(22)
            };

            return hc;
        }

        private static Tilemap CreateTilemapLayer(string name, Transform parent, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;
            return tm;
        }

        private static Tile[] LoadFloorQuad(int a, int b, int c, int d)
        {
            return new Tile[] { LoadFloorTile(a), LoadFloorTile(b), LoadFloorTile(c), LoadFloorTile(d) };
        }

        private static Tile[] LoadLivingQuad(int a, int b, int c, int d)
        {
            return new Tile[] { LoadLivingTile(a), LoadLivingTile(b), LoadLivingTile(c), LoadLivingTile(d) };
        }

        public static Tile LoadFloorTile(int index)
        {
            return AssetDatabase.LoadAssetAtPath<Tile>($"{FloorsTileFolder}/floorswalls_LRK_{index}.asset");
        }

        public static Tile LoadLivingTile(int index)
        {
            return AssetDatabase.LoadAssetAtPath<Tile>($"{LivingroomTileFolder}/livingroom_LRK_{index}.asset");
        }

        public static Tile LoadTpWallTile(int wallId)
        {
            return AssetDatabase.LoadAssetAtPath<Tile>($"{TpWallTileFolder}/TX Tileset Wall_{wallId}.asset");
        }

        // =========================================================================
        // PAUL'S-HOUSE ARCHITECTURAL FLOOR, 3-TILE WALLS, DOOR FRAMES & FRONT FACADE
        // =========================================================================

        /// <summary>
        /// Pre-fills the entire house interior footprint with a seamless base floor so ZERO dark voids ever appear between rooms.
        /// </summary>
        public static void FillBaseHouseFloor(HouseCanvas hc, int xMin, int yMin, int xMax, int yMax, Tile[] baseFloor)
        {
            FillFloor(hc.FloorMap, xMin, yMin, xMax, yMax, baseFloor);
        }

        /// <summary>
        /// Paints a room seamlessly across [xMin..xMax, yMin..yMax] with a crisp 3-tile-tall north wall face
        /// (matching Paul's House's signature tall light-gray / mint / colored north walls where furniture sits cleanly flush).
        /// </summary>
        public static void PaintRoom(HouseCanvas hc, int xMin, int yMin, int xMax, int yMax, Tile[] floorQuad, WallFacePalette wallFace, int northWallHeight = 3)
        {
            FillFloor(hc.FloorMap, xMin, yMin, xMax, yMax, floorQuad);
            if (northWallHeight > 0 && (yMax - yMin) >= northWallHeight)
            {
                PaintWallBand(hc.WallFaceMap, xMin, xMax, yMax - northWallHeight + 1, yMax, wallFace);
            }
        }

        public static void FillFloor(Tilemap map, int xMin, int yMin, int xMax, int yMax, Tile[] quad)
        {
            if (map == null || quad == null || quad.Length == 0) return;
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    int idx = ((Mathf.Abs(y) % 2) * 2 + (Mathf.Abs(x) % 2)) % quad.Length;
                    Tile t = quad[idx] != null ? quad[idx] : quad[0];
                    if (t != null) map.SetTile(new Vector3Int(x, y, 0), t);
                }
            }
        }

        public static void PaintWallBand(Tilemap map, int xMin, int xMax, int yBot, int yTop, WallFacePalette palette)
        {
            if (map == null) return;
            for (int y = yBot; y <= yTop; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    Tile t;
                    if (y == yTop && palette.Top != null)
                    {
                        t = palette.Top;
                    }
                    else
                    {
                        t = ((x + y) & 1) == 0 ? palette.BodyA : palette.BodyB;
                    }
                    if (t != null) map.SetTile(new Vector3Int(x, y, 0), t);
                }
            }
        }

        /// <summary>
        /// Draws Level 1: Paul's House's exact outer thin stone border + 4-tile-tall crisp exterior Front House Facade
        /// at the bottom (with brown wooden Front Door flush with the bottom edge + evenly spaced Double Windows!).
        /// </summary>
        public static void BuildOuterPerimeterAndFrontFacade(
            HouseCanvas hc,
            int xMin,
            int yMin,
            int xMax,
            int yMax,
            float frontDoorCenterX,
            float[] frontWindowCenterXs,
            WallFacePalette? facadeWallOverride = null)
        {
            // 1. Top horizontal thin stone cap along worldY = yMax + 1
            for (int x = xMin; x <= xMax; x++)
            {
                Tile t = hc.HozTopA != null ? hc.HozTopA : hc.HozBottomA;
                if (t != null) hc.HozWallMap.SetTile(new Vector3Int(x, yMax, 0), t);
            }

            // 2. Bottom interior/exterior dividing thin stone rail along worldY = yMin
            for (int x = xMin; x <= xMax; x++)
            {
                Tile t = (Mathf.Abs(x) % 2 == 0 ? hc.HozBottomA : hc.HozBottomB);
                if (t == null) t = hc.HozBottomA;
                if (t != null) hc.HozWallMap.SetTile(new Vector3Int(x, yMin - 1, 0), t);
            }

            // 3. Left & Right vertical thin stone rails along worldX = xMin and xMax + 1
            for (int y = yMin; y <= yMax; y++)
            {
                if (hc.VertLeft != null) hc.VertWallMap.SetTile(new Vector3Int(xMin - 1, y, 0), hc.VertLeft);
                if (hc.VertRight != null) hc.VertWallMap.SetTile(new Vector3Int(xMax + 1, y, 0), hc.VertRight);
            }

            if (hc.CornerTopLeft != null) hc.VertWallMap.SetTile(new Vector3Int(xMin - 1, yMax, 0), hc.CornerTopLeft);
            if (hc.CornerTopRight != null) hc.VertWallMap.SetTile(new Vector3Int(xMax + 1, yMax, 0), hc.CornerTopRight);
            if (hc.CornerBotLeft != null) hc.HozWallMap.SetTile(new Vector3Int(xMin - 1, yMin - 1, 0), hc.CornerBotLeft);
            if (hc.CornerBotRight != null) hc.HozWallMap.SetTile(new Vector3Int(xMax + 1, yMin - 1, 0), hc.CornerBotRight);

            // 4. Iconic 4-tile-tall Front Exterior House Facade right below yMin (just like Level 1: Paul's House!)
            WallFacePalette facadePal = facadeWallOverride.HasValue ? facadeWallOverride.Value : hc.WallPaulWhite;
            PaintWallBand(hc.WallFaceMap, xMin, xMax, yMin - 4, yMin - 1, facadePal);

            Transform ext = CreateFolder("ExteriorFrontFacade", hc.PropsRoot);
            if (!float.IsNaN(frontDoorCenterX))
            {
                PlaceProp(hc, "door_wood", ext, new Vector2(frontDoorCenterX, yMin - 2.5f), 5, false, default, default, "FrontDoor_Main");
            }
            if (frontWindowCenterXs != null)
            {
                for (int i = 0; i < frontWindowCenterXs.Length; i++)
                {
                    PlaceProp(hc, "window_white", ext, new Vector2(frontWindowCenterXs[i], yMin - 1.95f), 5, false, default, default, $"FrontWindow_{i + 1}");
                }
            }

            // 5. Exact perimeter BoxCollider2Ds (top wall covers upper 1.4 tiles so furniture sits flush on the 3-tile north wall!)
            float width = (xMax - xMin + 1);
            float height = (yMax - yMin + 1);
            float midX = (xMin + xMax + 1) * 0.5f;
            float midY = (yMin + yMax + 1) * 0.5f;

            AddColliderBox(hc.WallCollidersRoot, "OuterWall_North", new Vector2(midX, yMax + 0.45f), new Vector2(width + 2f, 1.4f));
            AddColliderBox(hc.WallCollidersRoot, "OuterWall_South", new Vector2(midX, yMin - 0.35f), new Vector2(width + 2f, 0.8f));
            AddColliderBox(hc.WallCollidersRoot, "OuterWall_West", new Vector2(xMin - 0.35f, midY), new Vector2(0.8f, height + 2f));
            AddColliderBox(hc.WallCollidersRoot, "OuterWall_East", new Vector2(xMax + 1.35f, midY), new Vector2(0.8f, height + 2f));
        }

        /// <summary>
        /// Draws a Paul's-House-style 3-tile-tall horizontal interior wall band below <paramref name="wallY"/>
        /// (rows wallY-3 .. wallY-1) capped by a thin Hoz stone rail along worldY = wallY.
        /// Door gaps omit the Hoz cap & collider, paint continuous walkable floor through the doorway,
        /// and optionally place Paul's House's crisp open doorway frame (`door_arch` / `door_arch_gray`)!
        /// </summary>
        public static void AddHorizontalPartition(
            HouseCanvas hc,
            string wallName,
            int xMin,
            int xMax,
            int wallY,
            WallFacePalette wallFace,
            Tile[] doorBridgeFloor,
            params DoorGap[] doorways)
        {
            int segStart = xMin;
            List<DoorGap> sortedDoors = SortDoors(doorways);
            Transform doorFolder = CreateFolder(wallName + "_Doors", hc.PropsRoot);

            for (int d = 0; d <= sortedDoors.Count; d++)
            {
                int segEnd = (d < sortedDoors.Count) ? Mathf.Min(xMax, sortedDoors[d].Min - 1) : xMax;
                if (segStart <= segEnd)
                {
                    for (int x = segStart; x <= segEnd; x++)
                    {
                        Tile cap = Mathf.Abs(x) % 2 == 0 ? hc.HozBottomA : hc.HozBottomB;
                        if (cap != null) hc.HozWallMap.SetTile(new Vector3Int(x, wallY - 1, 0), cap);
                    }
                    PaintWallBand(hc.WallFaceMap, segStart, segEnd, wallY - 3, wallY - 1, wallFace);

                    float cx = (segStart + segEnd + 1) * 0.5f;
                    float w = (segEnd - segStart + 1);
                    // Slim upper wall collider [wallY - 1.15 .. wallY + 0.15] so south-side furniture tucks cleanly against the 3-tile wall
                    AddColliderBox(hc.WallCollidersRoot, $"{wallName}_HozSeg{d}", new Vector2(cx, wallY - 0.50f), new Vector2(w, 1.30f));
                }

                if (d < sortedDoors.Count)
                {
                    int dx0 = Mathf.Max(xMin, sortedDoors[d].Min);
                    int dx1 = Mathf.Min(xMax, sortedDoors[d].Max);
                    if (dx0 <= dx1)
                    {
                        // Clear any wall face inside doorway gap & bridge continuous floor!
                        for (int y = wallY - 3; y <= wallY; y++)
                        {
                            for (int x = dx0; x <= dx1; x++)
                            {
                                hc.WallFaceMap.SetTile(new Vector3Int(x, y, 0), null);
                            }
                        }
                        if (doorBridgeFloor != null)
                        {
                            FillFloor(hc.FloorMap, dx0, wallY - 3, dx1, wallY, doorBridgeFloor);
                        }

                        // Place Paul's House's crisp open doorway frame right over the doorway opening (no collider!)
                        float doorCenterX = (dx0 + dx1 + 1) * 0.5f;
                        string archKey = sortedDoors[d].UseGrayFrame ? "door_arch_gray" : "door_arch";
                        GameObject archGo = PlaceProp(hc, archKey, doorFolder, new Vector2(doorCenterX, wallY - 1.5f), 4, false, default, default, $"{wallName}_Arch{d}");
                        if (archGo != null)
                        {
                            // Scale cleanly to span the exact doorway width (3-4 tiles) without overlapping adjacent walls
                            float span = (dx1 - dx0 + 1);
                            archGo.transform.localScale = new Vector3(Mathf.Min(1.55f, span * 0.45f), 1.0f, 1f);
                        }
                    }
                    segStart = dx1 + 1;
                }
            }
        }

        /// <summary>
        /// Draws a crisp Paul's-House-style thin vertical stone divider along integer boundary <paramref name="wallX"/>
        /// with ZERO empty black floor gap (adjacent rooms' floors meet seamlessly under the thin stone cap!).
        /// </summary>
        public static void AddVerticalPartition(
            HouseCanvas hc,
            string wallName,
            int wallX,
            int yMin,
            int yMax,
            Tile[] doorBridgeFloor,
            params DoorGap[] doorways)
        {
            int segStart = yMin;
            List<DoorGap> sortedDoors = SortDoors(doorways);

            for (int d = 0; d <= sortedDoors.Count; d++)
            {
                int segEnd = (d < sortedDoors.Count) ? Mathf.Min(yMax, sortedDoors[d].Min - 1) : yMax;
                if (segStart <= segEnd)
                {
                    for (int y = segStart; y <= segEnd; y++)
                    {
                        Tile t = hc.VertLeft != null ? hc.VertLeft : hc.VertInner;
                        if (t != null) hc.VertWallMap.SetTile(new Vector3Int(wallX - 1, y, 0), t);
                    }

                    float cy = (segStart + segEnd + 1) * 0.5f;
                    float h = (segEnd - segStart + 1);
                    AddColliderBox(hc.WallCollidersRoot, $"{wallName}_VertSeg{d}", new Vector2(wallX - 0.05f, cy), new Vector2(0.55f, h));
                }

                if (d < sortedDoors.Count)
                {
                    int dy0 = Mathf.Max(yMin, sortedDoors[d].Min);
                    int dy1 = Mathf.Min(yMax, sortedDoors[d].Max);
                    if (dy0 <= dy1 && doorBridgeFloor != null)
                    {
                        FillFloor(hc.FloorMap, wallX - 1, dy0, wallX + 1, dy1, doorBridgeFloor);
                    }
                    segStart = dy1 + 1;
                }
            }
        }

        /// <summary>
        /// Adds Paul's House's iconic TV Media Accent Wall (3-tile white plaster slab capped with thin Hoz rail,
        /// with wall-mounted TV + twin speakers neatly positioned in front).
        /// </summary>
        public static void AddMediaAccentWall(HouseCanvas hc, Transform parent, string name, int xMin, int xMax, int yBot)
        {
            int yTop = yBot + 2;
            PaintWallBand(hc.WallFaceMap, xMin, xMax, yBot, yTop, hc.WallPaulWhite);
            for (int x = xMin; x <= xMax; x++)
            {
                Tile cap = Mathf.Abs(x) % 2 == 0 ? hc.HozBottomA : hc.HozBottomB;
                if (cap != null) hc.HozWallMap.SetTile(new Vector3Int(x, yTop, 0), cap);
            }
            float cx = (xMin + xMax + 1) * 0.5f;
            float w = (xMax - xMin + 1);
            AddColliderBox(hc.WallCollidersRoot, name + "_Col", new Vector2(cx, yBot + 1.4f), new Vector2(w, 2.4f));

            PlaceProp(hc, "tv_screen_on", parent, new Vector2(cx, yBot + 1.55f), 5, false, default, default, name + "_TV");
            if (w >= 6f)
            {
                PlaceProp(hc, "speaker_dark", parent, new Vector2(cx - 2.3f, yBot + 1.35f), 5, false, default, default, name + "_SpeakerL");
                PlaceProp(hc, "speaker_dark", parent, new Vector2(cx + 2.3f, yBot + 1.35f), 5, false, default, default, name + "_SpeakerR");
            }
        }

        private static List<DoorGap> SortDoors(DoorGap[] doorways)
        {
            List<DoorGap> list = new List<DoorGap>();
            if (doorways != null)
            {
                for (int i = 0; i < doorways.Length; i++)
                {
                    if (doorways[i].Max >= doorways[i].Min) list.Add(doorways[i]);
                }
                list.Sort((a, b) => a.Min.CompareTo(b.Min));
            }
            return list;
        }

        public static void AddColliderBox(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
        }

        public static Transform CreateFolder(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // =========================================================================
        // PROP PLACEMENT & SINGLE-PROMPT STORAGE INTERACTION
        // =========================================================================

        public static GameObject PlaceProp(
            HouseCanvas hc,
            string spriteKey,
            Transform parent,
            Vector2 pos,
            int sortingOrder = 5,
            bool addBaseCollider = true,
            Vector2 colliderSize = default,
            Vector2 colliderOffset = default,
            string customObjectName = null)
        {
            if (hc == null || hc.Props == null || !hc.Props.TryGetValue(spriteKey, out Sprite sp) || sp == null)
            {
                Debug.LogWarning($"[ProvidedTilesetHouseLibrary] Missing prop sprite key '{spriteKey}'.");
                return null;
            }

            GameObject go = new GameObject(string.IsNullOrWhiteSpace(customObjectName) ? spriteKey : customObjectName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;

            if (addBaseCollider)
            {
                BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
                bc.size = colliderSize != default
                    ? colliderSize
                    : new Vector2(Mathf.Max(0.6f, sp.bounds.size.x * 0.86f), Mathf.Max(0.55f, sp.bounds.size.y * 0.56f));
                bc.offset = colliderOffset != default
                    ? colliderOffset
                    : new Vector2(0f, -sp.bounds.size.y * 0.16f);
            }

            return go;
        }

        public static StorageChestInteractable MakeStorageInteractable(
            GameObject prop,
            string title,
            List<TrashItemData> items,
            string openSpriteKey = null,
            Dictionary<string, Sprite> props = null,
            float interactRadius = 2.5f)
        {
            if (prop == null) return null;

            SpriteRenderer sr = prop.GetComponent<SpriteRenderer>();
            Sprite closedSp = sr != null ? sr.sprite : null;
            Sprite openSp = closedSp;
            if (!string.IsNullOrEmpty(openSpriteKey) && props != null && props.TryGetValue(openSpriteKey, out Sprite candidate) && candidate != null)
            {
                openSp = candidate;
            }

            if (prop.GetComponent<Collider2D>() == null && sr != null && sr.sprite != null)
            {
                BoxCollider2D trig = prop.AddComponent<BoxCollider2D>();
                trig.isTrigger = true;
                trig.size = new Vector2(Mathf.Max(0.8f, sr.sprite.bounds.size.x * 0.9f), Mathf.Max(0.8f, sr.sprite.bounds.size.y * 0.9f));
            }

            Sprite promptE = AssetDatabase.LoadAssetAtPath<Sprite>(PromptESpritePath);
            Sprite glint = AssetDatabase.LoadAssetAtPath<Sprite>(SparkleGlintSpritePath);
            AudioClip openClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFurnitureOpenPath);
            AudioClip takeClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFurnitureTakePath);

            float topOffset = sr != null && sr.sprite != null ? Mathf.Max(0.95f, sr.sprite.bounds.size.y * 0.52f + 0.35f) : 1.15f;

            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(prop.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, topOffset, 0f);
            promptGo.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            SpriteRenderer promptSr = promptGo.AddComponent<SpriteRenderer>();
            promptSr.sprite = promptE;
            promptSr.sortingOrder = 20;
            promptGo.SetActive(false);

            GameObject sparkleGo = new GameObject("HasTrashSparkle");
            sparkleGo.transform.SetParent(prop.transform, false);
            sparkleGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            sparkleGo.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            SpriteRenderer glintSr = sparkleGo.AddComponent<SpriteRenderer>();
            glintSr.sprite = glint;
            glintSr.color = new Color(1f, 0.95f, 0.55f, 0.9f);
            glintSr.sortingOrder = 13;

            StorageChestInteractable comp = prop.AddComponent<StorageChestInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("storageTitle").stringValue = title;
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.FindProperty("interactKey").intValue = (int)KeyCode.E;
            so.FindProperty("interactRadius").floatValue = interactRadius;
            so.FindProperty("chestRenderer").objectReferenceValue = sr;
            so.FindProperty("closedSprite").objectReferenceValue = closedSp;
            so.FindProperty("openSprite").objectReferenceValue = openSp;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.FindProperty("hasTrashIndicator").objectReferenceValue = sparkleGo;
            if (openClip != null) so.FindProperty("openSfx").objectReferenceValue = openClip;
            if (takeClip != null) so.FindProperty("takeItemSfx").objectReferenceValue = takeClip;

            SerializedProperty listProp = so.FindProperty("storedTrash");
            listProp.ClearArray();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    listProp.InsertArrayElementAtIndex(i);
                    listProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (sparkleGo != null) sparkleGo.SetActive(items != null && items.Count > 0);
            return comp;
        }

        // =========================================================================
        // SHARED GAMEPLAY CORE, TUTORIAL OBJECTIVE HUD, SPARKLES, BINS & DOGS
        // =========================================================================

        public static void SetupGameplayCore(
            Scene scene,
            Vector2 playerSpawn,
            float cameraOrthoSize,
            int levelIndex,
            string replaySceneName,
            string nextLevelSceneName,
            float baseStarTimeSeconds = 60f)
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerVariantPrefabPath);
            if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FallbackPlayerPrefabPath);

            GameObject playerInst = null;
            if (playerPrefab != null)
            {
                playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                playerInst.transform.position = new Vector3(playerSpawn.x, playerSpawn.y, 0f);
            }

            GameObject camGo = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = cameraOrthoSize;
            cam.backgroundColor = new Color(0.18f, 0.20f, 0.23f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(playerSpawn.x, playerSpawn.y, -10f);

            CameraFollow camFollow = camGo.AddComponent<CameraFollow>();
            camFollow.lockToTarget = true;
            if (playerInst != null)
            {
                camFollow.target = playerInst.transform;
                camFollow.smoothSpeed = 6f;
                camFollow.offset = new Vector3(0f, 0f, -10f);
            }

            EnsureEventSystemInScene(scene);

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (hudPrefab != null) PrefabUtility.InstantiatePrefab(hudPrefab, scene);

            GameObject invPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabPath);
            if (invPrefab != null) PrefabUtility.InstantiatePrefab(invPrefab, scene);

            GameObject timerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TimerPrefabPath);
            if (timerPrefab != null)
            {
                GameObject timerInst = (GameObject)PrefabUtility.InstantiatePrefab(timerPrefab, scene);
                LevelCollectionTimer timer = timerInst.GetComponent<LevelCollectionTimer>();
                if (timer != null)
                {
                    SerializedObject tSo = new SerializedObject(timer);
                    tSo.FindProperty("levelIndex").intValue = levelIndex;
                    tSo.FindProperty("replaySceneNameOverride").stringValue = replaySceneName;
                    tSo.FindProperty("nextLevelSceneName").stringValue = nextLevelSceneName;
                    tSo.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
                    tSo.FindProperty("baseStarTimeLimitSeconds").floatValue = baseStarTimeSeconds;
                    tSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        /// <summary>
        /// Creates the clean non-intrusive bottom-center interactive Tutorial Objective Bar in Tutorial.unity.
        /// </summary>
        public static void AddTutorialObjectiveHUD(Scene scene)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);

            GameObject canvasGo = new GameObject("TutorialGuideCanvas");
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;
            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panelGo = new GameObject("ObjectiveBanner");
            panelGo.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = panelGo.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 24f);
            prt.sizeDelta = new Vector2(960f, 94f);
            UnityEngine.UI.Image bg = panelGo.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = whiteSp;
            bg.color = new Color(0.08f, 0.11f, 0.16f, 0.90f);
            bg.raycastTarget = false;

            GameObject accentGo = new GameObject("AccentBar");
            accentGo.transform.SetParent(panelGo.transform, false);
            RectTransform art = accentGo.AddComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0f);
            art.anchorMax = new Vector2(0f, 1f);
            art.pivot = new Vector2(0f, 0.5f);
            art.sizeDelta = new Vector2(10f, 0f);
            UnityEngine.UI.Image accentImg = accentGo.AddComponent<UnityEngine.UI.Image>();
            accentImg.sprite = whiteSp;
            accentImg.color = new Color(0.98f, 0.80f, 0.24f, 1f);
            accentImg.raycastTarget = false;

            GameObject titleGo = new GameObject("StepTitle");
            titleGo.transform.SetParent(panelGo.transform, false);
            RectTransform trt = titleGo.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.52f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(26f, 0f);
            trt.offsetMax = new Vector2(-20f, -6f);
            TextMeshProUGUI titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = "TUTORIAL 1 / 4  •  PICK UP TRASH";
            titleTmp.fontSize = 24f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = new Color(0.98f, 0.80f, 0.24f, 1f);
            titleTmp.raycastTarget = false;

            GameObject bodyGo = new GameObject("StepBody");
            bodyGo.transform.SetParent(panelGo.transform, false);
            RectTransform brt = bodyGo.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0.55f);
            brt.offsetMin = new Vector2(26f, 8f);
            brt.offsetMax = new Vector2(-20f, 0f);
            TextMeshProUGUI bodyTmp = bodyGo.AddComponent<TextMeshProUGUI>();
            if (font != null) bodyTmp.font = font;
            bodyTmp.text = "Walk with [WASD] and press [E] on glowing floor trash sparkles.";
            bodyTmp.fontSize = 20f;
            bodyTmp.alignment = TextAlignmentOptions.MidlineLeft;
            bodyTmp.color = new Color(0.94f, 0.96f, 1f, 1f);
            bodyTmp.raycastTarget = false;

            TutorialObjectiveGuideUI guide = canvasGo.AddComponent<TutorialObjectiveGuideUI>();
            SerializedObject so = new SerializedObject(guide);
            so.FindProperty("stepTitleText").objectReferenceValue = titleTmp;
            so.FindProperty("stepBodyText").objectReferenceValue = bodyTmp;
            so.FindProperty("panelBackground").objectReferenceValue = bg;
            so.FindProperty("accentBar").objectReferenceValue = accentImg;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void EnsureEventSystemInScene(Scene scene)
        {
            EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject go = new GameObject("EventSystem");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        public static void SpawnGroundSparkle(Transform parent, string name, Vector2 pos, TrashItemData item)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparklePrefabPath);
            if (prefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = new Vector3(pos.x, pos.y, 0f);
            inst.transform.localScale = new Vector3(0.92f, 0.92f, 1f);

            SparkleTrashPickup pickup = inst.GetComponent<SparkleTrashPickup>();
            if (pickup != null)
            {
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("trashItem").objectReferenceValue = item;
                so.FindProperty("useGlobalInteractKey").boolValue = true;
                so.FindProperty("interactKey").intValue = (int)KeyCode.E;
                so.FindProperty("interactRadius").floatValue = 2.65f;
                so.ApplyModifiedPropertiesWithoutUndo();
                pickup.RefreshTrashVisual();
            }

            SpriteRenderer[] srs = inst.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i].sortingOrder < 5) srs[i].sortingOrder += 4;
            }
        }

        public static void SpawnTraditionalTrashBin(Transform parent, string name, Vector2 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrashBinPrefabPath);
            if (prefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = new Vector3(pos.x, pos.y, 0f);
            inst.transform.localScale = new Vector3(0.92f, 0.92f, 1f);

            TrashBagBin bin = inst.GetComponent<TrashBagBin>();
            if (bin != null)
            {
                SerializedObject so = new SerializedObject(bin);
                so.FindProperty("useGlobalInteractKey").boolValue = true;
                so.FindProperty("interactKey").intValue = (int)KeyCode.E;
                so.FindProperty("interactRadius").floatValue = 2.8f;
                so.FindProperty("lidOpenRadius").floatValue = 3.8f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            SpriteRenderer[] srs = inst.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i].sortingOrder < 6) srs[i].sortingOrder = 6;
            }
        }

        public static void SpawnGuardDog(Transform parent, string name, Vector2 pos, float leashRadius = 3.4f, float chaseSpeed = 3.8f)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardDogPrefabPath);
            if (prefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = new Vector3(pos.x, pos.y, 0f);

            LeashedDogObstacle dog = inst.GetComponent<LeashedDogObstacle>();
            if (dog != null)
            {
                SerializedObject so = new SerializedObject(dog);
                so.FindProperty("leashRadius").floatValue = leashRadius;
                so.FindProperty("chaseSpeed").floatValue = chaseSpeed;
                so.FindProperty("removeCarriedTrashOnly").boolValue = true;
                so.FindProperty("removeAllCarriedTrash").boolValue = true;
                so.FindProperty("barkCooldown").floatValue = 1.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // =========================================================================
        // PROVIDED TILESETS PROP SPRITE EXTRACTION (Assets/Imported tile maps/)
        // =========================================================================

        public static Dictionary<string, Sprite> EnsureProvidedPropSprites()
        {
            Directory.CreateDirectory(ProvidedPropsFolder);

            PropCropDef[] defs =
            {
                // Doors, Open Door Frames, Windows & Stairs (doorswindowsstairs_LRK.png: 736x256 = 46x16 tiles)
                new PropCropDef("door_arch", "doorswindowsstairs_LRK.png", 4, 1, 2, 3),
                new PropCropDef("door_arch_gray", "doorswindowsstairs_LRK.png", 4, 11, 2, 3),
                new PropCropDef("door_wood", "doorswindowsstairs_LRK.png", 7, 1, 2, 3),
                new PropCropDef("door_wood_open", "doorswindowsstairs_LRK.png", 10, 1, 2, 4),
                new PropCropDef("door_gray", "doorswindowsstairs_LRK.png", 7, 11, 2, 3),
                new PropCropDef("window_wood", "doorswindowsstairs_LRK.png", 13, 1, 3, 2),
                new PropCropDef("window_night", "doorswindowsstairs_LRK.png", 13, 3, 3, 2),
                new PropCropDef("window_white", "doorswindowsstairs_LRK.png", 13, 11, 3, 2),
                new PropCropDef("stairs_wood", "doorswindowsstairs_LRK.png", 19, 1, 2, 4),
                new PropCropDef("stairs_gray", "doorswindowsstairs_LRK.png", 19, 11, 2, 4),

                // Beds (beds_BR.png: 231x256)
                new PropCropDef("bed_red_single", "beds_BR.png", 1, 1, 2, 4),
                new PropCropDef("bed_red_double", "beds_BR.png", 4, 1, 3, 4),
                new PropCropDef("bed_white_single", "beds_BR.png", 8, 1, 2, 4),
                new PropCropDef("bed_white_double", "beds_BR.png", 11, 1, 3, 4),
                new PropCropDef("bed_gold_single", "beds_BR.png", 1, 6, 2, 4),
                new PropCropDef("bed_gold_double", "beds_BR.png", 4, 6, 3, 4),
                new PropCropDef("bed_dark_single", "beds_BR.png", 8, 6, 2, 4),
                new PropCropDef("bed_dark_double", "beds_BR.png", 11, 6, 3, 4),
                new PropCropDef("bed_blue_single", "beds_BR.png", 1, 11, 2, 4),
                new PropCropDef("bed_blue_double", "beds_BR.png", 4, 11, 3, 4),

                // Wardrobes, Dressers, Vanities, Nightstands (wardrobes_BR.png: 336x368)
                new PropCropDef("wardrobe_dark", "wardrobes_BR.png", 1, 2, 3, 4),
                new PropCropDef("wardrobe_tan", "wardrobes_BR.png", 1, 7, 3, 4),
                new PropCropDef("wardrobe_white", "wardrobes_BR.png", 1, 12, 3, 4),
                new PropCropDef("dresser_dark", "wardrobes_BR.png", 13, 1, 3, 3),
                new PropCropDef("dresser_dark_open", "wardrobes_BR.png", 17, 1, 3, 3),
                new PropCropDef("dresser_tan", "wardrobes_BR.png", 13, 7, 3, 3),
                new PropCropDef("dresser_tan_open", "wardrobes_BR.png", 17, 7, 3, 3),
                new PropCropDef("dresser_white", "wardrobes_BR.png", 13, 13, 3, 3),
                new PropCropDef("dresser_white_open", "wardrobes_BR.png", 17, 13, 3, 3),
                new PropCropDef("nightstand_dark", "wardrobes_BR.png", 10, 1, 1, 2),
                new PropCropDef("nightstand_tan", "wardrobes_BR.png", 10, 7, 1, 2),
                new PropCropDef("nightstand_white", "wardrobes_BR.png", 10, 13, 1, 2),
                new PropCropDef("vanity_dark", "wardrobes_BR.png", 1, 19, 3, 3),
                new PropCropDef("vanity_tan", "wardrobes_BR.png", 4, 19, 3, 3),
                new PropCropDef("vanity_white", "wardrobes_BR.png", 7, 19, 3, 3),
                new PropCropDef("bench_white", "wardrobes_BR.png", 2, 17, 3, 2),
                new PropCropDef("stool_white", "wardrobes_BR.png", 5, 17, 2, 1),

                // Kitchen (kitchen_LRK.png: 416x400 = 26x25)
                new PropCropDef("kitchen_u_brown", "kitchen_LRK.png", 1, 0, 10, 5),
                new PropCropDef("kitchen_u_tan", "kitchen_LRK.png", 1, 8, 10, 5),
                new PropCropDef("kitchen_u_white", "kitchen_LRK.png", 1, 16, 10, 5),
                new PropCropDef("kitchen_counter_brown", "kitchen_LRK.png", 1, 5, 10, 3),
                new PropCropDef("kitchen_counter_tan", "kitchen_LRK.png", 1, 13, 10, 3),
                new PropCropDef("kitchen_counter_white", "kitchen_LRK.png", 1, 21, 10, 3),
                new PropCropDef("kitchen_wallcab_brown", "kitchen_LRK.png", 12, 0, 8, 2),
                new PropCropDef("kitchen_wallcab_solid_brown", "kitchen_LRK.png", 12, 2, 8, 2),
                new PropCropDef("kitchen_wallcab_tan", "kitchen_LRK.png", 12, 8, 8, 2),
                new PropCropDef("kitchen_wallcab_white", "kitchen_LRK.png", 12, 16, 8, 2),
                new PropCropDef("kitchen_wallcab_sm_brown", "kitchen_LRK.png", 12, 0, 4, 2),
                new PropCropDef("kitchen_wallcab_sm_white", "kitchen_LRK.png", 12, 16, 4, 2),
                new PropCropDef("stove_brown", "kitchen_LRK.png", 12, 5, 2, 3),
                new PropCropDef("stove_white", "kitchen_LRK.png", 12, 21, 2, 3),
                new PropCropDef("fridge_white", "kitchen_LRK.png", 22, 1, 2, 4),
                new PropCropDef("fridge_white_open", "kitchen_LRK.png", 22, 5, 2, 4),
                new PropCropDef("fridge_stainless", "kitchen_LRK.png", 22, 11, 2, 4),
                new PropCropDef("fridge_stainless_open", "kitchen_LRK.png", 21, 16, 4, 4),

                // Cabinets, Bookcases & Desks (cabinets_LRK.png: 752x405 = 47x25)
                new PropCropDef("bookcase_brown", "cabinets_LRK.png", 1, 5, 3, 3),
                new PropCropDef("bookcase_med", "cabinets_LRK.png", 1, 13, 3, 3),
                new PropCropDef("bookcase_white", "cabinets_LRK.png", 1, 21, 3, 3),
                new PropCropDef("media_cab_brown", "cabinets_LRK.png", 5, 5, 3, 3),
                new PropCropDef("media_cab_med", "cabinets_LRK.png", 5, 13, 3, 3),
                new PropCropDef("media_cab_white", "cabinets_LRK.png", 5, 21, 3, 3),
                new PropCropDef("sideboard_brown", "cabinets_LRK.png", 13, 5, 3, 3),
                new PropCropDef("sideboard_med", "cabinets_LRK.png", 13, 13, 3, 3),
                new PropCropDef("sideboard_white", "cabinets_LRK.png", 13, 21, 3, 3),
                new PropCropDef("credenza_brown", "cabinets_LRK.png", 17, 5, 3, 3),
                new PropCropDef("credenza_med", "cabinets_LRK.png", 17, 13, 3, 3),
                new PropCropDef("credenza_white", "cabinets_LRK.png", 17, 21, 3, 3),
                new PropCropDef("low_bookcase_brown", "cabinets_LRK.png", 21, 6, 3, 2),
                new PropCropDef("low_bookcase_white", "cabinets_LRK.png", 21, 22, 3, 2),
                new PropCropDef("lowcab_brown", "cabinets_LRK.png", 25, 6, 3, 2),
                new PropCropDef("lowcab_med", "cabinets_LRK.png", 25, 14, 3, 2),
                new PropCropDef("lowcab_white", "cabinets_LRK.png", 25, 22, 3, 2),
                new PropCropDef("desk_brown", "cabinets_LRK.png", 33, 6, 3, 2),
                new PropCropDef("desk_med", "cabinets_LRK.png", 33, 14, 3, 2),
                new PropCropDef("desk_white", "cabinets_LRK.png", 33, 22, 3, 2),
                new PropCropDef("drawer_desk_brown", "cabinets_LRK.png", 39, 2, 3, 2),
                new PropCropDef("drawer_desk_med", "cabinets_LRK.png", 39, 10, 3, 2),
                new PropCropDef("drawer_desk_white", "cabinets_LRK.png", 39, 18, 3, 2),
                new PropCropDef("console_brown", "cabinets_LRK.png", 43, 2, 3, 1),
                new PropCropDef("console_med", "cabinets_LRK.png", 43, 10, 3, 1),
                new PropCropDef("console_white", "cabinets_LRK.png", 43, 18, 3, 1),

                // Living Room & Dining (livingroom_LRK.png: 624x416 = 39x26)
                new PropCropDef("sofa_beige_down", "livingroom_LRK.png", 1, 2, 3, 2),
                new PropCropDef("sofa_beige_up", "livingroom_LRK.png", 5, 2, 3, 2),
                new PropCropDef("sofa_beige_right", "livingroom_LRK.png", 9, 1, 2, 3),
                new PropCropDef("sofa_beige_left", "livingroom_LRK.png", 12, 1, 2, 3),
                new PropCropDef("armchair_beige", "livingroom_LRK.png", 15, 2, 2, 2),
                new PropCropDef("sofa_gray_down", "livingroom_LRK.png", 1, 6, 3, 2),
                new PropCropDef("sofa_gray_up", "livingroom_LRK.png", 5, 6, 3, 2),
                new PropCropDef("sofa_gray_right", "livingroom_LRK.png", 9, 5, 2, 3),
                new PropCropDef("sofa_gray_left", "livingroom_LRK.png", 12, 5, 2, 3),
                new PropCropDef("armchair_gray", "livingroom_LRK.png", 15, 6, 2, 2),
                new PropCropDef("fireplace_stone", "livingroom_LRK.png", 30, 1, 2, 3),
                new PropCropDef("fireplace_brick", "livingroom_LRK.png", 30, 5, 2, 3),
                new PropCropDef("dining_table_light", "livingroom_LRK.png", 1, 10, 3, 2),
                new PropCropDef("dining_table_vert_light", "livingroom_LRK.png", 5, 9, 2, 3),
                new PropCropDef("dining_table_wood", "livingroom_LRK.png", 17, 10, 3, 2),
                new PropCropDef("dining_table_vert_dark", "livingroom_LRK.png", 21, 9, 2, 3),
                new PropCropDef("bistro_table_light", "livingroom_LRK.png", 1, 13, 2, 2),
                new PropCropDef("bistro_table_dark", "livingroom_LRK.png", 14, 13, 2, 2),
                new PropCropDef("chair_wood_down", "livingroom_LRK.png", 8, 9, 1, 2),
                new PropCropDef("chair_white_down", "livingroom_LRK.png", 4, 13, 1, 2),
                new PropCropDef("chair_white_up", "livingroom_LRK.png", 7, 13, 1, 2),
                new PropCropDef("chair_dark_down", "livingroom_LRK.png", 19, 13, 1, 2),
                new PropCropDef("coffee_table_brown", "livingroom_LRK.png", 35, 11, 3, 2),
                new PropCropDef("coffee_table_white", "livingroom_LRK.png", 35, 13, 3, 2),
                new PropCropDef("coffee_table_wood", "livingroom_LRK.png", 35, 15, 3, 2),
                new PropCropDef("tv_screen_off", "livingroom_LRK.png", 22, 21, 3, 2),
                new PropCropDef("tv_screen_on", "livingroom_LRK.png", 22, 23, 3, 2),
                new PropCropDef("speaker_dark", "livingroom_LRK.png", 18, 22, 1, 2),
                new PropCropDef("soundbar_dark", "livingroom_LRK.png", 19, 22, 3, 1),
                new PropCropDef("rug_cream_stripe", "livingroom_LRK.png", 1, 16, 4, 2),
                new PropCropDef("rug_cream_dots", "livingroom_LRK.png", 9, 16, 4, 2),
                new PropCropDef("rug_red_stripe", "livingroom_LRK.png", 1, 21, 4, 2),
                new PropCropDef("rug_red_dots", "livingroom_LRK.png", 9, 21, 4, 2),
                new PropCropDef("rug_runner_cream", "livingroom_LRK.png", 21, 16, 4, 1),
                new PropCropDef("rug_round_cream", "livingroom_LRK.png", 26, 16, 3, 2),
                new PropCropDef("rug_round_gray", "livingroom_LRK.png", 26, 20, 3, 2),

                // Bathroom Fixtures, Cabinets & Textiles
                new PropCropDef("bathtub_empty", "fixtures_BA.png", 1, 1, 4, 2),
                new PropCropDef("bathtub_water", "fixtures_BA.png", 1, 4, 4, 2),
                new PropCropDef("bath_sink_light", "fixtures_BA.png", 6, 1, 3, 2),
                new PropCropDef("bath_sink_dark", "fixtures_BA.png", 6, 4, 3, 2),
                new PropCropDef("toilet", "fixtures_BA.png", 10, 1, 2, 3),
                new PropCropDef("bath_cab_low_white", "cabinets_BA.png", 1, 1, 2, 2),
                new PropCropDef("bath_cab_low_wood", "cabinets_BA.png", 1, 3, 2, 2),
                new PropCropDef("bath_cab_tall_white", "cabinets_BA.png", 6, 1, 1, 3),
                new PropCropDef("bath_cab_tall_wood", "cabinets_BA.png", 4, 1, 1, 3),
                new PropCropDef("bath_mat_mint", "textiles_BA.png", 1, 4, 4, 2),
                new PropCropDef("bath_mat_blue", "textiles_BA.png", 7, 4, 4, 2),
                new PropCropDef("bath_mat_sage", "textiles_BA.png", 13, 4, 4, 2),
                new PropCropDef("shower_curtain_cream", "textiles_BA.png", 1, 7, 3, 3),
                new PropCropDef("shower_curtain_blue", "textiles_BA.png", 7, 7, 3, 3),

                // Decorations (decorations_LRK.png & decorations_BR.png)
                new PropCropDef("floor_lamp_tripod", "decorations_LRK.png", 1, 1, 1, 3),
                new PropCropDef("floor_lamp_wood", "decorations_LRK.png", 3, 1, 1, 3),
                new PropCropDef("floor_lamp_modern", "decorations_LRK.png", 5, 1, 1, 3),
                new PropCropDef("table_lamp", "decorations_LRK.png", 7, 1, 2, 2),
                new PropCropDef("painting_city", "decorations_LRK.png", 7, 4, 2, 1),
                new PropCropDef("painting_hills", "decorations_LRK.png", 7, 6, 2, 1),
                new PropCropDef("tall_mirror", "decorations_LRK.png", 10, 4, 1, 3),
                new PropCropDef("plant_broadleaf", "decorations_LRK.png", 1, 5, 1, 2),
                new PropCropDef("plant_bamboo", "decorations_LRK.png", 3, 5, 1, 2),
                new PropCropDef("plant_bushy", "decorations_LRK.png", 5, 5, 1, 2),
                new PropCropDef("wall_clock", "decorations_LRK.png", 1, 8, 1, 1),
                new PropCropDef("painting_sunset", "decorations_BR.png", 8, 1, 3, 2),
                new PropCropDef("rug_navy_large", "decorations_BR.png", 6, 8, 4, 3),
                new PropCropDef("rug_oval_cream", "decorations_BR.png", 1, 8, 4, 3),
                new PropCropDef("fairy_lights", "decorations_BR.png", 6, 5, 3, 2)
            };

            Dictionary<string, Texture2D> sheetCache = new Dictionary<string, Texture2D>();
            List<string> createdPaths = new List<string>(defs.Length);

            try
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    PropCropDef def = defs[i];
                    string sheetPath = ImportedTilemapsRoot + "/" + def.SheetRelPath;
                    if (!File.Exists(sheetPath)) continue;

                    if (!sheetCache.TryGetValue(sheetPath, out Texture2D srcTex))
                    {
                        srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        srcTex.LoadImage(File.ReadAllBytes(sheetPath));
                        sheetCache[sheetPath] = srcTex;
                    }

                    int px = Mathf.Max(0, def.Col * 16);
                    int pw = def.WidthTiles * 16;
                    int ph = def.HeightTiles * 16;
                    int py = srcTex.height - (def.Row + def.HeightTiles) * 16;

                    if (py < 0)
                    {
                        ph += py;
                        py = 0;
                    }
                    if (px + pw > srcTex.width) pw = srcTex.width - px;
                    if (py + ph > srcTex.height) ph = srcTex.height - py;
                    if (pw <= 0 || ph <= 0) continue;

                    Color[] pixels = srcTex.GetPixels(px, py, pw, ph);
                    Texture2D dst = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
                    dst.SetPixels(pixels);

                    if (def.Name.StartsWith("kitchen_u_", StringComparison.Ordinal))
                    {
                        for (int y = 0; y < 6 && y < ph; y++)
                        {
                            for (int x = 34; x < pw - 34; x++)
                            {
                                dst.SetPixel(x, y, Color.clear);
                            }
                        }
                    }

                    dst.Apply();
                    string outPath = ProvidedPropsFolder + "/" + def.Name + ".png";
                    File.WriteAllBytes(outPath, dst.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(dst);
                    createdPaths.Add(outPath);
                }
            }
            finally
            {
                foreach (Texture2D tex in sheetCache.Values)
                {
                    if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                }
            }

            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < createdPaths.Count; i++)
                {
                    ConfigureSpriteImporter(createdPaths[i], 16f);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            return LoadProvidedPropsFresh();
        }

        /// <summary>
        /// Freshly loads all cropped prop sprites from Assets/Map/ProvidedHouseProps/ after any scene load
        /// so Unity's Resources.UnloadUnusedAssets() on NewScene/OpenScene can never invalidate cached sprites.
        /// </summary>
        public static Dictionary<string, Sprite> LoadProvidedPropsFresh()
        {
            Dictionary<string, Sprite> result = new Dictionary<string, Sprite>();
            if (!Directory.Exists(ProvidedPropsFolder)) return result;

            string[] pngs = Directory.GetFiles(ProvidedPropsFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < pngs.Length; i++)
            {
                string assetPath = pngs[i].Replace("\\", "/");
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sp != null)
                {
                    result[Path.GetFileNameWithoutExtension(assetPath)] = sp;
                }
            }
            return result;
        }

        public static void ConfigureSpriteImporter(string assetPath, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (ti.spriteImportMode != SpriteImportMode.Single)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.01f)
            {
                ti.spritePixelsPerUnit = ppu;
                dirty = true;
            }
            if (ti.filterMode != FilterMode.Point)
            {
                ti.filterMode = FilterMode.Point;
                dirty = true;
            }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
                dirty = true;
            }

            if (dirty) ti.SaveAndReimport();
        }
    }
}
