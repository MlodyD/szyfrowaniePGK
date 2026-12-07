using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BigInteger = System.Numerics.BigInteger;

/// <summary>
/// RSA walkthrough. All static instructional text lives in the scene (see AsymmetricSceneBuilder);
/// this component only toggles panels and fills message-dependent values.
/// </summary>
public sealed class AsymmetricEncryptionDemo : MonoBehaviour
{
    private const int TotalSteps = 9;
    private const int EncryptionStep = 7;
    private const int DecryptionStep = 8;
    private const string MenuSceneName = "ScenaWyboruAlgorytmu";

    // Fixed, tiny RSA parameters (learning only). Steps 1-5 describe them statically in the scene.
    private const int RsaPrimeP = 61;
    private const int RsaPrimeQ = 53;
    private const int RsaPublicExponent = 17;
    private const int RsaPrivateExponent = 2753;
    private const int RsaModulus = RsaPrimeP * RsaPrimeQ;                   // 3233
    private const int RsaTotient = (RsaPrimeP - 1) * (RsaPrimeQ - 1);        // 3120

    private const string DerivedColor = "#62D6C8";
    private const string PublicColor = "#8AB4F8";
    private const string PrivateColor = "#F48FB1";
    private const string MessageColor = "#FFD166";
    private const string SecretColor = "#98E6A5";

    [Header("Views")]
    [SerializeField] private GameObject introPanel;
    [SerializeField] private GameObject variablesPanel;
    [SerializeField] private GameObject[] stepPanels;

    [Header("Intro")]
    [SerializeField] private TMP_InputField messageInput;
    [SerializeField] private Button beginButton;
    [SerializeField] private GameObject emptyMessageWarning;

    [Header("Navigation")]
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonLabel;

    [Header("Button labels (set in scene)")]
    [SerializeField] private string nextStepLabel;
    [SerializeField] private string restartLabel;
    [SerializeField] private string encryptByteLabelFormat;
    [SerializeField] private string decryptByteLabelFormat;

    [Header("Dynamic outputs - variables")]
    [SerializeField] private TMP_Text variablesM;
    [SerializeField] private TMP_Text variablesC;
    [SerializeField] private TMP_Text variablesMPrime;

    [Header("Dynamic outputs - steps")]
    [SerializeField] private TMP_Text step6Message;
    [SerializeField] private TMP_Text step6Utf8Mapping;
    [SerializeField] private TMP_Text step6Bytes;
    [SerializeField] private TMP_Text step7EncryptionDetails;
    [SerializeField] private TMP_Text step8DecryptionDetails;
    [SerializeField] private TMP_Text step9CipherList;
    [SerializeField] private TMP_Text step9RecoveredMessage;

