// EmailTest.cs (可選，用於測試)
using UnityEngine;
using UnityEngine.UI;

public class EmailTest : MonoBehaviour
{
    public EmailController emailManager;
    public Button testButton;

    void Start()
    {
        if (testButton != null)
        {
            testButton.onClick.AddListener(TestAPI);
        }
    }

    void TestAPI()
    {
        if (emailManager != null)
        {
            emailManager.TestConnection();
        }
    }
}