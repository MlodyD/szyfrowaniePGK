using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runs the scene-authored Diffie-Hellman walkthrough and fills its result labels.
/// </summary>
public sealed class DiffieHellmanDemo : MonoBehaviour
{
    private const int Prime = 23;
    private const int Generator = 5;
    private const int AlicePrivate = 6;
    private const int BobPrivate = 15;
    private const int TotalSteps = 7;
    private const string MenuSceneName = "ScenaWyboruAlgorytmu";

    private const string PublicColor = "#8AB4F8";
    private const string PrivateColor = "#F48FB1";
    private const string DerivedColor = "#62D6C8";
    private const string SecretColor = "#98E6A5";

    [Header("Scene panels")]
    [SerializeField] private GameObject introPanel;
    [SerializeField] private GameObject variablesPanel;
    [SerializeField] private GameObject[] stepPanels;

    [Header("Navigation")]
    [SerializeField] private Button beginButton;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private TMP_Text nextButtonLabel;
    [SerializeField] private string nextStepLabel = "Następny krok";
    [SerializeField] private string restartLabel = "Od początku";

    [Header("Persistent variable values")]
    [SerializeField] private TMP_Text valueP;
    [SerializeField] private TMP_Text valueG;
    [SerializeField] private TMP_Text valueA;
    [SerializeField] private TMP_Text valueB;
    [SerializeField] private TMP_Text valueAlicePublic;
    [SerializeField] private TMP_Text valueBobPublic;
    [SerializeField] private TMP_Text valueAliceSecret;
    [SerializeField] private TMP_Text valueBobSecret;

    [Header("Step results")]
    [SerializeField] private TMP_Text alicePublicResult;
    [SerializeField] private TMP_Text bobPublicResult;
    [SerializeField] private TMP_Text aliceSharedResult;
    [SerializeField] private TMP_Text bobSharedResult;
    [SerializeField] private TMP_Text finalResult;

