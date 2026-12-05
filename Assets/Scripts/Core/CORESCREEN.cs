using UnityEngine;
using UnityEngine.UI;

public class CORESCREEN : MonoBehaviour
{
    public static CORESCREEN Instance;

    const string POPUPID = "Core";
    const string GEARKEY = "__GEARS__";

    // 지도 위의 스테이지 원 하나
    [System.Serializable]
    public class STAGENODE
    {
        public string label = "스테이지 1";
        public Button button;
        public BUNDLEDATA bundle;     // 비어 있으면 준비 중 (원이 비활성)
    }

    [Header("화면")]
    public GameObject root;           // 전체 (열고 닫기)
    public GameObject mapScreen;      // 화면 A: 지도 + 교환창
    public GameObject bundleScreen;   // 화면 B: 인벤토리 + 번들
    public Button closeButton;        // A의 닫기
    public Button backButton;         // B의 뒤로

    [Header("A: 지도 / 교환")]
    public STAGENODE[] nodes;
    public TRADEPANEL trade;

    [Header("B: 인벤토리 / 번들")]
    public Transform inventoryContainer;
    public GameObject slotTemplate;   // 인벤토리와 번들이 함께 쓰는 비활성 칸 견본
    public Text bundleNameText;
    public Image bundleImage;
    public Transform bundleSlotContainer;
    public Text statusText;
    public Text gearText;

    [Header("재화 표시")]
    public string currencyName = "톱니바퀴";
    public Sprite gearIcon;           // 비워두면 이름 글자로 표시

    [Header("기타")]
    public bool pauseGame = true;
    public Color slotColor = new Color(0.98f, 0.98f, 0.96f, 1f);
    public Color emptyBundleColor = new Color(0.8f, 0.8f, 0.76f, 1f);    // 아직 안 채운 번들 칸
    public Color filledColor = new Color(0.78f, 0.9f, 0.72f, 1f);        // 채운 번들 칸
    [Range(0f, 1f)] public float ghostAlpha = 0.35f;                      // 안 채운 칸의 흐림 정도

    BUNDLEDATA current;

    public bool IsOpen { get { return root != null && root.activeSelf; } }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (root != null) root.SetActive(false);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (backButton != null) backButton.onClick.AddListener(ShowMap);

