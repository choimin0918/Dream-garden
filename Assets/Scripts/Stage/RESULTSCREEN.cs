using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RESULTSCREEN : MonoBehaviour
{
    [Header("패널")]
    public GameObject panel;

    [Header("텍스트")]
    public Text playTimeText;
    public Text gearText;
    public Text itemText;
    public Text plantText;
    public Text animalText;

    [Header("아이콘 (선택, 비워도 됨)")]
    public Image[] plantIcons;  // 3개
    public Image animalIcon;    // 1개

    [Header("확인 버튼")]
    public Button confirmButton;

    [Header("이동할 씬")]
    public string gardenSceneName = "GARDEN";

    [Header("해금 판정")]
    public ITEMDATABASE database;
    [SerializeField, Min(0)] private int clearGearReward;
    private bool shown;

    private bool applied;

    void Start()
    {
        RUNTRACKER.StartRun();
        panel.SetActive(false);

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirm);
    }

    // 클리어 시 호출
    public void Show()
    {
        if (shown) return;            // 중복 호출 방지
        shown = true;

        RUNTRACKER.EndRun();
        List<ITEMDATA> unlocked = INVENTORY.RegisterClear(database);

        playTimeText.text = "플레이 타임  " + RUNTRACKER.FormatTime();
        gearText.text = "획득한 톱니바퀴  " + (RUNTRACKER.Gears + clearGearReward);
        itemText.text = "획득한 아이템\n" + BuildItemList() + BuildUnlockList(unlocked);

        ShowAbilities();
        panel.SetActive(true);
    }

    string BuildUnlockList(List<ITEMDATA> unlocked)
    {
        if (unlocked == null || unlocked.Count == 0) return "";
        string r = "\n새로 해금\n";
        foreach (ITEMDATA it in unlocked) r += it.itemName + "\n";
        return r;
    }
    void ShowAbilities()
    {
        // 식물 3개
        string plants = "";
        for (int i = 0; i < GAMEDATA.Plants.Length; i++)
        {
            ITEMDATA p = GAMEDATA.Plants[i];
            if (p != null) plants += p.itemName + "  ";
            SetIcon(plantIcons, i, p);
        }
        plantText.text = "사용한 식물 능력  " + (plants == "" ? "없음" : plants);

        // 동물 1개
        ITEMDATA a = GAMEDATA.Animal;
        animalText.text = "사용한 동물 능력  " + (a != null ? a.itemName : "없음");
        if (animalIcon != null)
        {
            animalIcon.enabled = a != null && a.icon != null;
            if (animalIcon.enabled) animalIcon.sprite = a.icon;
        }
    }

    void SetIcon(Image[] icons, int index, ITEMDATA item)
    {
        if (icons == null || index >= icons.Length || icons[index] == null) return;
        icons[index].enabled = item != null && item.icon != null;
        if (icons[index].enabled) icons[index].sprite = item.icon;
    }

    string BuildItemList()
    {
        if (RUNTRACKER.Items.Count == 0) return "없음";

        var counts = new Dictionary<string, int>();
        foreach (ITEMDATA it in RUNTRACKER.Items)
        {
            if (counts.ContainsKey(it.itemName)) counts[it.itemName]++;
            else counts[it.itemName] = 1;
        }

        string result = "";
        foreach (var pair in counts)
            result += pair.Key + " x" + pair.Value + "\n";
        return result;
    }

    private void Update()
    {
        if (shown && GameInput.ConfirmDown) OnConfirm();
    }

    public void OnConfirm()
    {
        if (!shown || applied) return;       // 중복 클릭 방지
        applied = true;

        RUNTRACKER.AddGear(clearGearReward);
        INVENTORY.ApplyRun();
        RUNTRACKER.DiscardRun();
        UIManager.Instance.LoadScene(gardenSceneName);
    }
}