using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public sealed class GamePauseMenu : MonoBehaviour
{
    private const string PopupId = "PauseMenu";

    [SerializeField] private Button openButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button gardenButton;
    [SerializeField] private Button titleButton;

    private UIManager manager;
    private GameObject previousSelection;
    private bool available;
    private bool inGarden;

    private bool IsOpen => panel.activeSelf;

    private void Awake()
    {
        manager = GetComponentInParent<UIManager>();
        openButton.onClick.AddListener(Open);
        resumeButton.onClick.AddListener(Resume);
        gardenButton.onClick.AddListener(() => Leave("GARDEN"));
        titleButton.onClick.AddListener(() => Leave("title"));
    }

    public void ResetForScene(string sceneName)
    {
        inGarden = sceneName == "GARDEN";
        available = inGarden || sceneName == "STAGESELECT" || sceneName == "tutorial" ||
            sceneName == "SampleScene" || sceneName == "Attack test";
        previousSelection = null;
        panel.SetActive(false);
        gardenButton.gameObject.SetActive(!inGarden);
        UpdateOpenButton();
    }

    private void Update()
    {
        if (available && GameInput.CancelDown)
        {
            if (IsOpen) Resume();
            else Open();
        }
        UpdateOpenButton();
    }

    private void UpdateOpenButton()
    {
        bool visible = available && !manager.IsAnyPopupOpen;
        if (openButton.gameObject.activeSelf != visible)
            openButton.gameObject.SetActive(visible);
    }

    private void Open()
    {
        if (!available || IsOpen || manager.IsAnyPopupOpen) return;

        if (EventSystem.current != null)
            previousSelection = EventSystem.current.currentSelectedGameObject;

        panel.SetActive(true);
        manager.SetPopupOpen(PopupId, true, true);
        UpdateOpenButton();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    private void Resume()
    {
        if (!IsOpen) return;

        panel.SetActive(false);
        manager.SetPopupOpen(PopupId, false);
        UpdateOpenButton();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previousSelection);
        previousSelection = null;
    }

    private void Leave(string sceneName)
    {
        if (!IsOpen) return;

        panel.SetActive(false);
        RUNTRACKER.DiscardRun();
        manager.LoadScene(sceneName);
    }
}
