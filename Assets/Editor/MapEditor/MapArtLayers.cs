using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace GardenerEditor
{
    internal static class MapArtLayers
    {
        private const string RootName = "Art Layers";
        private const string PaletteRoot = "Assets/Art/MapProps/";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        private const int DepthLayoutVersion = 1;
        public const int Count = 8;
        public const int Gameplay = 5;

        public static readonly string[] Labels =
        {
            "배경", "원경", "중경", "중경 2", "플랫폼 뒤", "플레이", "플랫폼 위", "초근경"
        };

        private static readonly string[] Names =
        {
            "01_Sky", "02_Distant", "03_Midground", "04_MidgroundNear", "05_BehindPlatforms",
            "06_Gameplay", "07_AbovePlatforms", "08_NearForeground"
        };

        private static readonly string[] SortingNames =
        {
            "Map 01 Sky", "Map 02 Distant", "Map 03 Midground", "Map 04 Midground Near",
            "Map 05 Behind Platforms", "Default", "Map 07 Above Platforms", "Map 08 Near Foreground"
        };

        private static readonly Vector2[] ScrollSpeeds =
        {
            new Vector2(0.12f, 0.2f), new Vector2(0.30f, 0.35f), new Vector2(0.50f, 0.55f),
            new Vector2(0.70f, 0.75f), new Vector2(0.88f, 0.9f), Vector2.one, Vector2.one,
            new Vector2(1.15f, 1.1f)
        };

        private static readonly float[] DefaultDepths = { 24f, 16f, 10f, 6f, 2f, 0f, -0.4f, -2.5f };
        private static Material unlitMaterial;

        public static string PaletteFolder(int index) => PaletteRoot + Names[index];

        public static float PlaneDepth(GameObject stage, int index)
        {
            StageArtLayer layer = GetLayer(stage, index);
            if (layer != null) return layer.transform.position.z;

            Transform root = stage.transform.Find(RootName);
            return (root != null ? root.position.z : stage.transform.position.z) + DefaultDepths[index];
        }

        [InitializeOnLoadMethod]
        private static void RegisterSceneMigration()
        {
            EditorSceneManager.sceneOpened += (scene, _) => UpgradeScene(scene);
            // Also cover a map already open when these scripts are recompiled.
            EditorApplication.delayCall += () =>
            {
                for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                    UpgradeScene(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i));
            };
        }

        private static void UpgradeScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded ||
                EditorSceneManager.IsPreviewScene(scene)) return;

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == MapNames.Stage) UpgradeExisting(root);
        }

        internal static bool UpgradeExisting(GameObject stage)
        {
            int undoGroup = -1;
            Material lit = null;
            for (int i = 0; i < Count; i++)
            {
                StageArtLayer layer = GetLayer(stage, i);
                if (layer == null || layer.LayoutVersion >= DepthLayoutVersion) continue;

                if (undoGroup < 0)
                {
                    Undo.IncrementCurrentGroup();
                    undoGroup = Undo.GetCurrentGroup();
                    Undo.SetCurrentGroupName("Upgrade Map Art Depth");
                    lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
                }

                Undo.RecordObjects(new Object[] { layer, layer.transform }, "Upgrade Map Art Depth");
                if (Mathf.Approximately(layer.transform.localPosition.z, 0f))
                    SetDepth(layer.transform, DefaultDepths[i]);

                foreach (SpriteRenderer prop in layer.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Material material = prop.sharedMaterial;
                    if (material != null && material != lit &&
                        material.shader != null && material.shader.name != "Sprites/Default") continue;

                    Undo.RecordObject(prop, "Use Unlit Map Material");
                    ConfigurePropRendering(prop);
                }

                layer.LayoutVersion = DepthLayoutVersion;
            }

            if (undoGroup < 0) return false;
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(stage.scene);
            return true;
        }

        private static void ConfigurePropRendering(SpriteRenderer renderer)
        {
            if (unlitMaterial == null)
                unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            renderer.sharedMaterial = unlitMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public static void SetDepth(Transform layer, float depth)
        {
            Vector3 position = layer.localPosition;
            position.z = depth;
            layer.localPosition = position;
        }

        public static StageArtLayer GetLayer(GameObject stage, int index)
        {
            Transform group = stage.transform.Find(RootName + "/" + Names[index]);
            return group != null && group.TryGetComponent<SortingGroup>(out _) ? group.GetComponent<StageArtLayer>() : null;
        }

        public static void EnsureLayers(GameObject stage)
        {
            Transform root = stage.transform.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName).transform;
                root.SetParent(stage.transform, false);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Map Art Layers");
            }
            for (int i = 0; i < Count; i++)
            {
                Transform group = root.Find(Names[i]);
                if (group != null && group.TryGetComponent<StageArtLayer>(out _) &&
                    group.TryGetComponent<SortingGroup>(out _)) continue;

                GameObject layer = group != null ? group.gameObject : new GameObject(Names[i]);
                if (group == null) layer.transform.SetParent(root, false);

                if (!layer.TryGetComponent<StageArtLayer>(out var motion))
                {
                    motion = group == null ? layer.AddComponent<StageArtLayer>() : Undo.AddComponent<StageArtLayer>(layer);
                    motion.ScrollSpeed = ScrollSpeeds[i];
                    if (group == null)
                    {
                        SetDepth(layer.transform, DefaultDepths[i]);
                        motion.LayoutVersion = DepthLayoutVersion;
                    }
                }
                if (!layer.TryGetComponent<SortingGroup>(out var sorting))
                {
                    sorting = group == null ? layer.AddComponent<SortingGroup>() : Undo.AddComponent<SortingGroup>(layer);
                    sorting.sortingLayerID = SortingLayer.NameToID(SortingNames[i]);
                    sorting.sortingOrder = i == Gameplay ? -5 : 0;
                }
                if (group == null)
                    Undo.RegisterCreatedObjectUndo(layer, "Create Art Layer");
            }

            EditorSceneManager.MarkSceneDirty(stage.scene);
        }

        public static SpriteRenderer Place(GameObject stage, int index, Sprite sprite, Vector2 position, Vector2 scale, bool flip)
        {
            StageArtLayer layer = GetLayer(stage, index);
            var visibility = SceneVisibilityManager.instance;
            if (sprite == null || (layer != null &&
                (visibility.IsHidden(layer.gameObject) || visibility.IsPickingDisabled(layer.gameObject)))) return null;

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            if (layer == null)
            {
                EnsureLayers(stage);
                layer = GetLayer(stage, index);
            }

            var prop = new GameObject(sprite.name);
            prop.transform.SetParent(layer.transform, false);
            prop.transform.position = new Vector3(position.x, position.y, layer.transform.position.z);
            prop.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.flipX = flip;
            renderer.sortingOrder = NextOrder(layer.transform, prop.transform);
            ConfigurePropRendering(renderer);
            Undo.RegisterCreatedObjectUndo(prop, "Place Map Prop");
            Undo.SetCurrentGroupName("Place Map Prop");
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(stage.scene);
            return renderer;
        }

        public static void MoveProp(GameObject stage, SpriteRenderer prop, int index)
        {
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            StageArtLayer layer = GetLayer(stage, index);
            if (layer == null)
            {
                EnsureLayers(stage);
                layer = GetLayer(stage, index);
            }

            Undo.SetTransformParent(prop.transform, layer.transform, "Move Map Prop");
            Undo.RecordObjects(new Object[] { prop, prop.transform }, "Move Map Prop");
            Vector3 position = prop.transform.position;
            position.z = layer.transform.position.z;
            prop.transform.position = position;
            prop.sortingOrder = NextOrder(layer.transform, prop.transform);
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(stage.scene);
        }

        public static SpriteRenderer FindProp(StageArtLayer layer, Vector2 position)
        {
            if (layer == null) return null;

            var visibility = SceneVisibilityManager.instance;
            if (visibility.IsHidden(layer.gameObject) || visibility.IsPickingDisabled(layer.gameObject)) return null;
            SpriteRenderer front = null;
            foreach (Transform child in layer.transform)
            {
                if (!child.gameObject.activeInHierarchy || visibility.IsHidden(child.gameObject) ||
                    visibility.IsPickingDisabled(child.gameObject) || !child.TryGetComponent<SpriteRenderer>(out var prop) ||
                    !prop.enabled || prop.sprite == null || (front != null && prop.sortingOrder < front.sortingOrder)) continue;

                Vector3 point = prop.transform.InverseTransformPoint(new Vector3(position.x, position.y, prop.transform.position.z));
                if (prop.flipX) point.x = -point.x;
                if (prop.flipY) point.y = -point.y;
                Bounds bounds = prop.sprite.bounds;
                if (point.x >= bounds.min.x && point.x <= bounds.max.x && point.y >= bounds.min.y && point.y <= bounds.max.y)
                    front = prop;
            }
            return front;
        }

        private static int NextOrder(Transform layer, Transform newProp)
        {
            int order = 0;
            foreach (Transform existing in layer)
                if (existing != newProp && existing.TryGetComponent<SpriteRenderer>(out var renderer))
                    order = Mathf.Max(order, renderer.sortingOrder + 1);

            return Mathf.Min(order, short.MaxValue);
        }
    }
}
