using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TRADEPANEL : MonoBehaviour
{
    public static TRADEPANEL Instance;
    const string POPUPID = "Trade";

    [Header("패널")]
    public GameObject panel;
    public Button closeButton;
    public Button tradeButton;
    public Text gearText;
    public Text messageText;

    [Header("교환 목록")]
    public TRADETABLE table;
    public Transform rowContainer;
    public GameObject rowTemplate;           // 비활성 견본 줄 (COST, RESULT 자식 필요)

    [Header("선택한 교환 (입력 한 칸, 결과 한 칸)")]
    public Transform costSlot;
    public Transform resultSlot;

    [Header("재화 표시")]
    public string currencyName = "톱니바퀴";
    public Sprite gearIcon;                  // 비워두면 이름 글자로 표시

    [Header("기타")]
    public bool pauseGame = true;
    public Color rowColor = new Color(0.98f, 0.98f, 0.96f, 1f);
    public Color rowSelectedColor = new Color(1f, 0.95f, 0.66f, 1f);
    public Color rowDisabledColor = new Color(0.94f, 0.81f, 0.79f, 1f);   // 톱니바퀴가 모자란 줄

    readonly List<Image> rowFrames = new List<Image>();
    int selected = -1;

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (panel != null) panel.SetActive(false);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (tradeButton != null) tradeButton.onClick.AddListener(OnTrade);
    }

    void Update()
    {
        if (IsOpen && GARDENINPUT.CancelPressed) Close();
    }

    // ---------- 열기 / 닫기 ----------
    public void Open()
    {
        if (IsOpen) return;
        if (Time.timeScale == 0f || UIManager.Instance.IsAnyPopupOpen) return;   // 이미 멈췄거나 다른 팝업이 열려 있으면 열지 않음

        BuildRows();
        selected = (table != null && table.trades.Count > 0) ? 0 : -1;
        UpdateView("");

        panel.SetActive(true);
        UIManager.Instance.SetPopupOpen(POPUPID, true, pauseGame);   // 정지와 입력 잠금은 UIManager가 처리
    }

    public void Close()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        UIManager.Instance.SetPopupOpen(POPUPID, false, pauseGame);
    }

    // ---------- 목록 ----------
    void BuildRows()
    {
        rowFrames.Clear();
        Clear(rowContainer);

        if (table == null)
        {
            Debug.LogWarning("[교환] TRADEPANEL의 Table이 연결되지 않았습니다.");
            return;
        }

        for (int i = 0; i < table.trades.Count; i++)
        {
            TRADEENTRY t = table.trades[i];
            if (t == null || t.result == null) { rowFrames.Add(null); continue; }

            GameObject row = Instantiate(rowTemplate, rowContainer);
            row.name = "ROW" + i;
            row.SetActive(true);

            FillSlot(row.transform.Find("COST"), gearIcon, currencyName, t.costGears);
            FillSlot(row.transform.Find("RESULT"), t.result.icon, t.result.itemName, t.resultAmount);

            int index = i;
            row.GetComponent<Button>().onClick.AddListener(() => Select(index));
            rowFrames.Add(row.GetComponent<Image>());
        }
    }

    void Select(int index)
    {
        selected = index;
        UpdateView("");
    }

    TRADEENTRY CurrentTrade()
    {
        if (table == null || selected < 0 || selected >= table.trades.Count) return null;
        TRADEENTRY t = table.trades[selected];
        return (t != null && t.result != null) ? t : null;
    }

    // ---------- 교환 ----------
    void OnTrade()
    {
        TRADEENTRY t = CurrentTrade();
        if (t == null) return;

        if (!INVENTORY.SpendGears(t.costGears))
        {
            UpdateView(currencyName + "가 부족합니다");
            return;
        }

        INVENTORY.Add(t.result.itemName, t.resultAmount);
        UpdateView("교환 완료!  " + t.result.itemName + " x" + t.resultAmount);
    }

    // ---------- 화면 갱신 ----------
    void UpdateView(string message)
    {
        int gears = INVENTORY.Data.gears;
        if (gearText != null) gearText.text = "보유 " + currencyName + "  " + gears;

        RefreshRowColors(gears);

        TRADEENTRY t = CurrentTrade();
        if (t == null)
        {
            FillSlot(costSlot, null, "", 0);
            FillSlot(resultSlot, null, "", 0);
            if (tradeButton != null) tradeButton.interactable = false;
            if (messageText != null) messageText.text = message != "" ? message : "교환할 항목이 없습니다";
            return;
        }

        bool afford = gears >= t.costGears;
        FillSlot(costSlot, gearIcon, currencyName, t.costGears);
        FillSlot(resultSlot, t.result.icon, t.result.itemName, t.resultAmount);

        if (tradeButton != null) tradeButton.interactable = afford;
        if (messageText != null)
            messageText.text = message != "" ? message : (afford ? "" : currencyName + "가 부족합니다");
    }

    void RefreshRowColors(int gears)
    {
        for (int i = 0; i < rowFrames.Count; i++)
        {
            if (rowFrames[i] == null) continue;

            TRADEENTRY t = table.trades[i];
            if (i == selected) rowFrames[i].color = rowSelectedColor;
            else rowFrames[i].color = gears >= t.costGears ? rowColor : rowDisabledColor;
        }
    }

    // 칸 하나 채우기: 이미지가 있으면 이미지, 없으면 이름 글자. count가 0이면 개수 표시 숨김
    void FillSlot(Transform slot, Sprite icon, string label, int count)
    {
        if (slot == null) return;

        Transform iconTf = slot.Find("ICON");
        Transform labelTf = slot.Find("LABEL");
        Transform badgeTf = slot.Find("BADGE");

        if (iconTf != null)
        {
            Image img = iconTf.GetComponent<Image>();
            if (img != null) { img.sprite = icon; img.enabled = icon != null; }
        }

        if (labelTf != null)
        {
            labelTf.gameObject.SetActive(icon == null && !string.IsNullOrEmpty(label));
            Text t = labelTf.GetComponent<Text>();
            if (t != null) t.text = label;
        }

        if (badgeTf != null)
        {
            badgeTf.gameObject.SetActive(count > 0);
            Text t = badgeTf.GetComponentInChildren<Text>();
            if (t != null && count > 0) t.text = "x" + count;
        }
    }

    void Clear(Transform parent)
    {
        if (parent == null) return;
        foreach (Transform c in parent)
        {
            c.gameObject.SetActive(false);
            Destroy(c.gameObject);
        }
    }

    // ---------- 테스트용 (Play 중 컴포넌트 ⋮ 메뉴) ----------
    [ContextMenu("TEST 톱니바퀴 +50")]
    void TestAddGears()
    {
        INVENTORY.Data.gears += 50;
        INVENTORY.Save();
        if (IsOpen) UpdateView("");
    }
}