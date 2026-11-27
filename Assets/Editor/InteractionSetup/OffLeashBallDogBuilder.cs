using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Builds Assets/PREFABS/OffLeashBallDogObstacle.prefab (off-leash soccer-ball targeting dog:
    /// 3s aim -> shoot like a soccer ball -> 5s miss cooldown -> repeat)
    /// and places 1 instance EXCLUSIVELY inside Assets/Levels/TEST AREA.unity.
    /// NEVER adds it to Tutorial or Levels 1-4.
    /// </summary>
    [InitializeOnLoad]
    public static class OffLeashBallDogBuilder
    {
        private const string AutoBuildPrefKey = "SortItOut_OffLeashBallDogTestArea_v1";

        public const string PrefabPath = "Assets/PREFABS/OffLeashBallDogObstacle.prefab";
        private const string IdleSpritePath = "Assets/Interaction/Sprites/dog_offleash_idle.png";
        private const string BallSpritePath = "Assets/Interaction/Sprites/dog_offleash_ball.png";
        private const string AlertSpritePath = "Assets/Interaction/Sprites/alert_bang.png";
        private const string AimMaterialPath = "Assets/Interaction/Materials/OffLeashDogAimLine.mat";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string SfxBarkPath = "Assets/Resources/Audio/sfx_dog_bark.wav";
        private const string SfxHitPath = "Assets/Resources/Audio/sfx_dog_bite.wav";
        private const string TestAreaScenePath = "Assets/Levels/TEST AREA.unity";

        static OffLeashBallDogBuilder()
        {
            if (Application.isBatchMode) return;
            if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.Log("[OffLeashBallDogBuilder] Scripts compiled! Save your active scene and run Tools > Sort It Out > Build Off-Leash Ball Dog Prefab & Add to TEST AREA.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildPrefabAndPlaceInTestArea();
            };
        }

        [MenuItem("Tools/Sort It Out/Build Off-Leash Ball Dog Prefab & Add to TEST AREA")]
        public static void BuildPrefabAndPlaceInTestArea()
        {
            EditorPrefs.SetBool(AutoBuildPrefKey, true);

            GameObject prefab = BuildOffLeashBallDogPrefab();
            if (prefab == null) return;

            if (File.Exists(TestAreaScenePath))
            {
                Scene scene = EditorSceneManager.OpenScene(TestAreaScenePath, OpenSceneMode.Single);
                GameObject playable = GameObject.Find("PlayableTrashAndBins");
                SpawnInTestArea(scene, playable != null ? playable.transform : null);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, TestAreaScenePath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OffLeashBallDogBuilder] Built Assets/PREFABS/OffLeashBallDogObstacle.prefab and placed it in Assets/Levels/TEST AREA.unity ONLY (Levels 1-4 untouched)!");
        }

        public static GameObject BuildOffLeashBallDogPrefab()
        {
            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(IdleSpritePath, 16f);
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(BallSpritePath, 16f);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            Sprite idleSp = AssetDatabase.LoadAssetAtPath<Sprite>(IdleSpritePath);
            Sprite ballSp = AssetDatabase.LoadAssetAtPath<Sprite>(BallSpritePath);
            Sprite alertSp = AssetDatabase.LoadAssetAtPath<Sprite>(AlertSpritePath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            AudioClip barkClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxBarkPath);
            AudioClip hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxHitPath);

            // Ensure a persistent Sprites/Default material asset for the aim LineRenderer (prevents unsaved/pink materials in prefabs)
            Directory.CreateDirectory(Path.GetDirectoryName(AimMaterialPath));
            Material aimMat = AssetDatabase.LoadAssetAtPath<Material>(AimMaterialPath);
            if (aimMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    aimMat = new Material(sh);
                    AssetDatabase.CreateAsset(aimMat, AimMaterialPath);
                }
            }

            GameObject root = new GameObject("OffLeashBallDogObstacle");
            try
            {
                CircleCollider2D triggerCol = root.AddComponent<CircleCollider2D>();
                triggerCol.isTrigger = true;
                triggerCol.radius = 0.55f;

                // Visual dog body child (scales/rotates cleanly without moving root status text)
                GameObject visGo = new GameObject("DogVisual");
                visGo.transform.SetParent(root.transform, false);
                visGo.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
                SpriteRenderer dogSr = visGo.AddComponent<SpriteRenderer>();
                dogSr.sprite = idleSp;
                dogSr.sortingOrder = 7;

                // Live trajectory aim line shown during the 3-second targeting phase
                GameObject aimGo = new GameObject("AimTrajectoryLine");
                aimGo.transform.SetParent(root.transform, false);
                LineRenderer lr = aimGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.startWidth = 0.16f;
                lr.endWidth = 0.08f;
                lr.numCapVertices = 4;
                lr.sortingOrder = 6;
                if (aimMat != null) lr.sharedMaterial = aimMat;
                lr.startColor = new Color(1f, 0.90f, 0.24f, 0.85f);
                lr.endColor = new Color(1f, 0.45f, 0.18f, 0.35f);
                lr.enabled = false;

                // Alert "!" icon above dog while locking onto player
                GameObject alertGo = new GameObject("AlertIcon");
                alertGo.transform.SetParent(root.transform, false);
                alertGo.transform.localPosition = new Vector3(-0.75f, 1.38f, 0f);
                alertGo.transform.localScale = new Vector3(0.70f, 0.70f, 1f);
                SpriteRenderer alertSr = alertGo.AddComponent<SpriteRenderer>();
                alertSr.sprite = alertSp;
                alertSr.sortingOrder = 15;
                alertGo.SetActive(false);

                // Clean floating status text ("AIMING... 3s", "SHOOT!", "COOLDOWN 5s")
                GameObject statusGo = new GameObject("StatusText");
                statusGo.transform.SetParent(root.transform, false);
                statusGo.transform.localPosition = new Vector3(0f, 1.48f, 0f);
                TextMeshPro statusTmp = statusGo.AddComponent<TextMeshPro>();
                if (font != null) statusTmp.font = font;
                statusTmp.text = "AIMING... 3s";
                statusTmp.fontSize = 3.4f;
                statusTmp.fontStyle = FontStyles.Bold;
                statusTmp.alignment = TextAlignmentOptions.Center;
                statusTmp.color = new Color(1f, 0.90f, 0.24f, 1f);
                statusTmp.sortingOrder = 16;
                RectTransform srt = statusGo.GetComponent<RectTransform>();
                if (srt != null) srt.sizeDelta = new Vector2(5.2f, 1.1f);
                statusGo.SetActive(false);

                OffLeashBallDogObstacle dogComp = root.AddComponent<OffLeashBallDogObstacle>();
                SerializedObject so = new SerializedObject(dogComp);
                so.FindProperty("visualTransform").objectReferenceValue = visGo.transform;
                so.FindProperty("dogRenderer").objectReferenceValue = dogSr;
                so.FindProperty("idleDogSprite").objectReferenceValue = idleSp;
                so.FindProperty("soccerBallDogSprite").objectReferenceValue = ballSp;
                so.FindProperty("aimLine").objectReferenceValue = lr;
                so.FindProperty("alertIndicator").objectReferenceValue = alertGo;
                so.FindProperty("statusText").objectReferenceValue = statusTmp;
                so.FindProperty("detectionRadius").floatValue = 11.5f;
                so.FindProperty("aimDuration").floatValue = 3.0f;
                so.FindProperty("finalLockWindow").floatValue = 0.30f;
                so.FindProperty("missCooldownDuration").floatValue = 5.0f;
                so.FindProperty("hitCooldownDuration").floatValue = 5.0f;
                so.FindProperty("launchSpeed").floatValue = 14.0f;
                so.FindProperty("rollDeceleration").floatValue = 6.2f;
                so.FindProperty("stopSpeedThreshold").floatValue = 1.35f;
                so.FindProperty("maxLaunchDuration").floatValue = 1.55f;
                so.FindProperty("ballCollisionRadius").floatValue = 0.42f;
                so.FindProperty("wallBounceDamping").floatValue = 0.56f;
                so.FindProperty("maxWallBounces").intValue = 2;
                so.FindProperty("ballSpinDegreesPerSec").floatValue = 780f;
                so.FindProperty("hitRadius").floatValue = 1.05f;
                so.FindProperty("removeCarriedTrashOnly").boolValue = true;
                so.FindProperty("removeAllCarriedTrash").boolValue = true;
                so.FindProperty("trashPenalty").intValue = 3;
                if (barkClip != null) so.FindProperty("barkSfx").objectReferenceValue = barkClip;
                if (hitClip != null) so.FindProperty("hitSfx").objectReferenceValue = hitClip;
                so.ApplyModifiedPropertiesWithoutUndo();

                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Places 1 instance of OffLeashBallDogObstacle cleanly in TEST AREA's Center Hall (idempotent).
        /// </summary>
        public static void SpawnInTestArea(Scene scene, Transform parent)
        {
            OffLeashBallDogObstacle[] existing = Object.FindObjectsByType<OffLeashBallDogObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null) Object.DestroyImmediate(existing[i].gameObject);
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = BuildOffLeashBallDogPrefab();
            if (prefab == null) return;

            GameObject inst = parent != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
                : (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

            inst.name = "OffLeashBallDog_TestArea";
            // Center Hall wide-open south lane (8 units south of Player Spawn at (0, -1.5) for immediate testing & dodging!)
            inst.transform.position = new Vector3(0.0f, -9.5f, 0f);
        }
    }
}
