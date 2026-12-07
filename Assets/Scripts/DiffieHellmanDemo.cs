using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Diffie-Hellman walkthrough. All static instructional copy (titles, descriptions, labels, placeholders)
/// lives in the scene; this script only toggles panels, runs the crypto and fills Dynamic* labels with VALUES.
/// </summary>
public sealed class DiffieHellmanDemo : MonoBehaviour
{
    private const string MenuSceneName = "ScenaWyboruAlgorytmu";
    private const int DefaultPrime = 23;
    private const int DefaultGenerator = 5;

    [Header("Panels")]
    [SerializeField] private GameObject step0Panel;
    [SerializeField] private GameObject step1Panel;
    [SerializeField] private GameObject step2Panel;
    [SerializeField] private GameObject step3Panel;
    [SerializeField] private GameObject step4Panel;
    [SerializeField] private GameObject step5Panel;

    [Header("Buttons")]
    [SerializeField] private Button beginButton;
    [SerializeField] private Button applyParamsButton;
    [SerializeField] private Button step1NextButton;
    [SerializeField] private Button generateAliceButton;
    [SerializeField] private Button step2NextButton;
    [SerializeField] private Button generateBobButton;
    [SerializeField] private Button step3NextButton;
    [SerializeField] private Button exchangeButton;
    [SerializeField] private Button step4NextButton;
    [SerializeField] private Button computeSharedButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button backToMenuButton;

    [Header("Inputs")]
    [SerializeField] private TMP_InputField primeInput;
    [SerializeField] private TMP_InputField generatorInput;
    [SerializeField] private TMP_InputField alicePrivateInput;
    [SerializeField] private TMP_InputField bobPrivateInput;

    [Header("Dynamic outputs (values only)")]
    [SerializeField] private TMP_Text paramsOutput;
    [SerializeField] private TMP_Text alicePublicOutput;
    [SerializeField] private TMP_Text bobPublicOutput;
    [SerializeField] private TMP_Text channelParamsOutput;
    [SerializeField] private TMP_Text channelAliceToBobOutput;
    [SerializeField] private TMP_Text channelBobToAliceOutput;
    [SerializeField] private TMP_Text sharedAliceOutput;
    [SerializeField] private TMP_Text sharedBobOutput;
    [SerializeField] private TMP_Text sharedResultOutput;

    [Header("Error labels (hidden when empty)")]
    [SerializeField] private TMP_Text paramsError;
    [SerializeField] private TMP_Text aliceError;
    [SerializeField] private TMP_Text bobError;
    [SerializeField] private TMP_Text channelError;
    [SerializeField] private TMP_Text sharedError;

    [Header("Text templates (editable in Inspector)")]
    [SerializeField] private string emptyPlaceholder = "—";
    [SerializeField] private string errorPrimeInvalid = "Podaj liczbę pierwszą p ≥ 3 (dla demonstracji np. 23).";
    [SerializeField] private string errorPrimeNotPrime = "p = {0} nie jest liczbą pierwszą.";
    [SerializeField] private string errorGeneratorRange = "Podaj generator g z zakresu 2 … {0}.";
    [SerializeField] private string errorPrivateKeyFormat = "Wpisz liczbę całkowitą z zakresu 2 … {0}, albo zostaw puste pole, aby wylosować.";
    [SerializeField] private string errorPrivateKeyRange = "Sekret musi być z zakresu 2 … {0}.";
    [SerializeField] private string errorKeysMissing = "Najpierw wygeneruj klucze Alice i Boba.";
    [SerializeField] private string errorExchangeMissing = "Najpierw wykonaj wymianę wartości publicznych.";
    [SerializeField] private string errorSecretsMismatch = "Sekrety się nie zgadzają — sprawdź parametry.";

    private int prime = DefaultPrime;
    private int generator = DefaultGenerator;
    private int alicePrivate;
    private int bobPrivate;
    private int alicePublic;
    private int bobPublic;
    private int aliceShared;
    private int bobShared;
    private bool hasAliceKeys;
    private bool hasBobKeys;
    private bool hasExchanged;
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