        if (nodes != null)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                int index = i;
                if (nodes[i].button != null) nodes[i].button.onClick.AddListener(() => OpenBundle(index));
            }
        }
    }

    void Update()
    {
        if (!IsOpen) return;

        if (GARDENINPUT.CancelPressed)
        {
            if (bundleScreen.activeSelf) ShowMap();      // B에서는 한 단계 뒤로
            else Close();
        }
    }

    // ---------- 열기 / 닫기 ----------
    public void Open()
    {
        if (IsOpen) return;
        if (Time.timeScale == 0f || UIManager.Instance.IsAnyPopupOpen) return;   // 이미 멈췄거나 다른 팝업이 열려 있으면 열지 않음

        root.SetActive(true);
        ShowMap();
        UIManager.Instance.SetPopupOpen(POPUPID, true, pauseGame);               // 정지와 입력 잠금은 UIManager가 처리
    }

    public void Close()
    {
        if (!IsOpen) return;
        root.SetActive(false);
        UIManager.Instance.SetPopupOpen(POPUPID, false, pauseGame);
    }

    // ---------- 화면 A ----------
    void ShowMap()
    {
        current = null;
        mapScreen.SetActive(true);
        bundleScreen.SetActive(false);

        if (trade != null) trade.Rebuild();

        if (nodes != null)
            foreach (STAGENODE n in nodes)
                if (n.button != null) n.button.interactable = n.bundle != null;
    }

    // ---------- 화면 B ----------
    void OpenBundle(int index)
    {
        if (nodes == null || index < 0 || index >= nodes.Length) return;
        if (nodes[index].bundle == null) return;

        current = nodes[index].bundle;
        mapScreen.SetActive(false);
        bundleScreen.SetActive(true);
        RefreshBundle("");
    }

    void RefreshBundle(string message)
    {
        if (current == null) return;

        if (bundleNameText != null) bundleNameText.text = current.bundleName;
        if (bundleImage != null)
        {
            bundleImage.sprite = current.image;
            bundleImage.enabled = current.image != null;
        }
        if (gearText != null) gearText.text = "보유 " + currencyName + "  " + INVENTORY.Data.gears;

        Clear(bundleSlotContainer);
        Clear(inventoryContainer);

        // ---- 번들 칸: 필요한 아이템 + 톱니바퀴 ----
        int total = 0, filled = 0;

        foreach (ITEMDATA item in current.items)
        {
            if (item == null) continue;
            ITEMDATA it = item;

            total++;
            bool done = INVENTORY.IsDonated(current.bundleId, it.itemName);
            if (done) filled++;
            CreateBundleSlot(it.icon, it.itemName, 0, done, () => DonateItem(it));
        }

        if (current.gearCost > 0)
        {
            total++;
            bool done = INVENTORY.IsDonated(current.bundleId, GEARKEY);
            if (done) filled++;
            CreateBundleSlot(gearIcon, currencyName, current.gearCost, done, PayGears);
        }

        // ---- 인벤토리: 이 번들에 필요한 것 중, 아직 안 넣었고 가지고 있는 것만 ----
        foreach (ITEMDATA item in current.items)
        {
            if (item == null) continue;
            if (INVENTORY.IsDonated(current.bundleId, item.itemName)) continue;

            bool have = current.consumeItems ? INVENTORY.CanTake(item) : INVENTORY.IsOwned(item);
            if (have) CreateInventorySlot(item);
        }

        if (statusText != null)
        {
            if (total > 0 && filled == total) statusText.text = "번들 완성!";
            else if (message != "") statusText.text = message;
            else statusText.text = "왼쪽 아이템을 눌러 넣으세요  (" + filled + " / " + total + ")";
        }
    }

    void CreateBundleSlot(Sprite icon, string label, int count, bool done, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = Instantiate(slotTemplate, bundleSlotContainer);
        go.SetActive(true);

        SLOTUTIL.Fill(go.transform, icon, label, count, done ? 1f : ghostAlpha);

        Image frame = go.GetComponent<Image>();
        if (frame != null) frame.color = done ? filledColor : emptyBundleColor;

        Button btn = go.GetComponent<Button>();
        if (btn == null) return;

        if (done) Destroy(btn);                       // 이미 채운 칸은 누를 수 없음
        else btn.onClick.AddListener(onClick);        // 빈 칸을 누르면 바로 넣기
    }

    void CreateInventorySlot(ITEMDATA item)
    {
        GameObject go = Instantiate(slotTemplate, inventoryContainer);
        go.SetActive(true);

        SLOTUTIL.Fill(go.transform, item.icon, item.itemName, 0);

        Image frame = go.GetComponent<Image>();
        if (frame != null) frame.color = slotColor;

        Button btn = go.GetComponent<Button>();
        ITEMDATA it = item;
        if (btn != null) btn.onClick.AddListener(() => DonateItem(it));
    }

    // ---------- 넣기 ----------
    void DonateItem(ITEMDATA item)
    {
        if (current == null || item == null) return;
        if (INVENTORY.IsDonated(current.bundleId, item.itemName)) return;

        bool ok = current.consumeItems ? INVENTORY.TakeOne(item) : INVENTORY.IsOwned(item);
        if (!ok)
        {
            RefreshBundle("아이템이 없습니다");
            return;
        }

        INVENTORY.SetDonated(current.bundleId, item.itemName);
        RefreshBundle(item.itemName + "을(를) 넣었습니다");
    }

    void PayGears()
    {
        if (current == null || current.gearCost <= 0) return;
        if (INVENTORY.IsDonated(current.bundleId, GEARKEY)) return;

        if (!INVENTORY.SpendGears(current.gearCost))
        {
            RefreshBundle(currencyName + "가 부족합니다");
            return;
        }

        INVENTORY.SetDonated(current.bundleId, GEARKEY);
        RefreshBundle(currencyName + " " + current.gearCost + "개를 넣었습니다");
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
        if (!IsOpen) return;
        if (current != null) RefreshBundle("");
        else if (trade != null) trade.Rebuild();
    }

    [ContextMenu("TEST 번들 재료 지급")]
    void TestGrantMaterials()
    {
        if (nodes == null) return;

        foreach (STAGENODE n in nodes)
        {
            if (n.bundle == null) continue;
            foreach (ITEMDATA item in n.bundle.items)
            {
                if (item == null) continue;

                if (item.type == ITEMTYPE.Plant || item.type == ITEMTYPE.Animal)
                {
                    if (!INVENTORY.Data.unlockedNames.Contains(item.itemName))
                        INVENTORY.Data.unlockedNames.Add(item.itemName);
                }
                else
                {
                    INVENTORY.Data.itemNames.Add(item.itemName);
                }
            }
        }

        INVENTORY.Save();
        if (IsOpen && current != null) RefreshBundle("");
    }

    [ContextMenu("TEST 번들 초기화")]
    void TestResetBundles()
    {
        if (nodes == null) return;
        foreach (STAGENODE n in nodes)
            if (n.bundle != null) INVENTORY.ResetBundle(n.bundle.bundleId);

        if (IsOpen && current != null) RefreshBundle("");
    }
}