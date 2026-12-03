using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>톱니(골드) 표시 UI. 값은 저장된 톱니(INVENTORY)와 이번 판 획득분(RUNTRACKER)에서 읽는다.</summary>
public class GoldCounter : MonoBehaviour
{
    // 저장된 톱니 + 이번 판에 얻은 톱니 (정산 확인 전). 기존처럼 읽기 전용
    public static int Gold { get { return INVENTORY.Data.gears + RUNTRACKER.Gears; } }

    private static GoldCounter instance;
    private GUIStyle style;
    [SerializeField] private string label = "톱니";
    [SerializeField] private Vector2 screenOffset = new Vector2(20f, 20f);
    [SerializeField, Min(10)] private int fontSize = 24;
    [Tooltip("이 이름의 씬에서는 표시하지 않음")]
    [SerializeField] private string[] hiddenScenes = { "title", "GAMETITLE" };

    public static GoldCounter EnsureInstance()
    {
        if (instance != null) return instance;
        instance = FindObjectOfType<GoldCounter>();
        if (instance == null) instance = new GameObject("Gold Counter UI").AddComponent<GoldCounter>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 기존 호출부(봇이 골드를 줄 때 등)는 그대로 동작.
    // 이번 판 기록에 쌓였다가 정산 화면의 확인을 누르면 저장됨
    public static void Add(int amount)
    {
        RUNTRACKER.AddGear(Mathf.Max(0, amount));
    }

    private void OnGUI()
    {
        // 타이틀 계열 씬, 소지품이 열려 있을 때는 숨김 (소지품 화면에 같은 숫자가 있어 겹침)
        if (System.Array.IndexOf(hiddenScenes, SceneManager.GetActiveScene().name) >= 0) return;
        if (INVENTORYUI.Instance != null && INVENTORYUI.Instance.IsOpen) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = fontSize;
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = Color.white;
            style.alignment = TextAnchor.UpperRight;
        }
        GUI.Label(new Rect(Screen.width - 190f - screenOffset.x, screenOffset.y, 170f, 40f), label + ": " + Gold, style);
    }
}