    private void Initialize()
    {
        if (initialized)
        {
            return;
        }

        ValidateReferences();
        WireListeners();
        initialized = true;
        ResetWorkflow();
    }

    private void OnDestroy()
    {
        UnwireListeners();
    }

    private void WireListeners()
    {
        beginButton.onClick.AddListener(ShowParamsStep);
        applyParamsButton.onClick.AddListener(ApplyPublicParameters);
        step1NextButton.onClick.AddListener(ShowAliceStep);
        generateAliceButton.onClick.AddListener(GenerateAliceKeys);
        step2NextButton.onClick.AddListener(ShowBobStep);
        generateBobButton.onClick.AddListener(GenerateBobKeys);
        step3NextButton.onClick.AddListener(ShowExchangeStep);
        exchangeButton.onClick.AddListener(PerformExchange);
        step4NextButton.onClick.AddListener(ShowSharedStep);
        computeSharedButton.onClick.AddListener(ComputeSharedSecrets);
        restartButton.onClick.AddListener(ResetWorkflow);
        backToMenuButton.onClick.AddListener(ReturnToMenu);
    }

    private void UnwireListeners()
    {
        if (beginButton != null) beginButton.onClick.RemoveListener(ShowParamsStep);
        if (applyParamsButton != null) applyParamsButton.onClick.RemoveListener(ApplyPublicParameters);
        if (step1NextButton != null) step1NextButton.onClick.RemoveListener(ShowAliceStep);
        if (generateAliceButton != null) generateAliceButton.onClick.RemoveListener(GenerateAliceKeys);
        if (step2NextButton != null) step2NextButton.onClick.RemoveListener(ShowBobStep);
        if (generateBobButton != null) generateBobButton.onClick.RemoveListener(GenerateBobKeys);
        if (step3NextButton != null) step3NextButton.onClick.RemoveListener(ShowExchangeStep);
        if (exchangeButton != null) exchangeButton.onClick.RemoveListener(PerformExchange);
        if (step4NextButton != null) step4NextButton.onClick.RemoveListener(ShowSharedStep);
        if (computeSharedButton != null) computeSharedButton.onClick.RemoveListener(ComputeSharedSecrets);
        if (restartButton != null) restartButton.onClick.RemoveListener(ResetWorkflow);
        if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(ReturnToMenu);
    }

