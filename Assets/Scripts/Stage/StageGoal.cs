using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 맵 에디터로 배치한 Stage/Markers/Goal 에 플레이어가 닿으면 스테이지 클리어 처리.
/// RESULTSCREEN이 씬에 있으면 UIManager를 통해 결과창을 띄우고, 없으면 기본 클리어 UI를 표시한다.
/// </summary>
public class StageGoal : MonoBehaviour
{
    [SerializeField] private Vector2 goalSize = new Vector2(1f, 1f);
    [SerializeField] private KeyCode quickRestartKey = KeyCode.R;
    [SerializeField] private EnemyClearObjective enemyObjective;
    [SerializeField] private string continueScene;
    [SerializeField] private string clearTitle = "STAGE CLEAR";

    private PlayerController2D player;
    private Collider2D playerCol;
    private bool cleared;
    private bool hasResultScreen;
    private bool usesTrigger;

    public bool IsCleared => cleared;
    public event System.Action Cleared;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneCallback()
    {
        SceneManager.sceneLoaded -= AttachToMapMarker;
        SceneManager.sceneLoaded += AttachToMapMarker;
    }

    private static void AttachToMapMarker(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != "Stage") continue;

            Transform goal = root.transform.Find("Markers/Goal");
            if (goal != null && !goal.TryGetComponent<StageGoal>(out _))
                goal.gameObject.AddComponent<StageGoal>();
        }
    }

    private void Awake()
    {
        usesTrigger = TryGetComponent<Collider2D>(out var goalCollider) && goalCollider.isTrigger;
    }

    private void Start()
    {
        if (usesTrigger) return;
        player = FindObjectOfType<PlayerController2D>();
        if (player != null) playerCol = player.GetComponent<Collider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || !usesTrigger || cleared || !other.CompareTag("Player")) return;

        player = other.GetComponentInParent<PlayerController2D>();
        Clear();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (enemyObjective != null && enemyObjective.IsComplete)
            OnTriggerEnter2D(other);
    }

    private void Update()
    {
        if (cleared)
        {
            if (!hasResultScreen)
            {
                if (Input.GetKeyDown(quickRestartKey)) UIManager.Instance.LoadScene(gameObject.scene.name);
                else if (!string.IsNullOrEmpty(continueScene) && GameInput.ConfirmDown) Continue();
            }
            return;
        }

        if (usesTrigger || playerCol == null) return;

        Bounds goal = new Bounds(transform.position, new Vector3(goalSize.x, goalSize.y, 10f));
        if (goal.Intersects(playerCol.bounds))
            Clear();
    }

    private void Clear()
    {
        if (cleared || (enemyObjective != null && !enemyObjective.IsComplete)) return;

        cleared = true;
        if (player != null) player.SetInputLocked(true);
        GameManager.Instance.Progress.MarkCleared(gameObject.scene.name);
        Cleared?.Invoke();

        hasResultScreen = UIManager.Instance.TryShowStageResult();
    }

    private void Continue()
    {
        UIManager.Instance.LoadScene(continueScene);
    }

    private void OnGUI()
    {
        if (!cleared || hasResultScreen) return;

        GUIStyle big = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 48,
            fontStyle = FontStyle.Bold
        };
        big.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 80), clearTitle, big);

        big.fontSize = 22;
        float promptY = Screen.height * 0.35f + 80f;
        GUI.Label(new Rect(0, promptY, Screen.width, 40), quickRestartKey + " : 다시 시작", big);
        if (!string.IsNullOrEmpty(continueScene) &&
            GUI.Button(new Rect(Screen.width * 0.5f - 90f, promptY + 48f, 180f, 42f), "정원으로 (Enter)"))
            Continue();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.3f, 0.5f);
        if (TryGetComponent<Collider2D>(out var goalCollider) && goalCollider.isTrigger)
            Gizmos.DrawWireCube(goalCollider.bounds.center, goalCollider.bounds.size);
        else
            Gizmos.DrawWireCube(transform.position, goalSize);
    }
}
