using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TRADEPANELBUILDER
{
    const string TABLEPATH = "Assets/TRADETABLE.asset";

    static readonly Color32 COLBG = new Color32(0xF0, 0xF0, 0xE6, 255);
    static readonly Color32 COLSOFT = new Color32(0xE0, 0xE2, 0xD5, 255);
    static readonly Color32 COLOLIVE = new Color32(0x6B, 0x76, 0x55, 255);
    static readonly Color32 COLTEXT = new Color32(0x4A, 0x55, 0x3A, 255);
    static readonly Color32 COLGREEN = new Color32(0x2E, 0x9E, 0x4F, 255);
    static readonly Color32 COLROW = new Color32(0xFA, 0xFA, 0xF5, 255);
    static readonly Vector2 CENTER = new Vector2(0.5f, 0.5f);

    static Font font;

    [MenuItem("Tools/정원코어 교환 UI 자동 만들기")]
    static void Build()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!EditorUtility.DisplayDialog("정원코어 교환 UI",
            "현재 열린 씬 [" + sceneName + "]에 교환 UI와 정원코어를 만듭니다.\nGARDEN 씬이 맞나요?",
            "만들기", "취소"))
            return;

        TRADEPANEL old = Object.FindObjectOfType<TRADEPANEL>(true);
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("정원코어 교환 UI", "이미 만들어진 교환 UI가 있습니다. 지우고 다시 만들까요?", "다시 만들기", "취소"))
                return;
            Undo.DestroyObjectImmediate(old.gameObject);
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        TRADETABLE table = GetOrCreateTable();

        // ---- 별도 Canvas (정원 Canvas 설정과 무관하게 1920x1080 기준) ----
        GameObject rootGo = new GameObject("TRADEUI",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(rootGo, "교환 UI 생성");

        Canvas canvas = rootGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = rootGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        TRADEPANEL tp = rootGo.AddComponent<TRADEPANEL>();

        // ---- 패널: 어두운 배경 + 창 ----
        RectTransform panel = NewRect("PANEL", rootGo.transform);
        Stretch(panel, 0f);

        Image dim = Img("DIM", panel, new Color(0f, 0f, 0f, 0.55f), true);
        Stretch(dim.rectTransform, 0f);

        Image window = Img("WINDOW", panel, COLBG, true);
        Place(window.rectTransform, CENTER, Vector2.zero, new Vector2(1160f, 680f));
        Transform w = window.transform;

        // ---- 제목 / 닫기 ----
        Text titleLeft = Txt("TITLELEFT", w, "교환 목록", 34, TextAnchor.MiddleCenter, COLTEXT);
        Place(titleLeft.rectTransform, CENTER, new Vector2(-330f, 290f), new Vector2(440f, 50f));

        Text titleRight = Txt("TITLERIGHT", w, "정원코어", 34, TextAnchor.MiddleCenter, COLGREEN);
        Place(titleRight.rectTransform, CENTER, new Vector2(250f, 290f), new Vector2(500f, 50f));

        Button close = Btn("CLOSEBUTTON", w, "X", COLSOFT, 36);
        Place(close.GetComponent<RectTransform>(), CENTER, new Vector2(525f, 290f), new Vector2(70f, 70f));

        // ---- 왼쪽: 교환 목록 (스크롤) ----
        Image list = Img("LIST", w, new Color(1f, 1f, 1f, 0.5f), true);
        Place(list.rectTransform, CENTER, new Vector2(-330f, -20f), new Vector2(440f, 520f));
        ScrollRect scroll = list.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = NewRect("VIEWPORT", list.transform);
        Stretch(viewport, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = NewRect("CONTENT", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(0, 0, 8, 8);
        vlg.childControlWidth = false;           // 줄 크기는 견본에 정한 값을 유지
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        // ---- 줄 견본 (비활성): [톱니바퀴 칸] → [결과 칸] ----
        Image row = Img("ROWTEMPLATE", w, COLROW, true);
        Place(row.rectTransform, CENTER, Vector2.zero, new Vector2(420f, 84f));
        Button rowBtn = row.gameObject.AddComponent<Button>();
        rowBtn.targetGraphic = row;

        Slot("COST", row.transform, new Vector2(-135f, 0f), 68f, 16, new Vector2(40f, 22f), 16);
        Text rowArrow = Txt("ARROW", row.transform, "→", 40, TextAnchor.MiddleCenter, COLOLIVE);
        Place(rowArrow.rectTransform, CENTER, Vector2.zero, new Vector2(80f, 60f));
        Slot("RESULT", row.transform, new Vector2(135f, 0f), 68f, 16, new Vector2(40f, 22f), 16);

        row.gameObject.SetActive(false);

        // ---- 오른쪽: 선택한 교환 (입력 한 칸 → 결과 한 칸) ----
        RectTransform costSlot = Slot("COSTSLOT", w, new Vector2(130f, 80f), 140f, 24, new Vector2(64f, 30f), 22);
        Text arrow = Txt("ARROW", w, "→", 64, TextAnchor.MiddleCenter, COLOLIVE);
        Place(arrow.rectTransform, CENTER, new Vector2(250f, 80f), new Vector2(100f, 100f));
        RectTransform resultSlot = Slot("RESULTSLOT", w, new Vector2(370f, 80f), 140f, 24, new Vector2(64f, 30f), 22);

        Text gear = Txt("GEARTEXT", w, "보유 톱니바퀴  0", 34, TextAnchor.MiddleCenter, COLTEXT);
        Place(gear.rectTransform, CENTER, new Vector2(250f, -60f), new Vector2(500f, 50f));

        Text msg = Txt("MESSAGE", w, "", 30, TextAnchor.MiddleCenter, COLOLIVE);
        Place(msg.rectTransform, CENTER, new Vector2(250f, -120f), new Vector2(500f, 50f));

        Button trade = Btn("TRADEBUTTON", w, "교환", COLSOFT, 40);
        Place(trade.GetComponent<RectTransform>(), CENTER, new Vector2(250f, -210f), new Vector2(260f, 80f));

        // ---- TRADEPANEL 연결 ----
        tp.panel = panel.gameObject;
        tp.closeButton = close;
        tp.tradeButton = trade;
        tp.gearText = gear;
        tp.messageText = msg;
        tp.table = table;
        tp.rowContainer = content;
        tp.rowTemplate = row.gameObject;
        tp.costSlot = costSlot;
        tp.resultSlot = resultSlot;

        // ---- 정원코어 (없을 때만) ----
        if (Object.FindObjectOfType<GARDENCORE>() == null) CreateCore();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = rootGo;
        Debug.Log("[교환 UI] 만들기 완료. 교환 목록은 " + TABLEPATH + "에서 편집하세요. Ctrl+S로 저장 후 Play 하세요.");
    }

    static TRADETABLE GetOrCreateTable()
    {
        TRADETABLE table = AssetDatabase.LoadAssetAtPath<TRADETABLE>(TABLEPATH);
        if (table != null) return table;

        table = ScriptableObject.CreateInstance<TRADETABLE>();
        AssetDatabase.CreateAsset(table, TABLEPATH);

        ITEMDATA seed = FindFirstSeed();
        if (seed != null)
            table.trades.Add(new TRADEENTRY { costGears = 5, result = seed, resultAmount = 1 });
        else
            Debug.LogWarning("[교환 UI] 씨앗 유형 아이템을 찾지 못해 교환 목록이 비어 있습니다. " + TABLEPATH + "에 직접 추가하세요.");

        EditorUtility.SetDirty(table);
        AssetDatabase.SaveAssets();
        return table;
    }

    static ITEMDATA FindFirstSeed()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:ITEMDATA"))
        {
            ITEMDATA it = AssetDatabase.LoadAssetAtPath<ITEMDATA>(AssetDatabase.GUIDToAssetPath(guid));
            if (it != null && it.type == ITEMTYPE.Seed) return it;
        }
        return null;
    }

    static void CreateCore()
    {
        GameObject core = new GameObject("GARDENCORE");
        Undo.RegisterCreatedObjectUndo(core, "정원코어 생성");

        SpriteRenderer sr = core.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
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

    // 칸 하나: 틀 + ICON + LABEL(이미지가 없을 때 이름) + BADGE(개수)
    static RectTransform Slot(string name, Transform parent, Vector2 pos, float size, int labelSize, Vector2 badgeSize, int badgeFont)
    {
        Image frame = Img(name, parent, COLSOFT, false);
        Place(frame.rectTransform, CENTER, pos, new Vector2(size, size));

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

        return frame.rectTransform;
    }

    // ---------- 도우미 ----------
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