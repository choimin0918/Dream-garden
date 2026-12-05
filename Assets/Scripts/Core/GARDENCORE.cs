using UnityEngine;

public class GARDENCORE : INTERACTABLE
{
    void Reset() { promptName = "정원코어"; }

    public override string GetPrompt() { return promptName + " (교환 / 번들)"; }

    public override void Interact()
    {
        if (CORESCREEN.Instance != null) CORESCREEN.Instance.Open();
        else Debug.LogWarning("[정원코어] 씬에 CORESCREEN이 없습니다. Tools > 정원코어 화면 자동 만들기를 실행하세요.");
    }
}