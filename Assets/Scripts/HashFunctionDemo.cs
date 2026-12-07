using System;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class HashFunctionDemo : MonoBehaviour
{
    private const int TotalSteps = 7;
    private const string MenuSceneName = "ScenaWyboruAlgorytmu";

    [Header("Views")]
    [SerializeField] private GameObject introPanel;
    [SerializeField] private GameObject variablesPanel;
    [SerializeField] private GameObject[] stepPanels;

    [Header("Intro")]
    [SerializeField] private TMP_InputField messageInput;
    [SerializeField] private TMP_InputField modifiedInput;
    [SerializeField] private Button beginButton;
    [SerializeField] private GameObject emptyMessageWarning;

    [Header("Navigation")]
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button restartButton;

    [Header("Dynamic outputs")]
    [SerializeField] private TMP_Text variablesMessage;
    [SerializeField] private TMP_Text variablesByteCount;
    [SerializeField] private TMP_Text variablesSha256;
    [SerializeField] private TMP_Text variablesMd5;
    [SerializeField] private TMP_Text variablesModified;
    [SerializeField] private TMP_Text step1Message;
    [SerializeField] private TMP_Text step3Message;
    [SerializeField] private TMP_Text step3Bytes;
    [SerializeField] private TMP_Text step3ByteCount;
    [SerializeField] private TMP_Text step4Message;
    [SerializeField] private TMP_Text step4Sha256;
    [SerializeField] private TMP_Text step5Md5;
    [SerializeField] private TMP_Text step5Sha256;
    [SerializeField] private TMP_Text step6OriginalMessage;
    [SerializeField] private TMP_Text step6OriginalHash;
    [SerializeField] private TMP_Text step6ModifiedMessage;
    [SerializeField] private TMP_Text step6ModifiedHash;
    [SerializeField] private TMP_Text step6DiffSummary;

    private string originalMessage = string.Empty;
    private string modifiedMessage = string.Empty;
    private byte[] messageBytes = Array.Empty<byte>();
    private string sha256Hex = string.Empty;
    private string md5Hex = string.Empty;
    private string modifiedSha256Hex = string.Empty;
    private int currentStep;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        if (!initialized)
        {
            Initialize();
        }
    }

    private void OnDestroy()
    {
        UnwireListeners();
    }

    private void Initialize()
    {
        if (initialized)
        {
            return;
        }

        ValidateReferences();
        WireListeners();
        if (emptyMessageWarning != null)
        {
            emptyMessageWarning.SetActive(false);
        }

        initialized = true;
        ShowIntro();
    }

    private void WireListeners()
    {
        beginButton.onClick.AddListener(BeginDemo);
        previousButton.onClick.AddListener(PreviousStep);
        nextButton.onClick.AddListener(NextStep);
        restartButton.onClick.AddListener(ShowIntro);
        backToMenuButton.onClick.AddListener(ReturnToMenu);
    }

    private void UnwireListeners()
    {
        if (beginButton != null) beginButton.onClick.RemoveListener(BeginDemo);
        if (previousButton != null) previousButton.onClick.RemoveListener(PreviousStep);
        if (nextButton != null) nextButton.onClick.RemoveListener(NextStep);
        if (restartButton != null) restartButton.onClick.RemoveListener(ShowIntro);
        if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(ReturnToMenu);
    }

    private void ValidateReferences()
    {
        StringBuilder missing = new StringBuilder();
        Require(introPanel, nameof(introPanel), missing);
        Require(variablesPanel, nameof(variablesPanel), missing);
        Require(stepPanels, nameof(stepPanels), missing);
        Require(messageInput, nameof(messageInput), missing);
        Require(modifiedInput, nameof(modifiedInput), missing);
        Require(beginButton, nameof(beginButton), missing);
        Require(backToMenuButton, nameof(backToMenuButton), missing);
        Require(previousButton, nameof(previousButton), missing);
        Require(nextButton, nameof(nextButton), missing);
        Require(restartButton, nameof(restartButton), missing);
        Require(variablesMessage, nameof(variablesMessage), missing);
        Require(variablesByteCount, nameof(variablesByteCount), missing);
        Require(variablesSha256, nameof(variablesSha256), missing);
        Require(variablesMd5, nameof(variablesMd5), missing);
        Require(variablesModified, nameof(variablesModified), missing);
        Require(step1Message, nameof(step1Message), missing);
        Require(step3Message, nameof(step3Message), missing);
        Require(step3Bytes, nameof(step3Bytes), missing);
        Require(step3ByteCount, nameof(step3ByteCount), missing);
        Require(step4Message, nameof(step4Message), missing);
        Require(step4Sha256, nameof(step4Sha256), missing);
        Require(step5Md5, nameof(step5Md5), missing);
        Require(step5Sha256, nameof(step5Sha256), missing);
        Require(step6OriginalMessage, nameof(step6OriginalMessage), missing);
        Require(step6OriginalHash, nameof(step6OriginalHash), missing);
        Require(step6ModifiedMessage, nameof(step6ModifiedMessage), missing);
        Require(step6ModifiedHash, nameof(step6ModifiedHash), missing);
        Require(step6DiffSummary, nameof(step6DiffSummary), missing);

        if (stepPanels == null || stepPanels.Length != TotalSteps)
        {
            missing.Append("stepPanels must contain exactly ").Append(TotalSteps).Append(" panels; ");
        }

        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"{nameof(HashFunctionDemo)} is missing references: {missing}");
        }
    }

    private void BeginDemo()
    {
        if (string.IsNullOrEmpty(messageInput.text))
        {
            if (emptyMessageWarning != null)
            {
                emptyMessageWarning.SetActive(true);
            }

            return;
        }

        if (emptyMessageWarning != null)
        {
            emptyMessageWarning.SetActive(false);
        }

        originalMessage = messageInput.text;
        modifiedMessage = string.IsNullOrEmpty(modifiedInput.text)
            ? FlipCaseFirstLetter(originalMessage)
            : modifiedInput.text;

        messageBytes = Encoding.UTF8.GetBytes(originalMessage);
        sha256Hex = ComputeSha256(originalMessage);
        md5Hex = ComputeMd5(originalMessage);
        modifiedSha256Hex = ComputeSha256(modifiedMessage);

        FillDynamicOutputs();
        currentStep = 1;
        ShowStep();
    }

    private void FillDynamicOutputs()
    {
        string safeMessage = EscapeRichText(originalMessage);
        string safeModified = EscapeRichText(modifiedMessage);
        string bytes = FormatByteList(messageBytes);
        string shaGrouped = FormatHexGrouped(sha256Hex);
        string md5Grouped = FormatHexGrouped(md5Hex);
        string modifiedShaGrouped = FormatHexGrouped(modifiedSha256Hex);

        variablesMessage.text = Truncate(safeMessage, 40);
        variablesByteCount.text = messageBytes.Length.ToString();
        variablesSha256.text = Truncate(sha256Hex, 18) + "…";
        variablesMd5.text = Truncate(md5Hex, 18) + "…";
        variablesModified.text = Truncate(safeModified, 40);

        step1Message.text = safeMessage;
        step3Message.text = safeMessage;
        step3Bytes.text = "[" + bytes + "]";
        step3ByteCount.text = messageBytes.Length.ToString();
        step4Message.text = safeMessage;
        step4Sha256.text = shaGrouped;
        step5Md5.text = md5Grouped;
        step5Sha256.text = shaGrouped;
        step6OriginalMessage.text = safeMessage;
        step6OriginalHash.text = shaGrouped;
        step6ModifiedMessage.text = safeModified;
        step6ModifiedHash.text = modifiedShaGrouped;

        int differing = CountDifferingHexChars(sha256Hex, modifiedSha256Hex);
        int percent = sha256Hex.Length == 0 ? 0 : Mathf.RoundToInt(100f * differing / sha256Hex.Length);
        step6DiffSummary.text = differing + " / " + sha256Hex.Length + " (~" + percent + "%)";
    }

    private void ShowIntro()
    {
        currentStep = 0;
        introPanel.SetActive(true);
        variablesPanel.SetActive(false);
        for (int i = 0; i < stepPanels.Length; i++)
        {
            stepPanels[i].SetActive(false);
        }

        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        restartButton.gameObject.SetActive(false);
    }

    private void ShowStep()
    {
        introPanel.SetActive(false);
        variablesPanel.SetActive(true);
        for (int i = 0; i < stepPanels.Length; i++)
        {
            stepPanels[i].SetActive(i == currentStep - 1);
        }

        previousButton.gameObject.SetActive(true);
        bool isLast = currentStep >= TotalSteps;
        nextButton.gameObject.SetActive(!isLast);
        restartButton.gameObject.SetActive(isLast);
    }

    private void NextStep()
    {
        if (currentStep >= TotalSteps)
        {
            ShowIntro();
            return;
        }

        currentStep++;
        ShowStep();
    }

    private void PreviousStep()
    {
        if (currentStep <= 1)
        {
            ShowIntro();
            return;
        }

        currentStep--;
        ShowStep();
    }

    private static void ReturnToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MenuSceneName))
        {
            Debug.LogError($"Scene '{MenuSceneName}' is not included in the build settings.");
            return;
        }

        SceneManager.LoadScene(MenuSceneName);
    }

    private static string ComputeSha256(string text)
    {
        using (SHA256 sha = SHA256.Create())
        {
            return ToHex(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
    }

    private static string ComputeMd5(string text)
    {
        using (MD5 md5 = MD5.Create())
        {
            return ToHex(md5.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
    }

    private static string ToHex(byte[] bytes)
    {
        StringBuilder output = new StringBuilder(bytes.Length * 2);
        for (int i = 0; i < bytes.Length; i++)
        {
            output.Append(bytes[i].ToString("x2"));
        }

        return output.ToString();
    }

    private static string FormatHexGrouped(string hex)
    {
        if (string.IsNullOrEmpty(hex))
        {
            return string.Empty;
        }

        StringBuilder output = new StringBuilder(hex.Length + hex.Length / 8);
        for (int i = 0; i < hex.Length; i++)
        {
            if (i > 0 && i % 8 == 0)
            {
                output.Append(i % 32 == 0 ? '\n' : ' ');
            }

            output.Append(hex[i]);
        }

        return output.ToString();
    }

    private static int CountDifferingHexChars(string left, string right)
    {
        int length = Math.Min(left.Length, right.Length);
        int diff = Math.Abs(left.Length - right.Length);
        for (int i = 0; i < length; i++)
        {
            if (left[i] != right[i])
            {
                diff++;
            }
        }

        return diff;
    }

    private static string FlipCaseFirstLetter(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "x";
        }

        char first = text[0];
        char flipped = char.IsUpper(first) ? char.ToLowerInvariant(first) : char.ToUpperInvariant(first);
        return flipped + text.Substring(1);
    }

    private static string FormatByteList(byte[] values)
    {
        StringBuilder output = new StringBuilder();
        for (int i = 0; i < values.Length; i++)
        {
            if (i > 0)
            {
                output.Append(' ');
            }

            output.Append(values[i]);
        }

        return output.ToString();
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value ?? string.Empty;
        }

        return value.Substring(0, maxLength);
    }

    private static string EscapeRichText(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static void Require(UnityEngine.Object value, string name, StringBuilder missing)
    {
        if (value == null)
        {
            missing.Append(name).Append("; ");
        }
    }

    private static void Require(UnityEngine.Object[] value, string name, StringBuilder missing)
    {
        if (value == null)
        {
            missing.Append(name).Append("; ");
        }
    }
}
