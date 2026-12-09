using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class EnemyClearObjective : MonoBehaviour
{
    [SerializeField] private Text statusText;
    [SerializeField] private SpriteRenderer exitBeacon;
    [SerializeField] private Color lockedColor = new Color(1f, 0.55f, 0.3f);
    [SerializeField] private Color openColor = new Color(0.45f, 1f, 0.75f);

    private readonly HashSet<Health> remaining = new HashSet<Health>();
    private int enemyCount;

    public int RemainingCount => remaining.Count;
    public bool IsComplete => enemyCount > 0 && remaining.Count == 0;

    private void Start()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (Health enemy in root.GetComponentsInChildren<Health>(true))
            {
                if (enemy.Team != Team.Enemy || !remaining.Add(enemy)) continue;
                enemy.Died += OnEnemyDied;
            }
        }

        enemyCount = remaining.Count;
        RefreshStatus();
    }

    private void OnEnemyDied(Health enemy)
    {
        if (!remaining.Remove(enemy)) return;

        enemy.Died -= OnEnemyDied;
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        if (statusText != null)
        {
            statusText.text = enemyCount == 0 ? "튜토리얼 적 배치를 확인하세요"
                : IsComplete ? "출구 개방  ·  오른쪽 출구로 이동"
                : $"남은 적 {remaining.Count}/{enemyCount}  ·  출구 잠김";
            statusText.color = IsComplete ? openColor : Color.white;
        }

        if (exitBeacon != null) exitBeacon.color = IsComplete ? openColor : lockedColor;
    }

    private void OnDestroy()
    {
        foreach (Health enemy in remaining)
            if (enemy != null) enemy.Died -= OnEnemyDied;
    }
}
