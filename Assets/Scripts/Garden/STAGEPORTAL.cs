using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class STAGEPORTAL : INTERACTABLE
{
    public string sceneName = "STAGESELECT";

    private bool changingScene;
    private Collider2D exitArea;
    private Collider2D playerBody;

    void Reset() { promptName = "스테이지 선택"; }

    private void Start()
    {
        exitArea = GetComponent<Collider2D>();
        PlayerController2D player = FindObjectOfType<PlayerController2D>();
        if (player != null) playerBody = player.GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        if (!changingScene && playerBody != null && exitArea.Distance(playerBody).isOverlapped)
            Interact();
    }

    public override void Interact()
    {
        if (changingScene || UIManager.Instance.IsAnyPopupOpen) return;

        changingScene = true;
        UIManager.Instance.LoadScene(sceneName);
    }
}
