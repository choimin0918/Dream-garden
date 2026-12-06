using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GardenerEditor
{
    public partial class MapEditorWindow
    {
        [SerializeField] private int artLayerIndex = MapArtLayers.Gameplay;
        [SerializeField] private Sprite[] artBrushes = new Sprite[MapArtLayers.Count];
        [SerializeField] private float artScale = 1f;
        [SerializeField] private Vector2 artProportions = Vector2.one;
        [SerializeField] private bool artSnap = true;
        [SerializeField] private bool artFlip;
        [SerializeField] private bool showArtPlanes = true;

        private readonly Dictionary<int, List<Sprite>> artPalettes = new Dictionary<int, List<Sprite>>();
        private Vector2 paletteScroll;
        private Vector2 artDragMouseStart;
        private Vector2 artDragScale;
        private bool artResizing;

        private Vector2 BrushScale => artProportions * artScale;
        private Vector2 PlacementScale => dragging && artResizing ? artDragScale : BrushScale;
        private bool IsArtTool => tool == MapTool.Prop || tool == MapTool.PropErase || tool == MapTool.PropEdit;
        private float PlacementDepth(GameObject stage) => IsArtTool ? MapArtLayers.PlaneDepth(stage, artLayerIndex) : 0f;

        private Sprite ArtBrush
        {
            get => artBrushes[artLayerIndex];
            set => artBrushes[artLayerIndex] = value;
        }

        private void OnProjectChanged()
        {
            artPalettes.Clear();
            Repaint();
        }

        private void DrawArtSection(GameObject stage)
        {
            EditorGUILayout.LabelField("2.5D 레이어", EditorStyles.boldLabel);
            DrawDepthViewControls(stage);
            for (int row = 0; row < MapArtLayers.Count; row += 4)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int i = row; i < row + 4; i++)
                    {
                        bool current = i == artLayerIndex;
                        if (GUILayout.Toggle(current, (i + 1) + " " + MapArtLayers.Labels[i], EditorStyles.miniButton) && !current)
                            SelectArtLayer(i);
                    }
                }
            }

            StageArtLayer layer = MapArtLayers.GetLayer(stage, artLayerIndex);
            if (layer == null)
            {
                if (GUILayout.Button("Stage에 8개 레이어 만들기"))
                {
                    Undo.IncrementCurrentGroup();
                    int group = Undo.GetCurrentGroup();
                    MapArtLayers.EnsureLayers(stage);
                    Undo.SetCurrentGroupName("Create Map Art Layers");
                    Undo.CollapseUndoOperations(group);
                }
            }
            else
            {
                DrawArtLayerControls(layer);
                if (layer.LayoutVersion == 0 && GUILayout.Button("기존 레이어의 깊이·색상 보정"))
                    MapArtLayers.UpgradeExisting(stage);
            }

            DrawArtPalette();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("배치", EditorStyles.miniButtonLeft)) SetTool(MapTool.Prop);
                if (GUILayout.Button("선택·크기 조절", EditorStyles.miniButtonMid)) SetTool(MapTool.PropEdit);
                if (GUILayout.Button("지우기", EditorStyles.miniButtonRight)) SetTool(MapTool.PropErase);
            }

            if (!IsArtLayerBlocked(layer))
            {
                DrawSelectedPropControls(layer);
                SpriteRenderer selected = SelectedMapProp(stage, layer);
                if (selected != null && GUILayout.Button("선택한 프랍을 이 레이어로 이동"))
                    MapArtLayers.MoveProp(stage, selected, artLayerIndex);
            }

            EditorGUILayout.Space();
        }

        private void DrawDepthViewControls(GameObject stage)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("3D 깊이 보기", EditorStyles.miniButtonLeft)) FrameDepth(stage, true);
                if (GUILayout.Button("정면 배치 보기", EditorStyles.miniButtonRight)) FrameDepth(stage, false);
            }

            bool nextGuides = EditorGUILayout.ToggleLeft("3D 깊이 가이드", showArtPlanes);
            if (nextGuides != showArtPlanes)
            {
                showArtPlanes = nextGuides;
                SceneView.RepaintAll();
            }

            Camera camera = Camera.main;
            if (camera != null && camera.gameObject.scene == stage.scene &&
                GUILayout.Button(camera.orthographic ? "게임 카메라를 원근으로 변경" : "게임 카메라를 직교로 변경"))
            {
                Undo.RecordObject(camera, "Change Map Camera Projection");
                ToggleCameraProjection(camera, MapArtLayers.PlaneDepth(stage, MapArtLayers.Gameplay));
                EditorSceneManager.MarkSceneDirty(stage.scene);
            }
        }

        internal static void ToggleCameraProjection(Camera camera, float depth)
        {
            float distance = Mathf.Max(camera.nearClipPlane,
                (depth - camera.transform.position.z) * camera.transform.forward.z);
            if (camera.orthographic)
                camera.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(camera.orthographicSize / distance) * Mathf.Rad2Deg, 1f, 179f);
            else
                camera.orthographicSize = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f) * distance;

            camera.orthographic = !camera.orthographic;
        }

        internal static float CameraHalfHeight(Camera camera, Vector3 point)
        {
            if (camera == null) return 5f;
            if (camera.orthographic) return camera.orthographicSize;

            float distance = Vector3.Dot(point - camera.transform.position, camera.transform.forward);
            return Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f) * Mathf.Max(distance, camera.nearClipPlane);
        }

        private static void FrameDepth(GameObject stage, bool perspective)
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null) return;

            MapArtLayers.UpgradeExisting(stage);
            Vector3 pivot = view.pivot;
            float size = view.size;
            if (perspective)
            {
                float far = MapArtLayers.PlaneDepth(stage, 0);
                float near = MapArtLayers.PlaneDepth(stage, MapArtLayers.Count - 1);
                pivot.z = (far + near) * 0.5f;
                size = Mathf.Max(size, Mathf.Abs(far - near) * 0.7f);
            }
            else
            {
                pivot.z = MapArtLayers.PlaneDepth(stage, MapArtLayers.Gameplay);
            }

            view.in2DMode = !perspective;
            view.LookAt(pivot, perspective ? Quaternion.Euler(12f, -32f, 0f) : Quaternion.identity, size, !perspective, true);
        }

        private void DrawArtPlanes(SceneView view, GameObject stage)
        {
            Vector3 pivot = view.pivot;
            Rect region = new Rect(pivot.x - 6f, pivot.y - 3f, 12f, 6f);
            for (int i = 0; i < MapArtLayers.Count; i++)
            {
                StageArtLayer layer = MapArtLayers.GetLayer(stage, i);
                if (layer == null || SceneVisibilityManager.instance.IsHidden(layer.gameObject)) continue;

                float depth = layer.transform.position.z;
                Color color = i == artLayerIndex ? new Color(0.35f, 0.85f, 1f, 0.9f) : new Color(0.65f, 0.8f, 0.85f, 0.3f);
                DrawRect(region, Color.clear, color, depth);
                Handles.Label(new Vector3(region.xMin, region.yMax + 0.15f, depth),
                    $"{i + 1} {MapArtLayers.Labels[i]} · Z {depth:0.##}");
            }
        }

        private void DrawArtLayerControls(StageArtLayer layer)
        {
            var visibility = SceneVisibilityManager.instance;
            GameObject group = layer.gameObject;
            bool shown = !visibility.IsHidden(group);
            bool locked = visibility.IsPickingDisabled(group);

            using (new EditorGUILayout.HorizontalScope())
            {
                bool nextShown = GUILayout.Toggle(shown, "Scene 표시", EditorStyles.miniButtonLeft);
                bool nextLocked = GUILayout.Toggle(locked, "잠금", EditorStyles.miniButtonMid);
                if (GUILayout.Button("계층에서 선택", EditorStyles.miniButtonRight))
                    Selection.activeGameObject = group;

                if (nextShown != shown)
                {
                    if (nextShown) visibility.Show(group, true);
                    else visibility.Hide(group, true);
                    SceneView.RepaintAll();
                }
                if (nextLocked != locked)
                {
                    if (nextLocked) visibility.DisablePicking(group, true);
                    else visibility.EnablePicking(group, true);
                    SceneView.RepaintAll();
                }
            }

            using (new EditorGUI.DisabledScope(artLayerIndex == MapArtLayers.Gameplay))
            {
                float depth = EditorGUILayout.DelayedFloatField("깊이 Z", layer.transform.localPosition.z);
                if (!Mathf.Approximately(depth, layer.transform.localPosition.z))
                {
                    Undo.RecordObject(layer.transform, "Change Art Layer Depth");
                    MapArtLayers.SetDepth(layer.transform, depth);
                    EditorSceneManager.MarkSceneDirty(group.scene);
                    SceneView.RepaintAll();
                }
            }

            Vector2 speed = EditorGUILayout.Vector2Field(
                new GUIContent("직교 카메라 시차", "직교에서는 0이 화면 고정, 1이 지형과 같은 속도입니다. 원근에서는 실제 Z 깊이로 시차가 생깁니다."),
                layer.ScrollSpeed);
            if (speed != layer.ScrollSpeed)
            {
                Undo.RecordObject(layer, "Change Layer Scroll Speed");
                layer.ScrollSpeed = speed;
                EditorSceneManager.MarkSceneDirty(group.scene);
            }
        }

        private void DrawArtPalette()
        {
            List<Sprite> sprites = GetArtPalette();
            Sprite brush = (Sprite)EditorGUILayout.ObjectField("배치 스프라이트", ArtBrush, typeof(Sprite), false);
            if (brush != ArtBrush)
            {
                ArtBrush = brush;
                SetTool(MapTool.Prop);
                SceneView.RepaintAll();
            }

            if (sprites.Count > 0)
            {
                const float tileSize = 56f;
                int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - 48f) / (tileSize + 4f)));
                paletteScroll = EditorGUILayout.BeginScrollView(paletteScroll,
                    GUILayout.Height(Mathf.Min(188f, Mathf.CeilToInt((float)sprites.Count / columns) * (tileSize + 3f) + 6f)));
                for (int start = 0; start < sprites.Count; start += columns)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        for (int i = start; i < Mathf.Min(start + columns, sprites.Count); i++)
                        {
                            Sprite sprite = sprites[i];
                            Texture texture = AssetPreview.GetAssetPreview(sprite);
                            if (texture == null)
                            {
                                if (AssetPreview.IsLoadingAssetPreview(sprite.GetInstanceID())) Repaint();
                                texture = AssetPreview.GetMiniThumbnail(sprite);
                            }

                            bool current = sprite == ArtBrush;
                            if (GUILayout.Toggle(current, new GUIContent(texture, sprite.name), EditorStyles.miniButton,
                                GUILayout.Width(tileSize), GUILayout.Height(tileSize)) && !current)
                            {
                                ArtBrush = sprite;
                                SetTool(MapTool.Prop);
                                SceneView.RepaintAll();
                            }
                        }
                    }
                }
                EditorGUILayout.EndScrollView();
            }

            EditorGUI.BeginChangeCheck();
            artScale = Mathf.Max(0.01f, EditorGUILayout.FloatField("배치 배율", artScale));
            artProportions = ClampPropScale(EditorGUILayout.Vector2Field("가로·세로 비율", artProportions));
            using (new EditorGUILayout.HorizontalScope())
            {
                artSnap = EditorGUILayout.ToggleLeft("그리드에 맞추기", artSnap);
                artFlip = EditorGUILayout.ToggleLeft("좌우 반전", artFlip);
            }
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
        }

        private static void DrawSelectedPropControls(StageArtLayer layer)
        {
            SpriteRenderer prop = SelectedPropInLayer(layer);
            if (prop == null) return;

            Vector2 scale = prop.transform.localScale;
            Vector2 next = EditorGUILayout.Vector2Field("선택 프랍 배율", scale);
            if (next != scale) SetPropScale(prop, next);

            if (GUILayout.Button("선택한 프랍 삭제"))
                DeleteProp(prop);
        }

        private static SpriteRenderer SelectedPropInLayer(StageArtLayer layer)
        {
            Transform selected = Selection.activeTransform;
            return layer != null && selected != null && selected.parent == layer.transform
                ? selected.GetComponent<SpriteRenderer>()
                : null;
        }

        private static Vector2 ClampPropScale(Vector2 scale) =>
            new Vector2(Mathf.Clamp(scale.x, 0.01f, 1024f), Mathf.Clamp(scale.y, 0.01f, 1024f));

        private static void SetPropScale(SpriteRenderer prop, Vector2 scale)
        {
            scale = ClampPropScale(scale);
            Undo.RecordObject(prop.transform, "Resize Map Prop");
            prop.transform.localScale = new Vector3(scale.x, scale.y, prop.transform.localScale.z);
            EditorSceneManager.MarkSceneDirty(prop.gameObject.scene);
            SceneView.RepaintAll();
        }

        private static void DeleteProp(SpriteRenderer prop)
        {
            var scene = prop.gameObject.scene;
            Undo.DestroyObjectImmediate(prop.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private void HandleArtEdit(GameObject stage, Event e)
        {
            StageArtLayer layer = MapArtLayers.GetLayer(stage, artLayerIndex);
            if (IsArtLayerBlocked(layer)) return;

            SpriteRenderer prop = SelectedPropInLayer(layer);
            if (prop == null) return;

            if (e.type == EventType.KeyDown && !EditorGUIUtility.editingTextField &&
                (e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace))
            {
                DeleteProp(prop);
                e.Use();
                return;
            }

            Transform t = prop.transform;
            EditorGUI.BeginChangeCheck();
            Vector3 scale = Handles.ScaleHandle(t.localScale, t.position, t.rotation, HandleUtility.GetHandleSize(t.position));
            if (EditorGUI.EndChangeCheck())
                SetPropScale(prop, scale);
        }

        internal static Vector2 DragPropScale(Vector2 worldDelta, Vector2 spriteSize, Vector2 original, bool freeAspect)
        {
            Vector2 intended = new Vector2(2f * Mathf.Abs(worldDelta.x) / spriteSize.x, Mathf.Abs(worldDelta.y) / spriteSize.y);
            if (freeAspect) return ClampPropScale(intended);

            float factor = Mathf.Max(intended.x / original.x, intended.y / original.y);
            return ClampPropScale(original * factor);
        }

        private List<Sprite> GetArtPalette()
        {
            if (artPalettes.TryGetValue(artLayerIndex, out var sprites)) return sprites;

            sprites = new List<Sprite>();
            string folder = MapArtLayers.PaletteFolder(artLayerIndex);
            if (AssetDatabase.IsValidFolder(folder))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                        if (asset is Sprite sprite) sprites.Add(sprite);
                }
                sprites.Sort((left, right) => EditorUtility.NaturalCompare(left.name, right.name));
            }
            artPalettes.Add(artLayerIndex, sprites);
            return sprites;
        }

        private static SpriteRenderer SelectedMapProp(GameObject stage, StageArtLayer destination)
        {
            Transform selected = Selection.activeTransform;
            if (selected == null || !selected.IsChildOf(stage.transform) || selected.parent == null ||
                !selected.parent.TryGetComponent<StageArtLayer>(out var source) || source == destination ||
                IsArtLayerBlocked(source)) return null;

            return selected.GetComponent<SpriteRenderer>();
        }

        private void SelectArtLayer(int index)
        {
            artLayerIndex = index;
            paletteScroll = Vector2.zero;
            SetTool(MapTool.Prop);
            Tools.current = Tool.None;
            Repaint();
            SceneView.RepaintAll();
        }

        internal static int ArtLayerFromKey(KeyCode key)
        {
            int alpha = (int)key - (int)KeyCode.Alpha1;
            if (alpha >= 0 && alpha < MapArtLayers.Count) return alpha;

            int keypad = (int)key - (int)KeyCode.Keypad1;
            return keypad >= 0 && keypad < MapArtLayers.Count ? keypad : -1;
        }

        private bool HandleArtShortcut(Event e)
        {
            if (e.type != EventType.KeyDown || e.alt || e.command || e.control || e.shift || dragging ||
                EditorGUIUtility.editingTextField) return false;

            int index = ArtLayerFromKey(e.keyCode);
            if (index < 0) return false;

            SelectArtLayer(index);
            e.Use();
            return true;
        }

        private static bool IsArtLayerBlocked(StageArtLayer layer)
        {
            if (layer == null) return false;
            var visibility = SceneVisibilityManager.instance;
            return visibility.IsHidden(layer.gameObject) || visibility.IsPickingDisabled(layer.gameObject);
        }

        private Vector2 ArtPosition(Vector2 point)
        {
            if (!artSnap) return point;
            Rect cell = MapEditorUtil.CellAt(point, Grid);
            return new Vector2(cell.center.x, cell.yMin);
        }

        private void EraseArtAt(GameObject stage, Vector2 point)
        {
            SpriteRenderer prop = MapArtLayers.FindProp(MapArtLayers.GetLayer(stage, artLayerIndex), point);
            if (prop == null) return;
            DeleteProp(prop);
        }

        private void DrawArtPreview(GameObject stage, bool previewSprite)
        {
            StageArtLayer layer = MapArtLayers.GetLayer(stage, artLayerIndex);
            if (IsArtLayerBlocked(layer)) return;

            if (tool == MapTool.PropErase || tool == MapTool.PropEdit)
            {
                SpriteRenderer prop = MapArtLayers.FindProp(layer, mouseWorld);
                if (prop == null) return;
                Bounds propBounds = prop.bounds;
                Color outline = tool == MapTool.PropErase ? new Color(1f, 0.3f, 0.3f, 1f) : new Color(0.35f, 0.85f, 1f, 0.9f);
                DrawRect(Rect.MinMaxRect(propBounds.min.x, propBounds.min.y, propBounds.max.x, propBounds.max.y),
                    Color.clear, outline, propBounds.center.z);
                return;
            }

            Sprite sprite = ArtBrush;
            if (sprite == null) return;

            Vector2 anchor = ArtPosition(dragging ? dragStart : mouseWorld);
            Vector2 scale = PlacementScale;
            float depth = PlacementDepth(stage);
            Bounds bounds = sprite.bounds;
            float left = artFlip ? -bounds.max.x : bounds.min.x;
            float right = artFlip ? -bounds.min.x : bounds.max.x;
            Rect rect = Rect.MinMaxRect(anchor.x + left * scale.x, anchor.y + bounds.min.y * scale.y,
                anchor.x + right * scale.x, anchor.y + bounds.max.y * scale.y);

            if (previewSprite && !sprite.packed)
            {
                Vector2 topLeft = HandleUtility.WorldToGUIPoint(new Vector3(rect.xMin, rect.yMax, depth));
                Vector2 bottomRight = HandleUtility.WorldToGUIPoint(new Vector3(rect.xMax, rect.yMin, depth));
                Rect pixels = sprite.rect;
                Texture2D texture = sprite.texture;
                Rect uv = new Rect((artFlip ? pixels.xMax : pixels.xMin) / texture.width, pixels.yMin / texture.height,
                    (artFlip ? -pixels.width : pixels.width) / texture.width, pixels.height / texture.height);

                Handles.BeginGUI();
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.65f);
                GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(topLeft.x, topLeft.y, bottomRight.x, bottomRight.y), texture, uv);
                GUI.color = previous;
                Handles.EndGUI();
            }

            DrawRect(rect, Color.clear, new Color(0.5f, 0.8f, 1f, 0.8f), depth);
            if (dragging)
                Handles.Label(new Vector3(rect.xMin, rect.yMax, depth), $"{rect.width:0.##} × {rect.height:0.##}");
        }
    }
}
