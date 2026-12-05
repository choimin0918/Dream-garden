using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class COREUIBUILDER
{
    const string ITEMFOLDER = "Assets/BUNDLEITEMS";
    const string TABLEPATH = "Assets/TRADETABLE.asset";
    const string BUNDLEPATH = "Assets/BUNDLEITEMS/BUNDLE_1.asset";

    // 번들에 들어갈 식물: { 아이템 이름, 에셋 파일 이름 }
    static readonly string[,] PLANTS =
    {
        { "강낭콩",   "PLANT_BEAN" },
        { "덩굴",     "PLANT_VINE" },
        { "대나무",   "PLANT_BAMBOO" },
        { "민들레",   "PLANT_DANDELION" },
        { "황금식물", "PLANT_GOLDEN" }
    };

    static readonly Color32 COLBG = new Color32(0xF0, 0xF0, 0xE6, 255);
    static readonly Color32 COLSOFT = new Color32(0xE0, 0xE2, 0xD5, 255);
    static readonly Color32 COLOLIVE = new Color32(0x6B, 0x76, 0x55, 255);
    static readonly Color32 COLTEXT = new Color32(0x4A, 0x55, 0x3A, 255);
    static readonly Color32 COLROW = new Color32(0xFA, 0xFA, 0xF5, 255);
    static readonly Vector2 CENTER = new Vector2(0.5f, 0.5f);

    static Font font;
    static Sprite circleSprite;

    [MenuItem("Tools/정원코어 화면 자동 만들기")]
    static void Build()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!EditorUtility.DisplayDialog("정원코어 화면",
            "현재 열린 씬 [" + sceneName + "]에 정원코어 화면(지도, 교환, 번들)을 만듭니다.\n" +
            "식물 아이템과 번들 데이터가 없으면 함께 만들고, 이전에 만든 교환 UI는 지웁니다.\nGARDEN 씬이 맞나요?",
            "만들기", "취소"))
            return;

        // ---- 이전 화면 정리 ----
        foreach (CORESCREEN c in Object.FindObjectsOfType<CORESCREEN>(true))
            if (c != null) Undo.DestroyObjectImmediate(c.gameObject);
        foreach (TRADEPANEL t in Object.FindObjectsOfType<TRADEPANEL>(true))
            if (t != null && t.gameObject.name == "TRADEUI") Undo.DestroyObjectImmediate(t.gameObject);

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // ---- 에셋 준비 ----
        ITEMDATA[] plants = EnsurePlants();
        AddToDatabase(plants);
        BUNDLEDATA bundle = EnsureBundle(plants);
        TRADETABLE table = GetOrCreateTable();

        // ---- 별도 Canvas (정원 Canvas 설정과 무관하게 1920x1080 기준) ----
        GameObject rootGo = new GameObject("COREUI",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(rootGo, "정원코어 화면 생성");

        Canvas canvas = rootGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = rootGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CORESCREEN core = rootGo.AddComponent<CORESCREEN>();

        // ---- 패널: 어두운 배경 + 큰 창 ----
        RectTransform panel = NewRect("PANEL", rootGo.transform);
        Stretch(panel, 0f);

        Image dim = Img("DIM", panel, new Color(0f, 0f, 0f, 0.7f), true);
        Stretch(dim.rectTransform, 0f);

        Image bg = Img("BG", panel, COLBG, true);
        Place(bg.rectTransform, CENTER, Vector2.zero, new Vector2(1840f, 1000f));
        Transform b = bg.transform;

        // =========================== 화면 A ===========================
        RectTransform map = NewRect("MAPSCREEN", b);
        Stretch(map, 0f);

        Button close = Btn("CLOSEBUTTON", map, "X", COLSOFT, 36);
        Place(close.GetComponent<RectTransform>(), CENTER, new Vector2(870f, 450f), new Vector2(70f, 70f));

        // ---- 왼쪽: 스테이지 지도 (러프한 단색 영역) ----
        Image mapArea = Img("MAPAREA", map, new Color32(0xB8, 0xB8, 0xB8, 255), false);
        Place(mapArea.rectTransform, CENTER, new Vector2(-245f, 1f), new Vector2(1164f, 846f));
        Region(mapArea.transform, "REGION_LEFT", new Color32(0xD8, 0xD8, 0xD8, 255), new Vector2(0f, 0.12f), new Vector2(0.5f, 0.8f));
        Region(mapArea.transform, "REGION_TOP", new Color32(0xA8, 0xA8, 0xA8, 255), new Vector2(0f, 0.8f), new Vector2(0.5f, 1f));
        Region(mapArea.transform, "REGION_RIGHT", new Color32(0xD6, 0xD6, 0xD6, 255), new Vector2(0.5f, 0.35f), new Vector2(1f, 1f));

        Circle("GARDENNODE", map, new Vector2(-245f, 0f), 56f, new Color32(0xFF, 0xD4, 0x00, 255), false);
        Label("GARDENLABEL", map, "정원코어", new Vector2(-245f, 48f));

        Button stage1 = CircleButton("STAGE1", map, new Vector2(-639f, -56f), 64f, new Color32(0x9E, 0xFF, 0x00, 255), "스테이지 1");
        Button stage2 = CircleButton("STAGE2", map, new Vector2(-391f, 278f), 64f, new Color32(0xFF, 0xA0, 0x00, 255), "스테이지 2 (준비 중)");
        Button stage3 = CircleButton("STAGE3", map, new Vector2(107f, 125f), 64f, new Color32(0x10, 0x00, 0xFF, 255), "스테이지 3 (준비 중)");
        Button stage4 = CircleButton("STAGE4", map, new Vector2(-139f, -256f), 64f, new Color32(0x00, 0xFF, 0x88, 255), "스테이지 4 (준비 중)");

        // ---- 오른쪽 1/4: 교환창 ----
        Image tradeView = Img("TRADEVIEW", map, COLSOFT, true);
        Place(tradeView.rectTransform, CENTER, new Vector2(626f, 1f), new Vector2(444f, 844f));
        TRADEPANEL tp = tradeView.gameObject.AddComponent<TRADEPANEL>();
        Transform tv = tradeView.transform;

        Text tradeTitle = Txt("TITLE", tv, "정원코어 교환", 32, TextAnchor.MiddleCenter, COLTEXT);
        Place(tradeTitle.rectTransform, CENTER, new Vector2(0f, 385f), new Vector2(400f, 50f));

        RectTransform tradeContent;
        MakeScroll("LIST", tv, new Vector2(0f, 130f), new Vector2(420f, 400f), out tradeContent);

        VerticalLayoutGroup vlg = tradeContent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(0, 0, 8, 8);
        vlg.childControlWidth = false;            // 줄 크기는 견본에 정한 값을 유지
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        // 줄 견본 (비활성): [톱니바퀴 칸] → [결과 칸]
        Image row = Img("ROWTEMPLATE", tv, COLROW, true);
        Place(row.rectTransform, CENTER, Vector2.zero, new Vector2(400f, 84f));
        Button rowBtn = row.gameObject.AddComponent<Button>();
        rowBtn.targetGraphic = row;
        Slot("COST", row.transform, new Vector2(-120f, 0f), 68f, 16, new Vector2(40f, 22f), 16);
        Text rowArrow = Txt("ARROW", row.transform, "→", 40, TextAnchor.MiddleCenter, COLOLIVE);
        Place(rowArrow.rectTransform, CENTER, Vector2.zero, new Vector2(80f, 60f));
        Slot("RESULT", row.transform, new Vector2(120f, 0f), 68f, 16, new Vector2(40f, 22f), 16);
        row.gameObject.SetActive(false);

        // 선택한 교환: 입력 한 칸 → 결과 한 칸
        Text priceLabel = Txt("PRICELABEL", tv, "가격", 26, TextAnchor.MiddleCenter, COLTEXT);
        Place(priceLabel.rectTransform, CENTER, new Vector2(-80f, -95f), new Vector2(120f, 30f));
        Text getLabel = Txt("GETLABEL", tv, "받는 것", 26, TextAnchor.MiddleCenter, COLTEXT);
        Place(getLabel.rectTransform, CENTER, new Vector2(80f, -95f), new Vector2(120f, 30f));

        RectTransform costSlot = Slot("COSTSLOT", tv, new Vector2(-80f, -170f), 110f, 20, new Vector2(52f, 26f), 18);
        Text arrow = Txt("ARROW", tv, "→", 48, TextAnchor.MiddleCenter, COLOLIVE);
        Place(arrow.rectTransform, CENTER, new Vector2(0f, -170f), new Vector2(70f, 70f));
        RectTransform resultSlot = Slot("RESULTSLOT", tv, new Vector2(80f, -170f), 110f, 20, new Vector2(52f, 26f), 18);

        Text tradeGear = Txt("GEARTEXT", tv, "보유 톱니바퀴  0", 30, TextAnchor.MiddleCenter, COLTEXT);
        Place(tradeGear.rectTransform, CENTER, new Vector2(0f, -262f), new Vector2(400f, 44f));

        Text tradeMsg = Txt("MESSAGE", tv, "", 26, TextAnchor.MiddleCenter, COLOLIVE);
        Place(tradeMsg.rectTransform, CENTER, new Vector2(0f, -312f), new Vector2(400f, 44f));

        Button tradeBtn = Btn("TRADEBUTTON", tv, "교환", COLSOFT, 36);
        Place(tradeBtn.GetComponent<RectTransform>(), CENTER, new Vector2(0f, -375f), new Vector2(240f, 66f));

        tp.tradeButton = tradeBtn;
        tp.gearText = tradeGear;
        tp.messageText = tradeMsg;
        tp.table = table;
        tp.rowContainer = tradeContent;
        tp.rowTemplate = row.gameObject;
        tp.costSlot = costSlot;
        tp.resultSlot = resultSlot;

        // =========================== 화면 B ===========================
        RectTransform bundleScreen = NewRect("BUNDLESCREEN", b);
        Stretch(bundleScreen, 0f);

        Button back = Btn("BACKBUTTON", bundleScreen, "<", COLSOFT, 44);
        Place(back.GetComponent<RectTransform>(), CENTER, new Vector2(-870f, 450f), new Vector2(70f, 70f));

        // ---- 왼쪽: 나뭇잎 인벤토리 ----
        Image inv = Img("INVPANEL", bundleScreen, COLSOFT, true);
        Place(inv.rectTransform, CENTER, new Vector2(-550f, -19f), new Vector2(505f, 746f));

        Text invTitle = Txt("TITLE", inv.transform, "나뭇잎 인벤토리", 38, TextAnchor.MiddleCenter, COLTEXT);
        Place(invTitle.rectTransform, CENTER, new Vector2(0f, 330f), new Vector2(460f, 60f));

        RectTransform invContent;
        MakeScroll("SCROLL", inv.transform, new Vector2(0f, -30f), new Vector2(460f, 600f), out invContent);

        GridLayoutGroup invGrid = invContent.gameObject.AddComponent<GridLayoutGroup>();
        invGrid.cellSize = new Vector2(100f, 100f);
        invGrid.spacing = new Vector2(10f, 10f);
        invGrid.padding = new RectOffset(10, 10, 10, 10);
        invGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        invGrid.constraintCount = 4;

        // ---- 오른쪽: 번들 ----
        Image bundlePanel = Img("BUNDLEPANEL", bundleScreen, COLSOFT, true);
        Place(bundlePanel.rectTransform, CENTER, new Vector2(314f, -19f), new Vector2(980f, 746f));
        Transform bp = bundlePanel.transform;

        Text bundleName = Txt("BUNDLENAME", bp, "번들", 46, TextAnchor.MiddleCenter, COLTEXT);
        Place(bundleName.rectTransform, CENTER, new Vector2(0f, 320f), new Vector2(800f, 64f));

        Image bundleFrame = Img("BUNDLEFRAME", bp, COLBG, false);
        Place(bundleFrame.rectTransform, CENTER, new Vector2(0f, 165f), new Vector2(240f, 240f));
        Image bundleImg = Img("BUNDLEIMAGE", bundleFrame.transform, Color.white, false);
        Stretch(bundleImg.rectTransform, 10f);
        bundleImg.preserveAspect = true;

        RectTransform slots = NewRect("BUNDLESLOTS", bp);
        Place(slots, CENTER, new Vector2(0f, -95f), new Vector2(900f, 300f));
        GridLayoutGroup slotGrid = slots.gameObject.AddComponent<GridLayoutGroup>();
        slotGrid.cellSize = new Vector2(130f, 130f);
        slotGrid.spacing = new Vector2(14f, 14f);
        slotGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        slotGrid.constraintCount = 6;
        slotGrid.childAlignment = TextAnchor.UpperCenter;

        Text status = Txt("STATUS", bp, "", 34, TextAnchor.MiddleCenter, COLOLIVE);
        Place(status.rectTransform, CENTER, new Vector2(0f, -275f), new Vector2(900f, 50f));

        Text bundleGear = Txt("GEARTEXT", bp, "보유 톱니바퀴  0", 30, TextAnchor.MiddleCenter, COLTEXT);
        Place(bundleGear.rectTransform, CENTER, new Vector2(0f, -328f), new Vector2(500f, 44f));

        // ---- 칸 견본 (인벤토리와 번들이 함께 사용, 비활성) ----
        Image slotT = Img("SLOTTEMPLATE", bundleScreen, COLROW, true);
        Place(slotT.rectTransform, CENTER, Vector2.zero, new Vector2(100f, 100f));
        Button slotBtn = slotT.gameObject.AddComponent<Button>();
        slotBtn.targetGraphic = slotT;
        AddSlotChildren(slotT, 20, new Vector2(52f, 26f), 18);
        slotT.gameObject.SetActive(false);

        bundleScreen.gameObject.SetActive(false);     // 처음에는 화면 A만 보이게

        // ---- CORESCREEN 연결 ----
        core.root = panel.gameObject;
        core.mapScreen = map.gameObject;
        core.bundleScreen = bundleScreen.gameObject;
        core.closeButton = close;
        core.backButton = back;
        core.trade = tp;
        core.nodes = new CORESCREEN.STAGENODE[]
        {
            new CORESCREEN.STAGENODE { label = "스테이지 1", button = stage1, bundle = bundle },
            new CORESCREEN.STAGENODE { label = "스테이지 2", button = stage2, bundle = null },
            new CORESCREEN.STAGENODE { label = "스테이지 3", button = stage3, bundle = null },
            new CORESCREEN.STAGENODE { label = "스테이지 4", button = stage4, bundle = null }
        };
        core.inventoryContainer = invContent;
        core.slotTemplate = slotT.gameObject;
        core.bundleNameText = bundleName;
        core.bundleImage = bundleImg;
        core.bundleSlotContainer = slots;
        core.statusText = status;
        core.gearText = bundleGear;

        // ---- 정원코어 (없을 때만) ----
        if (Object.FindObjectOfType<GARDENCORE>() == null) CreateCore();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = rootGo;
        Debug.Log("[정원코어 화면] 만들기 완료. 번들은 " + BUNDLEPATH + ", 교환 목록은 " + TABLEPATH + "에서 편집하세요. Ctrl+S 저장 후 Play 하세요.");
    }

    // ============================ 에셋 ============================
    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(ITEMFOLDER)) AssetDatabase.CreateFolder("Assets", "BUNDLEITEMS");
    }

    static ITEMDATA[] EnsurePlants()
    {
        EnsureFolder();
        int n = PLANTS.GetLength(0);
        ITEMDATA[] result = new ITEMDATA[n];

        for (int i = 0; i < n; i++)
        {
            ITEMDATA found = FindPlant(PLANTS[i, 0]);
            if (found == null)
            {
                found = ScriptableObject.CreateInstance<ITEMDATA>();
                found.itemName = PLANTS[i, 0];
                found.type = ITEMTYPE.Plant;
                found.startUnlocked = false;       // 번들에 낼 수 있도록 처음부터 가진 식물이 아님
                found.unlockAfterClears = 0;
                AssetDatabase.CreateAsset(found, ITEMFOLDER + "/" + PLANTS[i, 1] + ".asset");
            }
            result[i] = found;
        }

        AssetDatabase.SaveAssets();
        return result;
    }

    static ITEMDATA FindPlant(string itemName)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:ITEMDATA"))
        {
            ITEMDATA it = AssetDatabase.LoadAssetAtPath<ITEMDATA>(AssetDatabase.GUIDToAssetPath(guid));
            if (it != null && it.itemName == itemName && it.type == ITEMTYPE.Plant) return it;
        }
        return null;
    }

    static ITEMDATABASE FindDatabase()
    {
        string[] guids = AssetDatabase.FindAssets("t:ITEMDATABASE");
        return guids.Length > 0
            ? AssetDatabase.LoadAssetAtPath<ITEMDATABASE>(AssetDatabase.GUIDToAssetPath(guids[0]))
            : null;
    }

    static void AddToDatabase(ITEMDATA[] items)
    {
        ITEMDATABASE db = FindDatabase();
        if (db == null)
        {
            Debug.LogWarning("[정원코어 화면] ITEMDATABASE를 찾지 못했습니다. 새 식물 아이템을 직접 등록하세요.");
            return;
        }

        foreach (ITEMDATA it in items)
            if (!db.items.Contains(it)) db.items.Add(it);

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
    }

    static BUNDLEDATA EnsureBundle(ITEMDATA[] plants)
    {
        BUNDLEDATA bundle = AssetDatabase.LoadAssetAtPath<BUNDLEDATA>(BUNDLEPATH);
        if (bundle != null) return bundle;

        EnsureFolder();
        bundle = ScriptableObject.CreateInstance<BUNDLEDATA>();
        bundle.bundleId = "BUNDLE1";
        bundle.bundleName = "스테이지 1 번들";
        bundle.items = new List<ITEMDATA>(plants);
        bundle.gearCost = 5;
        AssetDatabase.CreateAsset(bundle, BUNDLEPATH);
        AssetDatabase.SaveAssets();
        return bundle;
    }

    static TRADETABLE GetOrCreateTable()
    {
        TRADETABLE table = AssetDatabase.LoadAssetAtPath<TRADETABLE>(TABLEPATH);
        if (table != null) return table;

        table = ScriptableObject.CreateInstance<TRADETABLE>();
        AssetDatabase.CreateAsset(table, TABLEPATH);

        foreach (string guid in AssetDatabase.FindAssets("t:ITEMDATA"))
        {
            ITEMDATA it = AssetDatabase.LoadAssetAtPath<ITEMDATA>(AssetDatabase.GUIDToAssetPath(guid));
            if (it != null && it.type == ITEMTYPE.Seed)
            {
                table.trades.Add(new TRADEENTRY { costGears = 5, result = it, resultAmount = 1 });
                break;
            }
        }

        EditorUtility.SetDirty(table);
        AssetDatabase.SaveAssets();
        return table;
    }

    static void CreateCore()
    {
        GameObject core = new GameObject("GARDENCORE");
        Undo.RegisterCreatedObjectUndo(core, "정원코어 생성");

        SpriteRenderer sr = core.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.color = new Color(0.2f, 0.8f, 0.7f, 1f);
        sr.sortingOrder = 5;
        core.transform.localScale = new Vector3(3f, 3f, 1f);

        BoxCollider2D col = core.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        if (sr.sprite != null) col.size = sr.sprite.bounds.size * 1.3f;

        GARDENCORE gc = core.AddComponent<GARDENCORE>();
        gc.promptName = "정원코어";

        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 pos = SceneView.lastActiveSceneView.pivot;
            pos.z = 0f;
            core.transform.position = pos;
        }
    }

    // ============================ UI 조각 ============================
    static void Region(Transform parent, string name, Color color, Vector2 min, Vector2 max)
    {
        Image img = Img(name, parent, color, false);
        img.rectTransform.anchorMin = min;
        img.rectTransform.anchorMax = max;
        img.rectTransform.offsetMin = Vector2.zero;
        img.rectTransform.offsetMax = Vector2.zero;
    }

    static Image Circle(string name, Transform parent, Vector2 pos, float size, Color color, bool raycast)
    {
        Image img = Img(name, parent, color, raycast);
        img.sprite = circleSprite;
        Place(img.rectTransform, CENTER, pos, new Vector2(size, size));
        return img;
    }

    static Button CircleButton(string name, Transform parent, Vector2 pos, float size, Color color, string label)
    {
        Image img = Circle(name, parent, pos, size, color, true);
        Button btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        Label(name + "LABEL", parent, label, pos + new Vector2(0f, -52f));
        return btn;
    }

    static void Label(string name, Transform parent, string text, Vector2 pos)
    {
        Text t = Txt(name, parent, text, 28, TextAnchor.MiddleCenter, COLTEXT);
        Place(t.rectTransform, CENTER, pos, new Vector2(300f, 40f));
    }

    // 스크롤 영역: 배경 + 창(VIEWPORT) + 내용(CONTENT)
    static ScrollRect MakeScroll(string name, Transform parent, Vector2 pos, Vector2 size, out RectTransform content)
    {
        Image area = Img(name, parent, new Color(1f, 1f, 1f, 0.5f), true);
        Place(area.rectTransform, CENTER, pos, size);
        ScrollRect sr = area.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = NewRect("VIEWPORT", area.transform);
        Stretch(viewport, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = NewRect("CONTENT", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = viewport;
        sr.content = content;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40f;
        return sr;
    }

    // 칸 하나: 틀 + ICON + LABEL(이미지가 없을 때 이름) + BADGE(개수)
    static RectTransform Slot(string name, Transform parent, Vector2 pos, float size, int labelSize, Vector2 badgeSize, int badgeFont)
    {
        Image frame = Img(name, parent, COLSOFT, false);
        Place(frame.rectTransform, CENTER, pos, new Vector2(size, size));
        AddSlotChildren(frame, labelSize, badgeSize, badgeFont);
        return frame.rectTransform;
    }

    static void AddSlotChildren(Image frame, int labelSize, Vector2 badgeSize, int badgeFont)
    {
        Image icon = Img("ICON", frame.transform, Color.white, false);
        Stretch(icon.rectTransform, 8f);
        icon.preserveAspect = true;

        Text label = Txt("LABEL", frame.transform, "", labelSize, TextAnchor.MiddleCenter, COLTEXT);
        Stretch(label.rectTransform, 4f);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;

        Image badge = Img("BADGE", frame.transform, COLOLIVE, false);
        RectTransform brt = badge.rectTransform;
        brt.anchorMin = new Vector2(1f, 0f);
        brt.anchorMax = new Vector2(1f, 0f);
        brt.pivot = new Vector2(1f, 0f);
        brt.anchoredPosition = new Vector2(-4f, 4f);
        brt.sizeDelta = badgeSize;
        Text bt = Txt("TEXT", badge.transform, "x1", badgeFont, TextAnchor.MiddleCenter, Color.white);
        Stretch(bt.rectTransform, 0f);
    }

    // ============================ 도우미 ============================
    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static Image Img(string name, Transform parent, Color color, bool raycast)
    {
        RectTransform rt = NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static Text Txt(string name, Transform parent, string content, int size, TextAnchor align, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Button Btn(string name, Transform parent, string label, Color bg, int size)
    {
        Image img = Img(name, parent, bg, true);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Text t = Txt("TEXT", img.transform, label, size, TextAnchor.MiddleCenter, COLTEXT);
        Stretch(t.rectTransform, 0f);
        return b;
    }

    static void Stretch(RectTransform rt, float margin)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margin, margin);
        rt.offsetMax = new Vector2(-margin, -margin);
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}