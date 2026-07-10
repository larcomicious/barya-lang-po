using UnityEngine;
using TMPro;

public class ClickTest : MonoBehaviour
{
    [SerializeField] private TMP_Text buttonText;
    private int clickCount = 0;

    public void OnButtonClicked()
    {
        clickCount++;
        buttonText.text = "Clicked " + clickCount + " times";
    }
}