    private string originalMessage = string.Empty;
    private byte[] plainBytes = Array.Empty<byte>();
    private int[] cipherBytes = Array.Empty<int>();
    private byte[] recoveredBytes = Array.Empty<byte>();
    private int encryptedByteCount;
    private int decryptedByteCount;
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
        long exponentProduct = RsaPublicExponent;
        exponentProduct *= RsaPrivateExponent;
        if (exponentProduct % RsaTotient != 1)
        {
            Debug.LogError("RSA constants are inconsistent: e * d must be 1 modulo phi(n).", this);
        }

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
        backToMenuButton.onClick.AddListener(ReturnToMenu);
    }

    private void UnwireListeners()
    {
        if (beginButton != null) beginButton.onClick.RemoveListener(BeginDemo);
        if (previousButton != null) previousButton.onClick.RemoveListener(PreviousStep);
        if (nextButton != null) nextButton.onClick.RemoveListener(NextStep);
        if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(ReturnToMenu);
    }

    private void ValidateReferences()
    {
        StringBuilder missing = new StringBuilder();
        Require(introPanel, nameof(introPanel), missing);
        Require(variablesPanel, nameof(variablesPanel), missing);
        Require(stepPanels, nameof(stepPanels), missing);
        Require(messageInput, nameof(messageInput), missing);
        Require(beginButton, nameof(beginButton), missing);
        Require(backToMenuButton, nameof(backToMenuButton), missing);
        Require(previousButton, nameof(previousButton), missing);
        Require(nextButton, nameof(nextButton), missing);
        Require(nextButtonLabel, nameof(nextButtonLabel), missing);
        Require(variablesM, nameof(variablesM), missing);
        Require(variablesC, nameof(variablesC), missing);
        Require(variablesMPrime, nameof(variablesMPrime), missing);
        Require(step6Message, nameof(step6Message), missing);
        Require(step6Utf8Mapping, nameof(step6Utf8Mapping), missing);
        Require(step6Bytes, nameof(step6Bytes), missing);
        Require(step7EncryptionDetails, nameof(step7EncryptionDetails), missing);
        Require(step8DecryptionDetails, nameof(step8DecryptionDetails), missing);
        Require(step9CipherList, nameof(step9CipherList), missing);
        Require(step9RecoveredMessage, nameof(step9RecoveredMessage), missing);
        Require(nextStepLabel, nameof(nextStepLabel), missing);
        Require(restartLabel, nameof(restartLabel), missing);
        Require(encryptByteLabelFormat, nameof(encryptByteLabelFormat), missing);
        Require(decryptByteLabelFormat, nameof(decryptByteLabelFormat), missing);

        if (stepPanels == null || stepPanels.Length != TotalSteps)
        {
            missing.Append("stepPanels must contain exactly ").Append(TotalSteps).Append(" panels; ");
        }

        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"{nameof(AsymmetricEncryptionDemo)} is missing references: {missing}");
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
        plainBytes = Encoding.UTF8.GetBytes(originalMessage);
        cipherBytes = new int[plainBytes.Length];
        recoveredBytes = new byte[plainBytes.Length];
        encryptedByteCount = 0;
        decryptedByteCount = 0;

        FillMessageOutputs();
        currentStep = 1;
        ShowStep();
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
        nextButton.gameObject.SetActive(true);

        if (currentStep == EncryptionStep)
        {
            step7EncryptionDetails.text = BuildEncryptionDetails();
        }
        else if (currentStep == DecryptionStep)
        {
            step8DecryptionDetails.text = BuildDecryptionDetails();
        }
        else if (currentStep == TotalSteps)
        {
            step9CipherList.text = "[" + FormatIntList(cipherBytes) + "]";
            step9RecoveredMessage.text = ColorValue(EscapeRichText(Encoding.UTF8.GetString(recoveredBytes)), SecretColor);
        }

        UpdateVariables();
        nextButtonLabel.text = GetNextButtonLabel();
    }

    private string GetNextButtonLabel()
    {
        if (currentStep == EncryptionStep && encryptedByteCount < plainBytes.Length)
        {
            return string.Format(CultureInfo.InvariantCulture, encryptByteLabelFormat, encryptedByteCount + 1);
        }

        if (currentStep == DecryptionStep && decryptedByteCount < cipherBytes.Length)
        {
            return string.Format(CultureInfo.InvariantCulture, decryptByteLabelFormat, decryptedByteCount + 1);
        }

        return currentStep >= TotalSteps ? restartLabel : nextStepLabel;
    }

    private void NextStep()
    {
        if (currentStep == EncryptionStep && encryptedByteCount < plainBytes.Length)
        {
            int index = encryptedByteCount;
            cipherBytes[index] = (int)BigInteger.ModPow(plainBytes[index], RsaPublicExponent, RsaModulus);
            encryptedByteCount++;
            ShowStep();
            return;
        }

        if (currentStep == DecryptionStep && decryptedByteCount < cipherBytes.Length)
        {
            int index = decryptedByteCount;
            recoveredBytes[index] = (byte)BigInteger.ModPow(cipherBytes[index], RsaPrivateExponent, RsaModulus);
            decryptedByteCount++;
            ShowStep();
            return;
        }

        if (currentStep >= TotalSteps)
        {
            ShowIntro();
            return;
        }

        currentStep++;
        if (currentStep == EncryptionStep)
        {
            encryptedByteCount = 0;
        }
        else if (currentStep == DecryptionStep)
        {
            decryptedByteCount = 0;
        }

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

    // ---- Message-dependent output (numbers and notation only; instructional text is in the scene) ----

    private void FillMessageOutputs()
    {
        step6Message.text = ColorValue(EscapeRichText(originalMessage), MessageColor);
        step6Utf8Mapping.text = FormatUtf8Mapping(originalMessage);
        step6Bytes.text = ColorValue("[" + FormatByteList(plainBytes) + "]", MessageColor);
    }

    private string BuildEncryptionDetails()
    {
        if (encryptedByteCount == 0)
        {
            return $"{ColorValue("m[1]", MessageColor)} = {ColorValue(plainBytes[0].ToString(), MessageColor)}\n"
                + $"{ColorValue("c[1]", DerivedColor)} = {ColorPower("m[1]", "e", MessageColor, PublicColor)}"
                + $" mod {ColorValue("n", DerivedColor)} = ?";
        }

        int index = encryptedByteCount - 1;
        string number = (index + 1).ToString();
        return $"[{number} / {plainBytes.Length}]\n"
            + $"{ColorValue($"m[{number}]", MessageColor)} = {ColorValue(plainBytes[index].ToString(), MessageColor)}\n"
            + $"{ColorValue($"c[{number}]", DerivedColor)} = "
            + $"{ColorPower($"m[{number}]", "e", MessageColor, PublicColor)} mod {ColorValue("n", DerivedColor)} = "
            + $"{ColorPower(plainBytes[index].ToString(), RsaPublicExponent.ToString(), MessageColor, PublicColor)}"
            + $" mod {ColorValue(RsaModulus.ToString(), DerivedColor)}"
            + $" = {ColorValue(cipherBytes[index].ToString(), DerivedColor)}\n\n"
            + $"{ColorValue("c", DerivedColor)} = "
            + ColorValue("[" + FormatIntList(cipherBytes, encryptedByteCount) + "]", DerivedColor);
    }

    private string BuildDecryptionDetails()
    {
        if (decryptedByteCount == 0)
        {
            return $"{ColorValue("c[1]", DerivedColor)} = {ColorValue(cipherBytes[0].ToString(), DerivedColor)}\n"
                + $"{ColorValue("m'[1]", SecretColor)} = {ColorPower("c[1]", "d", DerivedColor, PrivateColor)}"
                + $" mod {ColorValue("n", DerivedColor)} = ?";
        }

        int index = decryptedByteCount - 1;
        string number = (index + 1).ToString();
        return $"[{number} / {cipherBytes.Length}]\n"
            + $"{ColorValue($"c[{number}]", DerivedColor)} = {ColorValue(cipherBytes[index].ToString(), DerivedColor)}\n"
            + $"{ColorValue($"m'[{number}]", SecretColor)} = "
            + $"{ColorPower($"c[{number}]", "d", DerivedColor, PrivateColor)} mod {ColorValue("n", DerivedColor)} = "
            + $"{ColorPower(cipherBytes[index].ToString(), RsaPrivateExponent.ToString(), DerivedColor, PrivateColor)}"
            + $" mod {ColorValue(RsaModulus.ToString(), DerivedColor)}"
            + $" = {ColorValue(recoveredBytes[index].ToString(), SecretColor)}\n\n"
            + $"{ColorValue("m'", SecretColor)} = "
            + ColorValue("[" + FormatByteList(recoveredBytes, decryptedByteCount) + "]", SecretColor);
    }

    private void UpdateVariables()
    {
        int index = GetCurrentByteIndex();
        string number = (index + 1).ToString();

        string sourceCharacter = GetCharacterForByteIndex(originalMessage, index);
        variablesM.text = $"{ColorValue($"m[{number}]", MessageColor)} = "
            + $"{ColorValue(plainBytes[index].ToString(), MessageColor)}  ({ColorValue(EscapeRichText(sourceCharacter), MessageColor)})";

        bool cipherKnown = currentStep >= EncryptionStep && index < encryptedByteCount;
        variablesC.text = $"{ColorValue($"c[{number}]", DerivedColor)} = "
            + ColorValue(cipherKnown ? cipherBytes[index].ToString() : "—", DerivedColor);

        bool recoveredKnown = currentStep >= DecryptionStep && index < decryptedByteCount;
        variablesMPrime.text = $"{ColorValue($"m'[{number}]", SecretColor)} = "
            + ColorValue(recoveredKnown ? recoveredBytes[index].ToString() : "—", SecretColor);
    }

    private int GetCurrentByteIndex()
    {
        if (plainBytes.Length == 0)
        {
            return 0;
        }

        int count = currentStep >= DecryptionStep ? decryptedByteCount : encryptedByteCount;
        return Mathf.Clamp(count > 0 ? count - 1 : 0, 0, plainBytes.Length - 1);
    }

    // ---- Formatting helpers ----

    private static string ColorValue(string value, string color)
    {
        return $"<color={color}><b>{value}</b></color>";
    }

    private static string ColorPower(string baseValue, string exponent, string baseColor, string exponentColor)
    {
        return $"{ColorValue(baseValue, baseColor)}<sup>{ColorValue(exponent, exponentColor)}</sup>";
    }

    private static string FormatUtf8Mapping(string text)
    {
        StringBuilder mapping = new StringBuilder();
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            string character = elements.GetTextElement();
            if (mapping.Length > 0)
            {
                mapping.Append("  ·  ");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(character);
            mapping.Append(ColorValue($"[{EscapeRichText(character)}]", MessageColor));
            mapping.Append(" → ");
            mapping.Append(ColorValue($"[{FormatByteList(bytes)}]", MessageColor));
        }

        return mapping.ToString();
    }

    private static string GetCharacterForByteIndex(string text, int byteIndex)
    {
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        int currentByteIndex = 0;
        while (elements.MoveNext())
        {
            string character = elements.GetTextElement();
            int characterByteCount = Encoding.UTF8.GetByteCount(character);
            if (byteIndex < currentByteIndex + characterByteCount)
            {
                return character;
            }

            currentByteIndex += characterByteCount;
        }

        return "—";
    }

    private static string FormatByteList(byte[] values, int count = -1)
    {
        StringBuilder output = new StringBuilder();
        int length = count < 0 ? values.Length : count;
        for (int i = 0; i < length; i++)
        {
            if (i > 0)
            {
                output.Append(' ');
            }

            output.Append(values[i]);
        }

        return output.ToString();
    }

    private static string FormatIntList(int[] values, int count = -1)
    {
        StringBuilder output = new StringBuilder();
        int length = count < 0 ? values.Length : count;
        for (int i = 0; i < length; i++)
        {
            if (i > 0)
            {
                output.Append(' ');
            }

            output.Append(values[i]);
        }

        return output.ToString();
    }

    private static string EscapeRichText(string value)
    {
        return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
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

    private static void Require(string value, string name, StringBuilder missing)
    {
        if (string.IsNullOrEmpty(value))
        {
            missing.Append(name).Append("; ");
        }
    }
}
