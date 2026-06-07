using TMPro;
using UnityEngine;

public class ConnectingUI : MonoBehaviour
{
    public static ConnectingUI Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI connectingText;
    [SerializeField] private float textChangeIntervalMax = 0.2f;

    private string[] connectingTexts = new string[] { "CONNECTING", "CONNECTING.", "CONNECTING..", "CONNECTING..." };

    private int currentTextIndex = 0;
    private float textChangeTimer = 0f;

    private void Awake()
    {
        Instance = this;
    }

    private void FixedUpdate()
    {
        textChangeTimer += Time.fixedDeltaTime;

        if (textChangeTimer > textChangeIntervalMax)
        {
            textChangeTimer = 0f;
            currentTextIndex = (currentTextIndex + 1) % connectingTexts.Length;
            connectingText.text = connectingTexts[currentTextIndex];
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