    private int currentStep;
    private int alicePublic;
    private int bobPublic;
    private int aliceShared;
    private int bobShared;
    private bool alicePublicReady;
    private bool bobPublicReady;
    private bool aliceSharedReady;
    private bool bobSharedReady;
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
        beginButton.onClick.AddListener(BeginWalkthrough);
        previousButton.onClick.AddListener(PreviousStep);
        nextButton.onClick.AddListener(NextStep);
        backToMenuButton.onClick.AddListener(ReturnToMenu);
        initialized = true;
        ShowIntro();
    }

    private void UnwireListeners()
    {
        if (beginButton != null) beginButton.onClick.RemoveListener(BeginWalkthrough);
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
        Require(beginButton, nameof(beginButton), missing);
        Require(previousButton, nameof(previousButton), missing);
        Require(nextButton, nameof(nextButton), missing);
        Require(backToMenuButton, nameof(backToMenuButton), missing);
        Require(nextButtonLabel, nameof(nextButtonLabel), missing);
        Require(valueP, nameof(valueP), missing);
        Require(valueG, nameof(valueG), missing);
        Require(valueA, nameof(valueA), missing);
        Require(valueB, nameof(valueB), missing);
        Require(valueAlicePublic, nameof(valueAlicePublic), missing);
        Require(valueBobPublic, nameof(valueBobPublic), missing);
        Require(valueAliceSecret, nameof(valueAliceSecret), missing);
        Require(valueBobSecret, nameof(valueBobSecret), missing);
        Require(alicePublicResult, nameof(alicePublicResult), missing);
        Require(bobPublicResult, nameof(bobPublicResult), missing);
        Require(aliceSharedResult, nameof(aliceSharedResult), missing);
        Require(bobSharedResult, nameof(bobSharedResult), missing);
        Require(finalResult, nameof(finalResult), missing);
        Require(nextStepLabel, nameof(nextStepLabel), missing);
        Require(restartLabel, nameof(restartLabel), missing);

        if (stepPanels == null || stepPanels.Length != TotalSteps)
        {
            missing.Append("stepPanels must contain exactly ").Append(TotalSteps).Append(" panels; ");
        }

        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"{nameof(DiffieHellmanDemo)} is missing scene references: {missing}");
        }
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
        if (string.IsNullOrWhiteSpace(value))
        {
            missing.Append(name).Append("; ");
        }
    }

    private void BeginWalkthrough()
    {
        ResetResults();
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

        CalculateStepResult(currentStep);
        UpdatePersistentVariables();
        previousButton.gameObject.SetActive(true);
        nextButton.gameObject.SetActive(true);
        nextButtonLabel.text = currentStep == TotalSteps ? restartLabel : nextStepLabel;
    }

    private void CalculateStepResult(int step)
    {
        switch (step)
        {
            case 2:
                alicePublic = ModPow(Generator, AlicePrivate, Prime);
                alicePublicReady = true;
                alicePublicResult.text = $"{Power(Generator, AlicePrivate, PublicColor, PrivateColor)} mod "
                    + $"{Variable(Prime.ToString(), PublicColor)} = {Variable(alicePublic.ToString(), DerivedColor)}";
                break;
            case 3:
                bobPublic = ModPow(Generator, BobPrivate, Prime);
                bobPublicReady = true;
                bobPublicResult.text = $"{Power(Generator, BobPrivate, PublicColor, PrivateColor)} mod "
                    + $"{Variable(Prime.ToString(), PublicColor)} = {Variable(bobPublic.ToString(), DerivedColor)}";
                break;
            case 5:
                EnsurePrerequisite(alicePublicReady && bobPublicReady, "Public values must be calculated before the shared secret.");
                aliceShared = ModPow(bobPublic, AlicePrivate, Prime);
                aliceSharedReady = true;
                aliceSharedResult.text = $"{Power(bobPublic, AlicePrivate, PublicColor, PrivateColor)} mod "
                    + $"{Variable(Prime.ToString(), PublicColor)} = {Variable(aliceShared.ToString(), SecretColor)}";
                break;
            case 6:
                EnsurePrerequisite(alicePublicReady && bobPublicReady, "Public values must be calculated before the shared secret.");
                bobShared = ModPow(alicePublic, BobPrivate, Prime);
                bobSharedReady = true;
                bobSharedResult.text = $"{Power(alicePublic, BobPrivate, PublicColor, PrivateColor)} mod "
                    + $"{Variable(Prime.ToString(), PublicColor)} = {Variable(bobShared.ToString(), SecretColor)}";
                break;
            case 7:
                EnsurePrerequisite(aliceSharedReady && bobSharedReady, "Both participants must calculate their shared secret first.");
                if (aliceShared != bobShared)
                {
                    throw new InvalidOperationException("Diffie–Hellman participants computed different shared secrets.");
                }

                finalResult.text = $"{Variable("K Alice", SecretColor)} = {Variable(aliceShared.ToString(), SecretColor)}"
                    + $"   {Variable("K Bob", SecretColor)} = {Variable(bobShared.ToString(), SecretColor)}\n\n"
                    + $"Wspólny sekret: {Variable(aliceShared.ToString(), SecretColor)}";
                break;
        }
    }

    private void UpdatePersistentVariables()
    {
        valueP.text = Variable(Prime.ToString(), PublicColor);
        valueG.text = Variable(Generator.ToString(), PublicColor);
        valueA.text = Variable(AlicePrivate.ToString(), PrivateColor);
        valueB.text = Variable(BobPrivate.ToString(), PrivateColor);
        valueAlicePublic.text = alicePublicReady ? Variable(alicePublic.ToString(), DerivedColor) : "—";
        valueBobPublic.text = bobPublicReady ? Variable(bobPublic.ToString(), DerivedColor) : "—";
        valueAliceSecret.text = aliceSharedReady ? Variable(aliceShared.ToString(), SecretColor) : "—";
        valueBobSecret.text = bobSharedReady ? Variable(bobShared.ToString(), SecretColor) : "—";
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

    private void ResetResults()
    {
        alicePublic = 0;
        bobPublic = 0;
        aliceShared = 0;
        bobShared = 0;
        alicePublicReady = false;
        bobPublicReady = false;
        aliceSharedReady = false;
        bobSharedReady = false;
        alicePublicResult.text = "—";
        bobPublicResult.text = "—";
        aliceSharedResult.text = "—";
        bobSharedResult.text = "—";
        finalResult.text = "—";
    }

    private static void EnsurePrerequisite(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static int ModPow(int value, int exponent, int modulus)
    {
        long result = 1;
        long baseValue = value % modulus;
        int remaining = exponent;
        while (remaining > 0)
        {
            if ((remaining & 1) == 1)
            {
                result = result * baseValue % modulus;
            }

            baseValue = baseValue * baseValue % modulus;
            remaining >>= 1;
        }

        return (int)result;
    }

    private static string Variable(string value, string color)
    {
        return $"<color={color}><b>{value}</b></color>";
    }

    private static string Power(int value, int exponent, string valueColor, string exponentColor)
    {
        return $"{Variable(value.ToString(), valueColor)}<sup>{Variable(exponent.ToString(), exponentColor)}</sup>";
    }

    private void ReturnToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MenuSceneName))
        {
            Debug.LogError($"Scene '{MenuSceneName}' is not included in the build settings.", this);
            return;
        }

        SceneManager.LoadScene(MenuSceneName);
    }
}