    private void ValidateReferences()
    {
        StringBuilder missing = new StringBuilder();
        RequireReference(step0Panel, nameof(step0Panel), missing);
        RequireReference(step1Panel, nameof(step1Panel), missing);
        RequireReference(step2Panel, nameof(step2Panel), missing);
        RequireReference(step3Panel, nameof(step3Panel), missing);
        RequireReference(step4Panel, nameof(step4Panel), missing);
        RequireReference(step5Panel, nameof(step5Panel), missing);
        RequireReference(beginButton, nameof(beginButton), missing);
        RequireReference(applyParamsButton, nameof(applyParamsButton), missing);
        RequireReference(step1NextButton, nameof(step1NextButton), missing);
        RequireReference(generateAliceButton, nameof(generateAliceButton), missing);
        RequireReference(step2NextButton, nameof(step2NextButton), missing);
        RequireReference(generateBobButton, nameof(generateBobButton), missing);
        RequireReference(step3NextButton, nameof(step3NextButton), missing);
        RequireReference(exchangeButton, nameof(exchangeButton), missing);
        RequireReference(step4NextButton, nameof(step4NextButton), missing);
        RequireReference(computeSharedButton, nameof(computeSharedButton), missing);
        RequireReference(restartButton, nameof(restartButton), missing);
        RequireReference(backToMenuButton, nameof(backToMenuButton), missing);
        RequireReference(primeInput, nameof(primeInput), missing);
        RequireReference(generatorInput, nameof(generatorInput), missing);
        RequireReference(alicePrivateInput, nameof(alicePrivateInput), missing);
        RequireReference(bobPrivateInput, nameof(bobPrivateInput), missing);
        RequireReference(paramsOutput, nameof(paramsOutput), missing);
        RequireReference(alicePublicOutput, nameof(alicePublicOutput), missing);
        RequireReference(bobPublicOutput, nameof(bobPublicOutput), missing);
        RequireReference(channelParamsOutput, nameof(channelParamsOutput), missing);
        RequireReference(channelAliceToBobOutput, nameof(channelAliceToBobOutput), missing);
        RequireReference(channelBobToAliceOutput, nameof(channelBobToAliceOutput), missing);
        RequireReference(sharedAliceOutput, nameof(sharedAliceOutput), missing);
        RequireReference(sharedBobOutput, nameof(sharedBobOutput), missing);
        RequireReference(sharedResultOutput, nameof(sharedResultOutput), missing);
        RequireReference(paramsError, nameof(paramsError), missing);
        RequireReference(aliceError, nameof(aliceError), missing);
        RequireReference(bobError, nameof(bobError), missing);
        RequireReference(channelError, nameof(channelError), missing);
        RequireReference(sharedError, nameof(sharedError), missing);

        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"{nameof(DiffieHellmanDemo)} is missing serialized references: {missing}.");
        }
    }

    private static void RequireReference(UnityEngine.Object value, string name, StringBuilder missing)
    {
        if (value == null)
        {
            if (missing.Length > 0)
            {
                missing.Append(", ");
            }

            missing.Append(name);
        }
    }

    private void ResetWorkflow()
    {
        prime = DefaultPrime;
        generator = DefaultGenerator;
        alicePrivate = 0;
        bobPrivate = 0;
        alicePublic = 0;
        bobPublic = 0;
        aliceShared = 0;
        bobShared = 0;
        hasAliceKeys = false;
        hasBobKeys = false;
        hasExchanged = false;

        primeInput.text = DefaultPrime.ToString(CultureInfo.InvariantCulture);
        generatorInput.text = DefaultGenerator.ToString(CultureInfo.InvariantCulture);
        alicePrivateInput.text = string.Empty;
        bobPrivateInput.text = string.Empty;

        ClearOutputs(paramsOutput, alicePublicOutput, bobPublicOutput, channelParamsOutput,
            channelAliceToBobOutput, channelBobToAliceOutput, sharedAliceOutput, sharedBobOutput, sharedResultOutput);
        ClearErrors();

        step1NextButton.gameObject.SetActive(false);
        step2NextButton.gameObject.SetActive(false);
        step3NextButton.gameObject.SetActive(false);
        step4NextButton.gameObject.SetActive(false);
        generateAliceButton.gameObject.SetActive(true);
        generateBobButton.gameObject.SetActive(true);
        exchangeButton.gameObject.SetActive(true);
        computeSharedButton.gameObject.SetActive(true);

        ShowPanel(step0Panel);
    }

    private void ShowParamsStep()
    {
        ShowPanel(step1Panel);
        step1NextButton.gameObject.SetActive(false);
        paramsOutput.text = emptyPlaceholder;
        ClearError(paramsError);
    }

    private void ApplyPublicParameters()
    {
        ClearError(paramsError);

        if (!TryParsePositiveInt(primeInput.text, out int parsedPrime) || parsedPrime < 3)
        {
            FailParams(errorPrimeInvalid);
            return;
        }

        if (!IsPrime(parsedPrime))
        {
            FailParams(errorPrimeNotPrime, parsedPrime);
            return;
        }

        if (!TryParsePositiveInt(generatorInput.text, out int parsedGenerator) || parsedGenerator < 2 || parsedGenerator >= parsedPrime)
        {
            FailParams(errorGeneratorRange, parsedPrime - 1);
            return;
        }

        prime = parsedPrime;
        generator = parsedGenerator;
        hasAliceKeys = false;
        hasBobKeys = false;
        hasExchanged = false;

        paramsOutput.text = $"p = {prime}\ng = {generator}";
        step1NextButton.gameObject.SetActive(true);
    }

    private void FailParams(string template, params object[] args)
    {
        paramsOutput.text = emptyPlaceholder;
        ShowError(paramsError, template, args);
        step1NextButton.gameObject.SetActive(false);
    }

    private void ShowAliceStep()
    {
        ShowPanel(step2Panel);
        hasAliceKeys = false;
        step2NextButton.gameObject.SetActive(false);
        generateAliceButton.gameObject.SetActive(true);
        alicePublicOutput.text = emptyPlaceholder;
        alicePrivateInput.text = string.Empty;
        ClearError(aliceError);
    }

    private void GenerateAliceKeys()
    {
        ClearError(aliceError);

        if (!TryResolvePrivateKey(alicePrivateInput, out alicePrivate, out string error))
        {
            ShowError(aliceError, error);
            step2NextButton.gameObject.SetActive(false);
            return;
        }

        alicePublic = ModPow(generator, alicePrivate, prime);
        hasAliceKeys = true;
        alicePrivateInput.text = alicePrivate.ToString(CultureInfo.InvariantCulture);
        alicePublicOutput.text = $"a = {alicePrivate}\nA = {generator}^{alicePrivate} mod {prime} = {alicePublic}";
        generateAliceButton.gameObject.SetActive(false);
        step2NextButton.gameObject.SetActive(true);
    }

    private void ShowBobStep()
    {
        ShowPanel(step3Panel);
        hasBobKeys = false;
        step3NextButton.gameObject.SetActive(false);
        generateBobButton.gameObject.SetActive(true);
        bobPublicOutput.text = emptyPlaceholder;
        bobPrivateInput.text = string.Empty;
        ClearError(bobError);
    }

    private void GenerateBobKeys()
    {
        ClearError(bobError);

        if (!TryResolvePrivateKey(bobPrivateInput, out bobPrivate, out string error))
        {
            ShowError(bobError, error);
            step3NextButton.gameObject.SetActive(false);
            return;
        }

        bobPublic = ModPow(generator, bobPrivate, prime);
        hasBobKeys = true;
        bobPrivateInput.text = bobPrivate.ToString(CultureInfo.InvariantCulture);
        bobPublicOutput.text = $"b = {bobPrivate}\nB = {generator}^{bobPrivate} mod {prime} = {bobPublic}";
        generateBobButton.gameObject.SetActive(false);
        step3NextButton.gameObject.SetActive(true);
    }

    private void ShowExchangeStep()
    {
        ShowPanel(step4Panel);
        hasExchanged = false;
        step4NextButton.gameObject.SetActive(false);
        exchangeButton.gameObject.SetActive(true);
        channelParamsOutput.text = emptyPlaceholder;
        channelAliceToBobOutput.text = emptyPlaceholder;
        channelBobToAliceOutput.text = emptyPlaceholder;
        ClearError(channelError);
    }

    private void PerformExchange()
    {
        ClearError(channelError);

        if (!hasAliceKeys || !hasBobKeys)
        {
            ShowError(channelError, errorKeysMissing);
            return;
        }

        hasExchanged = true;
        channelParamsOutput.text = $"p = {prime}, g = {generator}";
        channelAliceToBobOutput.text = $"A = {alicePublic}";
        channelBobToAliceOutput.text = $"B = {bobPublic}";
        exchangeButton.gameObject.SetActive(false);
        step4NextButton.gameObject.SetActive(true);
    }

    private void ShowSharedStep()
    {
        ShowPanel(step5Panel);
        computeSharedButton.gameObject.SetActive(true);
        sharedAliceOutput.text = emptyPlaceholder;
        sharedBobOutput.text = emptyPlaceholder;
        sharedResultOutput.text = emptyPlaceholder;
        ClearError(sharedError);
    }

    private void ComputeSharedSecrets()
    {
        ClearError(sharedError);

        if (!hasExchanged)
        {
            ShowError(sharedError, errorExchangeMissing);
            return;
        }

        aliceShared = ModPow(bobPublic, alicePrivate, prime);
        bobShared = ModPow(alicePublic, bobPrivate, prime);

        sharedAliceOutput.text = $"K = {bobPublic}^{alicePrivate} mod {prime} = {aliceShared}";
        sharedBobOutput.text = $"K = {alicePublic}^{bobPrivate} mod {prime} = {bobShared}";

        if (aliceShared == bobShared)
        {
            sharedResultOutput.text = $"K = {aliceShared}";
        }
        else
        {
            sharedResultOutput.text = emptyPlaceholder;
            ShowError(sharedError, errorSecretsMismatch);
        }

        computeSharedButton.gameObject.SetActive(false);
    }

    private bool TryResolvePrivateKey(TMP_InputField input, out int privateKey, out string error)
    {
        privateKey = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(input.text))
        {
            privateKey = GeneratePrivateKey(prime);
            return true;
        }

        if (!TryParsePositiveInt(input.text, out privateKey))
        {
            error = string.Format(CultureInfo.InvariantCulture, errorPrivateKeyFormat, prime - 2);
            return false;
        }

        if (privateKey < 2 || privateKey > prime - 2)
        {
            error = string.Format(CultureInfo.InvariantCulture, errorPrivateKeyRange, prime - 2);
            return false;
        }

        return true;
    }

    private static int GeneratePrivateKey(int modulus)
    {
        int max = modulus - 2;
        if (max < 2)
        {
            return 2;
        }

        byte[] buffer = new byte[4];
        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(buffer);
        }

        uint value = BitConverter.ToUInt32(buffer, 0);
        return 2 + (int)(value % (uint)(max - 1));
    }

    private static bool TryParsePositiveInt(string text, out int value)
    {
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value > 0;
    }

    private static bool IsPrime(int value)
    {
        if (value < 2)
        {
            return false;
        }

        if (value % 2 == 0)
        {
            return value == 2;
        }

        int limit = (int)Math.Sqrt(value);
        for (int divisor = 3; divisor <= limit; divisor += 2)
        {
            if (value % divisor == 0)
            {
                return false;
            }
        }

        return true;
    }

    private static int ModPow(int value, int exponent, int modulus)
    {
        if (modulus <= 1)
        {
            return 0;
        }

        long result = 1;
        long baseValue = ((value % modulus) + modulus) % modulus;
        int remaining = exponent;

        while (remaining > 0)
        {
            if ((remaining & 1) == 1)
            {
                result = (result * baseValue) % modulus;
            }

            baseValue = (baseValue * baseValue) % modulus;
            remaining >>= 1;
        }

        return (int)result;
    }

    private void ClearOutputs(params TMP_Text[] outputs)
    {
        for (int i = 0; i < outputs.Length; i++)
        {
            outputs[i].text = emptyPlaceholder;
        }
    }

    private void ClearErrors()
    {
        ClearError(paramsError);
        ClearError(aliceError);
        ClearError(bobError);
        ClearError(channelError);
        ClearError(sharedError);
    }

    private static void ClearError(TMP_Text label)
    {
        label.text = string.Empty;
        label.gameObject.SetActive(false);
    }

    private static void ShowError(TMP_Text label, string template, params object[] args)
    {
        label.text = args != null && args.Length > 0
            ? string.Format(CultureInfo.InvariantCulture, template, args)
            : template;
        label.gameObject.SetActive(true);
    }

    private void ShowPanel(GameObject panel)
    {
        step0Panel.SetActive(panel == step0Panel);
        step1Panel.SetActive(panel == step1Panel);
        step2Panel.SetActive(panel == step2Panel);
        step3Panel.SetActive(panel == step3Panel);
        step4Panel.SetActive(panel == step4Panel);
        step5Panel.SetActive(panel == step5Panel);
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
}
