using UnityEngine;

public class GARDENCORE : INTERACTABLE
{
    void Reset() { promptName = "정원코어"; }

    public override string GetPrompt() { return promptName + " (교환)"; }

    public override void Interact()
    {
        if (TRADEPANEL.Instance != null) TRADEPANEL.Instance.Open();
        else Debug.LogWarning("[정원코어] 씬에 TRADEPANEL이 없습니다.");
    }
}