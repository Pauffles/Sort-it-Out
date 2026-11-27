using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace GenSanPlazaEditor
{
    /// <summary>
    /// Builds a roamable top-down map of General Santos City Plaza (Plaza Heneral Santos) inside
    /// Assets/Scenes/Black.unity, using a 16x16 / 16 PPU Tilemap and pixel art in the style of the
    /// Level 1 tilesets (floors, doors and windows are cut from those same sheets).
    /// World units: 1 unit = 1 tile. Cell (0,0) is the centre of the plaza.
    /// </summary>
    [InitializeOnLoad]
    public static class GenSanPlazaMapBuilder
    {
        private const string BlackScenePath = "Assets/Scenes/Black.unity";
        private const string PlayerPrefabPath = "Assets/PREFABS/Idle.prefab";
        private const string MapRootName = "GenSanPlaza_MapRoot";
        private const string TileAssetFolder = GenSanPlazaArt.Root + "/TileAssets";
        private const string AutoBuildPrefKey = "SortItOut_GenSanPlaza_Built_v2_Level1Style";

        // Map extents in cells (inclusive)
        private const int MinX = -48, MaxX = 47, MinY = -38, MaxY = 38;

        private static Dictionary<string, TileBase> tiles;

        static GenSanPlazaMapBuilder()
        {
            if (Application.isBatchMode) return;
            if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty && active.path != BlackScenePath)
                {
                    Debug.Log("[GenSanPlaza] Ready. Save your open scene, then run 'Tools > GenSan Plaza > Build Map in Black Scene'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildMapInBlackScene();
            };
        }

        [MenuItem("Tools/GenSan Plaza/Build Map in Black Scene")]
        public static void BuildMapInBlackScene()
        {
            ArtSet art = GenSanPlazaArt.Generate();
            CreateTileAssets(art);

            Scene scene = EditorSceneManager.OpenScene(BlackScenePath, OpenSceneMode.Single);

            Camera mainCam = null;
            Light2D globalLight = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == MapRootName || go.name == "Player" || go.name == "BALL" || go.name.StartsWith("Grid"))
                {
                    Object.DestroyImmediate(go);
                    continue;
                }
                if (go.GetComponent<Camera>() != null) mainCam = go.GetComponent<Camera>();
                if (go.GetComponent<Light2D>() != null) globalLight = go.GetComponent<Light2D>();
            }

            if (globalLight == null)
            {
                GameObject lightGo = new GameObject("Global Light 2D");
                globalLight = lightGo.AddComponent<Light2D>();
                globalLight.lightType = Light2D.LightType.Global;
                globalLight.intensity = 1f;
                globalLight.color = Color.white;
            }

            GameObject mapRoot = new GameObject(MapRootName);
            GameObject gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(mapRoot.transform, false);
            gridGo.AddComponent<Grid>();

            Tilemap ground = MakeTilemap("Ground", gridGo.transform, -30);
            Tilemap paving = MakeTilemap("Paving", gridGo.transform, -26);
            Tilemap roads = MakeTilemap("Roads", gridGo.transform, -22);
            Tilemap plaza = MakeTilemap("Plaza", gridGo.transform, -20);
            Tilemap marks = MakeTilemap("RoadMarkings", gridGo.transform, -18);
            Tilemap decor = MakeTilemap("PlazaGardens", gridGo.transform, -16);

            PaintGround(ground);
            PaintPaving(paving);
            PaintRoads(roads, marks);
            PaintPlaza(plaza, decor);

            Transform buildings = Group("Buildings", mapRoot.transform);
            Transform props = Group("PlazaProps", mapRoot.transform);
            Transform street = Group("StreetProps", mapRoot.transform);
            Transform labels = Group("Labels", mapRoot.transform);
            Transform bounds = Group("Boundaries", mapRoot.transform);

            PlaceBuildings(art, buildings, labels);
            PlacePlazaProps(art, props, labels);
            PlaceStreetProps(art, street, labels);
            PlaceBoundaries(bounds);

            GameObject player = SpawnPlayer(new Vector3(0.5f, -10.5f, 0f));

            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 9f;
            mainCam.backgroundColor = new Color32(150, 190, 112, 255);
            mainCam.transform.position = new Vector3(0.5f, -10.5f, -10f);

            CameraFollow follow = mainCam.GetComponent<CameraFollow>();
            if (follow == null) follow = mainCam.gameObject.AddComponent<CameraFollow>();
            follow.target = player != null ? player.transform : null;
            follow.smoothSpeed = 6f;
            follow.offset = new Vector3(0f, 0f, -10f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, BlackScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[GenSanPlaza] Built General Santos City Plaza map (Level 1 tile style) in " + BlackScenePath);
        }

        // ------------------------------------------------------------------ TILES

        private static void CreateTileAssets(ArtSet art)
        {
            if (!AssetDatabase.IsValidFolder(TileAssetFolder))
                AssetDatabase.CreateFolder(GenSanPlazaArt.Root, "TileAssets");

            tiles = new Dictionary<string, TileBase>();
            foreach (KeyValuePair<string, Sprite> kv in art.Sprites)
            {
                if (!kv.Key.StartsWith("t_")) continue;
                string name = kv.Key.Substring(2);
                string path = TileAssetFolder + "/" + name + ".asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }
                tile.sprite = kv.Value;
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                tiles[name] = tile;
            }
            AssetDatabase.SaveAssets();
        }

        private static Transform Group(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Tilemap MakeTilemap(string name, Transform parent, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = "Default";
            tr.sortingOrder = order;
            return tm;
        }

        private static void Fill(Tilemap tm, string tile, int x0, int y0, int x1, int y1)
        {
            int w = x1 - x0 + 1;
            int h = y1 - y0 + 1;
            if (w <= 0 || h <= 0) return;
            TileBase t = tiles[tile];
            TileBase[] arr = new TileBase[w * h];
            for (int i = 0; i < arr.Length; i++) arr[i] = t;
            tm.SetTilesBlock(new BoundsInt(x0, y0, 0, w, h, 1), arr);
        }

        private static void SetCell(Tilemap tm, string tile, int x, int y)
        {
            tm.SetTile(new Vector3Int(x, y, 0), tiles[tile]);
        }

        // ------------------------------------------------------------------ PAINTING

        private static void PaintGround(Tilemap ground)
        {
            string[] variants = { "grass_a", "grass_b", "grass_c" };
            for (int y = MinY; y <= MaxY; y++)
            {
                for (int x = MinX; x <= MaxX; x++)
                {
                    int h = Mathf.Abs((x * 73856093) ^ (y * 19349663)) % 100;
                    string t = h < 62 ? variants[0] : (h < 90 ? variants[1] : variants[2]);
                    SetCell(ground, t, x, y);
                }
            }
        }

        private static void PaintPaving(Tilemap p)
        {
            // Courtyards / lots behind the buildings
            Fill(p, "floor_light", MinX, 23, MaxX, MaxY);       // north (City Hall side)
            Fill(p, "floor_light", MinX, MinY, MaxX, -23);      // south (Pioneer side)
            Fill(p, "floor_light", MinX, -13, -29, 13);         // west strip
            Fill(p, "floor_light", 29, -13, MaxX, 13);          // east strip

            // Sidewalks along every avenue (roads are painted over these)
            Fill(p, "floor_mid", MinX, 14, MaxX, 15);
            Fill(p, "floor_mid", MinX, 21, MaxX, 22);
            Fill(p, "floor_mid", MinX, -15, MaxX, -14);
            Fill(p, "floor_mid", MinX, -22, MaxX, -21);
            Fill(p, "floor_mid", -28, MinY, -27, MaxY);
            Fill(p, "floor_mid", -21, MinY, -20, MaxY);
            Fill(p, "floor_mid", 20, MinY, 21, MaxY);
            Fill(p, "floor_mid", 27, MinY, 28, MaxY);
        }

        private static void PaintRoads(Tilemap roads, Tilemap marks)
        {
            // Pendatun Ave (north), Pioneer Ave (south), Pres. Sergio Osmena Ave (west), Roxas East Ave (east)
            Fill(roads, "floor_dark", MinX, 16, MaxX, 20);
            Fill(roads, "floor_dark", MinX, -20, MaxX, -16);
            Fill(roads, "floor_dark", -26, MinY, -22, MaxY);
            Fill(roads, "floor_dark", 22, MinY, 26, MaxY);

            // Dashed centre lines
            for (int x = MinX; x <= MaxX; x += 2)
            {
                bool nearOsmena = x >= -27 && x <= -21;
                bool nearRoxas = x >= 21 && x <= 27;
                bool nearPath = x >= -3 && x <= 3;
                if (nearOsmena || nearRoxas || nearPath) continue;
                SetCell(marks, "dash_h", x, 18);
                SetCell(marks, "dash_h", x, -18);
            }
            for (int y = MinY; y <= MaxY; y += 2)
            {
                bool nearPend = y >= 15 && y <= 21;
                bool nearPion = y >= -21 && y <= -15;
                bool nearPath = y >= -3 && y <= 3;
                if (nearPend || nearPion || nearPath) continue;
                SetCell(marks, "dash_v", -24, y);
                SetCell(marks, "dash_v", 24, y);
            }

            // Zebra crossings lined up with the plaza's cardinal paths
            Fill(marks, "zebra_h", -2, 16, 2, 20);
            Fill(marks, "zebra_h", -2, -20, 2, -16);
            Fill(marks, "zebra_v", -26, -2, -22, 2);
            Fill(marks, "zebra_v", 22, -2, 26, 2);
        }

        private static void PaintPlaza(Tilemap plaza, Tilemap gardens)
        {
            // Cardinal pavers + approach to City Hall
            Fill(plaza, "floor_light", -2, -13, 2, 13);
            Fill(plaza, "floor_light", -19, -2, 19, 2);
            Fill(plaza, "floor_light", -2, 21, 2, 23);

            // Inner promenade ring
            Fill(plaza, "floor_light", -19, 11, 19, 11);
            Fill(plaza, "floor_light", -19, -11, 19, -11);
            Fill(plaza, "floor_light", -17, -11, -17, 11);
            Fill(plaza, "floor_light", 17, -11, 17, 11);

            // Central circle: brick ring, light apron, stone core under the Paulino Santos shrine
            for (int y = -9; y <= 9; y++)
            {
                for (int x = -9; x <= 9; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    if (d > 8.4f) continue;
                    string t = d > 5.8f ? "brick" : (d > 2.8f ? "floor_light" : "floor_mid");
                    SetCell(plaza, t, x, y);
                }
            }

            // Hedge-lined flower beds
            Bed(gardens, -19, 12, 7, 2);
            Bed(gardens, 13, 12, 7, 2);
            Bed(gardens, -19, -13, 7, 2);
            Bed(gardens, 13, -13, 7, 2);
            Bed(gardens, -12, 5, 5, 3);
            Bed(gardens, 8, -9, 5, 3);
        }

        private static void Bed(Tilemap tm, int x0, int y0, int w, int h)
        {
            Fill(tm, "hedge", x0, y0, x0 + w - 1, y0 + h - 1);
            if (w > 2 && h > 2) Fill(tm, "flowers", x0 + 1, y0 + 1, x0 + w - 2, y0 + h - 2);
        }

        // ------------------------------------------------------------------ OBJECTS

        private static void PlaceBuildings(ArtSet art, Transform parent, Transform labels)
        {
            // North, facing Pendatun Avenue
            Build(art, parent, labels, "bldg_osmena_commercial", -46, 24);
            Build(art, parent, labels, "bldg_annex_w", -19, 24);
            Build(art, parent, labels, "bldg_city_hall", -10, 24);
            Build(art, parent, labels, "bldg_annex_e", 12, 24);
            Build(art, parent, labels, "bldg_sydney_hotel", 31, 24);

            // East of Roxas East Avenue
            Build(art, parent, labels, "bldg_arcade", 31, 3);
            Build(art, parent, labels, "bldg_diner", 31, -13);

            // West of Pres. Sergio Osmena Avenue
            Build(art, parent, labels, "bldg_bookstore", -46, 3);
            Build(art, parent, labels, "bldg_rhu", -46, -13);

            // South, facing Pioneer Avenue (top edge stays at y = -24)
            Build(art, parent, labels, "bldg_uccp", -46, -34);
            Build(art, parent, labels, "bldg_cafe", -19, -33);
            Build(art, parent, labels, "bldg_rmmc", 4, -36);
            Build(art, parent, labels, "bldg_mall", 31, -35);
        }

        private static void Build(ArtSet art, Transform parent, Transform labels, string key, int x0, int y0)
        {
            BuildingSpec spec = GenSanPlazaArt.Buildings.Find(b => b.Key == key);
            Sprite sp = art.Get(key);
            float w = spec.Tw;
            float h = spec.Th;

            GameObject go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x0 + w / 2f, y0 + h / 2f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w - 0.2f, h - 0.6f);
            col.offset = new Vector2(0f, 0.2f);

            float labelY = y0 + spec.FacadeTiles + Mathf.Min(1.4f, spec.RoofTiles * 0.5f);
            Label(labels, spec.Label, new Vector2(x0 + w / 2f, labelY), 0.9f, Color.white, true);
        }

        private static GameObject Prop(ArtSet art, Transform parent, string key, Vector2 bottomCenter,
            Vector2 colSize, float colBottom, bool split, int order, float rotZ = 0f)
        {
            Sprite baseSprite = art.Get(split ? key + "_base" : key);
            float w = baseSprite.bounds.size.x;
            float h = baseSprite.bounds.size.y;

            GameObject go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(bottomCenter.x, bottomCenter.y + h / 2f, 0f);
            if (!Mathf.Approximately(rotZ, 0f)) go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = baseSprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = order;

            if (split)
            {
                GameObject top = new GameObject(key + "_top");
                top.transform.SetParent(go.transform, false);
                SpriteRenderer tsr = top.AddComponent<SpriteRenderer>();
                tsr.sprite = art.Get(key + "_top");
                tsr.sortingLayerName = "Default";
                tsr.sortingOrder = 15;
            }

            if (colSize != Vector2.zero)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = new Vector2(0f, -h / 2f + colBottom + colSize.y / 2f);
            }
            return go;
        }

        private static void PlacePlazaProps(ArtSet art, Transform parent, Transform labels)
        {
            // Centrepiece: General Paulino Santos Shrine and Monument
            Prop(art, parent, "monument", new Vector2(0.5f, -1.2f), new Vector2(4.4f, 1.8f), 0.2f, true, 5);
            Label(labels, "GENERAL PAULINO SANTOS SHRINE", new Vector2(0.5f, -2.6f), 0.8f, Color.white, true);

            // Philippine flags either side of the shrine
            Prop(art, parent, "flagpole", new Vector2(-4.5f, 2.5f), new Vector2(0.6f, 0.4f), 0.1f, true, 5);
            Prop(art, parent, "flagpole", new Vector2(5.5f, 2.5f), new Vector2(0.6f, 0.4f), 0.1f, true, 5);

            // #GenSan signage on the south promenade
            Prop(art, parent, "gensan_sign", new Vector2(-8f, -12.6f), new Vector2(5.6f, 0.7f), 0.1f, false, 5);
            Label(labels, "#GenSan", new Vector2(-8f, -13.2f), 0.7f, new Color(1f, 0.95f, 0.65f), false);

            // Dadiangas Tree (NW), Fountain (NE), Bantayog ng Wika + Matutum rocks (SW)
            Prop(art, parent, "tree", new Vector2(-11.5f, 6.5f), new Vector2(0.9f, 0.5f), 0f, true, 5);
            Label(labels, "THE DADIANGAS TREE", new Vector2(-11.5f, 5.6f), 0.7f, Color.white, true);

            Prop(art, parent, "fountain", new Vector2(11.5f, 6.5f), new Vector2(3.4f, 3.4f), 0.2f, false, 5);
            Label(labels, "PLAZA FOUNTAIN", new Vector2(11.5f, 5.6f), 0.7f, Color.white, true);

            Prop(art, parent, "bantayog", new Vector2(-12.5f, -8.5f), new Vector2(1.6f, 0.9f), 0.2f, true, 5);
            Label(labels, "BANTAYOG NG WIKA", new Vector2(-12.5f, -9.5f), 0.7f, Color.white, true);
            Prop(art, parent, "rocks", new Vector2(-8.5f, -9.2f), new Vector2(2.4f, 0.9f), 0.1f, false, 5);

            // Park benches
            Vector2[] benchesH = { new Vector2(-6f, 3.6f), new Vector2(7f, 3.6f), new Vector2(-6f, -3.6f), new Vector2(7f, -3.6f), new Vector2(-9f, 10f), new Vector2(10f, 10f) };
            foreach (Vector2 p in benchesH)
                Prop(art, parent, "bench_h", p, new Vector2(1.8f, 0.6f), 0.2f, false, 4);
            Vector2[] benchesV = { new Vector2(-15.5f, 6f), new Vector2(16.5f, 6f), new Vector2(-15.5f, -6f), new Vector2(16.5f, -6f) };
            foreach (Vector2 p in benchesV)
                Prop(art, parent, "bench_v", p, new Vector2(0.6f, 1.8f), 0.2f, false, 4);

            // Solar lamps
            Vector2[] lamps = { new Vector2(-3.5f, 10f), new Vector2(4.5f, 10f), new Vector2(-3.5f, -10f), new Vector2(4.5f, -10f), new Vector2(-17.5f, 12f), new Vector2(18.5f, 12f), new Vector2(-17.5f, -12f), new Vector2(18.5f, -12f), new Vector2(-14f, 3.5f), new Vector2(15f, 3.5f), new Vector2(-14f, -3.5f), new Vector2(15f, -3.5f) };
            foreach (Vector2 p in lamps)
                Prop(art, parent, "lamp", p, new Vector2(0.5f, 0.4f), 0.1f, true, 5);

            // Tropical trees and bushes
            Vector2[] trees = { new Vector2(-16.5f, 8f), new Vector2(-6f, 8.5f), new Vector2(6f, 9f), new Vector2(15.5f, 8.5f), new Vector2(-16.5f, -6.5f), new Vector2(15.5f, -6.5f), new Vector2(5f, -7.5f), new Vector2(-4f, -8f) };
            foreach (Vector2 p in trees)
                Prop(art, parent, "tree", p, new Vector2(0.9f, 0.5f), 0f, true, 5);

            Vector2[] bushes = { new Vector2(-7f, 5.5f), new Vector2(8f, 5.5f), new Vector2(-17.5f, 4f), new Vector2(18.5f, 4f), new Vector2(-17.5f, -4f), new Vector2(18.5f, -4f), new Vector2(-5.5f, -11.8f), new Vector2(6.5f, -11.8f) };
            foreach (Vector2 p in bushes)
                Prop(art, parent, "bush", p, new Vector2(1.2f, 0.6f), 0.1f, false, 3);
        }

        private static void PlaceStreetProps(ArtSet art, Transform parent, Transform labels)
        {
            // Waiting sheds for multicabs and tricycles
            Prop(art, parent, "shed", new Vector2(10f, 14.2f), new Vector2(3.6f, 0.9f), 0.2f, true, 5);
            Label(labels, "MULTICAB & TRICYCLE BAY", new Vector2(10f, 13.6f), 0.6f, new Color(1f, 0.92f, 0.55f), false);
            Prop(art, parent, "shed", new Vector2(-10f, -14.8f), new Vector2(3.6f, 0.9f), 0.2f, true, 5);

            // Pioneer clock tower on the south side
            Prop(art, parent, "clock_tower", new Vector2(0.5f, -28f), new Vector2(2.2f, 1.2f), 0.2f, true, 5);
            Label(labels, "PIONEER CLOCK TOWER", new Vector2(0.5f, -29f), 0.7f, Color.white, true);

            // Parked orange multicabs and tricycles on the avenues
            Prop(art, parent, "multicab", new Vector2(14f, 16.2f), new Vector2(2.7f, 1.1f), 0.1f, false, 5);
            Prop(art, parent, "tricycle", new Vector2(-12f, 16.2f), new Vector2(1.8f, 1.0f), 0.1f, false, 5);
            Prop(art, parent, "multicab", new Vector2(-14f, -17.6f), new Vector2(2.7f, 1.1f), 0.1f, false, 5);
            Prop(art, parent, "multicab", new Vector2(15f, -19.6f), new Vector2(2.7f, 1.1f), 0.1f, false, 5);
            Prop(art, parent, "tricycle", new Vector2(8f, -17.6f), new Vector2(1.8f, 1.0f), 0.1f, false, 5);
            Prop(art, parent, "tricycle", new Vector2(-23.5f, -8f), new Vector2(1.8f, 1.0f), 0.1f, false, 5, 90f);
            Prop(art, parent, "multicab", new Vector2(-24.5f, 8f), new Vector2(2.7f, 1.1f), 0.1f, false, 5, 90f);

            // Road names
            Color roadText = new Color(1f, 0.96f, 0.8f);
            Label(labels, "PENDATUN AVENUE", new Vector2(-12f, 19f), 0.8f, roadText, false);
            Label(labels, "PENDATUN AVENUE", new Vector2(13f, 19.5f), 0.8f, roadText, false);
            Label(labels, "PIONEER AVENUE", new Vector2(-12f, -19f), 0.8f, roadText, false);
            Label(labels, "PIONEER AVENUE", new Vector2(13f, -19f), 0.8f, roadText, false);
            Label(labels, "PRES. SERGIO OSMENA AVE", new Vector2(-24f, 8f), 0.8f, roadText, false, 90f);
            Label(labels, "ROXAS EAST AVENUE", new Vector2(24f, 8f), 0.8f, roadText, false, -90f);

            // Avenue lamps and shade trees along the sidewalks
            Vector2[] lamps = { new Vector2(-29.5f, 12f), new Vector2(-29.5f, -12f), new Vector2(29.5f, 12f), new Vector2(29.5f, -12f), new Vector2(-15f, 21f), new Vector2(15f, 21f), new Vector2(-15f, -22f), new Vector2(15f, -22f) };
            foreach (Vector2 p in lamps)
                Prop(art, parent, "lamp", p, new Vector2(0.5f, 0.4f), 0.1f, true, 5);

            Vector2[] trees = { new Vector2(-18f, 21.8f), new Vector2(18f, 21.8f), new Vector2(-7f, 21.8f), new Vector2(7f, 21.8f), new Vector2(-18f, -21.2f), new Vector2(18f, -21.2f), new Vector2(-29f, 0f), new Vector2(29f, 0f) };
            foreach (Vector2 p in trees)
                Prop(art, parent, "tree", p, new Vector2(0.9f, 0.5f), 0f, true, 5);
        }

        private static void PlaceBoundaries(Transform parent)
        {
            Boundary(parent, "North", new Vector2(0.5f, MaxY + 3f), new Vector2(110f, 2f));
            Boundary(parent, "South", new Vector2(0.5f, MinY - 2f), new Vector2(110f, 2f));
            Boundary(parent, "West", new Vector2(MinX - 1f, 0.5f), new Vector2(2f, 90f));
            Boundary(parent, "East", new Vector2(MaxX + 2f, 0.5f), new Vector2(2f, 90f));
        }

        private static void Boundary(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject("Boundary_" + name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>().size = size;
        }

        private static GameObject SpawnPlayer(Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject player;
            if (prefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                player.name = "Player";
            }
            else
            {
                player = new GameObject("Player");
                player.AddComponent<Rigidbody2D>();
                player.AddComponent<BoxCollider2D>();
                player.AddComponent<PlayerMovement>();
            }
            player.transform.position = pos;

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
            foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 10;
            }
            return player;
        }

        // ------------------------------------------------------------------ LABELS

        private static void Label(Transform parent, string text, Vector2 pos, float size, Color color, bool plate, float rotZ = 0f)
        {
            GameObject go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            if (!Mathf.Approximately(rotZ, 0f)) go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = 0.045f * size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingLayerName = "Default";
            mr.sortingOrder = 21;

            if (plate)
            {
                float w = Mathf.Max(text.Length * 0.215f * size, 1f) + 0.5f;
                GameObject p = new GameObject("Plate");
                p.transform.SetParent(go.transform, false);
                p.transform.localPosition = Vector3.zero;
                p.transform.localScale = new Vector3(w, 0.8f * size + 0.1f, 1f);
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GenSanPlazaArt.ArtFolder + "/ui_white.png");
                sr.color = new Color(0.25f, 0.16f, 0.09f, 0.78f);
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 20;
            }
        }
    }
}
