using UnityEngine;
using UnityEngine.UI;

public class GAMETITLE : MonoBehaviour
{
    public Button continueButton;

public Button continueButton2;
    public void OnNewGame()
    {
        UIManager.Instance.LoadScene("GARDEN");
    }

    public void OnContinue()
    {
        // TODO: 세이브 데이터 구현 후 작성
    }
}