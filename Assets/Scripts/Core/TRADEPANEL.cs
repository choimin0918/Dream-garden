using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 화면 A 오른쪽의 교환창 (목록 선택, 교환 처리). 열고 닫기는 CORESCREEN이 담당
public class TRADEPANEL : MonoBehaviour
{
    [Header("교환 UI")]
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

    [Header("색")]
    public Color rowColor = new Color(0.98f, 0.98f, 0.96f, 1f);
    public Color rowSelectedColor = new Color(1f, 0.95f, 0.66f, 1f);
    public Color rowDisabledColor = new Color(0.94f, 0.81f, 0.79f, 1f);   // 톱니바퀴가 모자란 줄

    readonly List<Image> rowFrames = new List<Image>();
    int selected = -1;

    void Awake()
    {
        if (tradeButton != null) tradeButton.onClick.AddListener(OnTrade);
    }

    // CORESCREEN이 화면 A를 열 때마다 호출
    public void Rebuild()
    {
        BuildRows();
        selected = (table != null && table.trades.Count > 0) ? 0 : -1;
        UpdateView("");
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

            SLOTUTIL.Fill(row.transform.Find("COST"), gearIcon, currencyName, t.costGears);
            SLOTUTIL.Fill(row.transform.Find("RESULT"), t.result.icon, t.result.itemName, t.resultAmount);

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
            SLOTUTIL.Fill(costSlot, null, "", 0);
            SLOTUTIL.Fill(resultSlot, null, "", 0);
            if (tradeButton != null) tradeButton.interactable = false;
            if (messageText != null) messageText.text = message != "" ? message : "교환할 항목이 없습니다";
            return;
        }

        bool afford = gears >= t.costGears;
        SLOTUTIL.Fill(costSlot, gearIcon, currencyName, t.costGears);
        SLOTUTIL.Fill(resultSlot, t.result.icon, t.result.itemName, t.resultAmount);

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

    void Clear(Transform parent)
    {
        if (parent == null) return;
        foreach (Transform c in parent)
        {
            c.gameObject.SetActive(false);
            Destroy(c.gameObject);
        }
    }
}