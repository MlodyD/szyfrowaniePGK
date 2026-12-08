using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SymmetricEncryptionDemo : MonoBehaviour
{
    private const float ByteHighlightDuration = 0.35f;
    private const int MaxMessageLength = 20;
    private const string MenuSceneName = "ScenaWyboruAlgorytmu";

    [SerializeField] private TMP_InputField messageInput;
    [SerializeField] private MessageBinaryDisplay binaryDisplay;
    [SerializeField] private Button encryptButton;
    [SerializeField] private Button backToMenuButton;
    [SerializeField] private Button convertToBytesButton;
    [SerializeField] private Button step1NextButton;
    [SerializeField] private Button generateKeyButton;
    [SerializeField] private Button step2NextButton;

    [SerializeField] private GameObject step0Panel;
    [SerializeField] private GameObject step1Panel;
    [SerializeField] private GameObject step2Panel;
    [SerializeField] private GameObject step3Panel;
    [SerializeField] private GameObject step4Panel;

    [SerializeField] private TMP_Text step1MessageOutput;
    [SerializeField] private TMP_Text keyOutput;
    [SerializeField] private TMP_Text step3MessageOutput;
    [SerializeField] private TMP_Text ciphertextOutput;
    [SerializeField] private TMP_Text step2Description;
    [SerializeField] private TMP_Text step3Description;
    [SerializeField] private bool isBlockMode = true;

    private sealed class StepView
    {
        public GameObject Panel;
        public Button ProcessButton;
        public Button NextByteButton;
        public Button ProcessAllButton;
        public Button NextStepButton;
        public TMP_Text Description;
        public TMP_Text SourceMessage;
        public TMP_Text ResultMessage;
        public TMP_Text SourceLabel;
        public TMP_Text SourceByte;
        public TMP_Text KeyLabel;
        public TMP_Text KeyByte;
        public TMP_Text ResultLabel;
        public TMP_Text ResultByte;
        public TMP_Text FullKeyStream;
        public string FullKeyStreamPrefix;
        public string ResultMessagePrefix;
        public string SourceMessagePrefix;
    }

    private StepView encryptionView;
    private StepView decryptionView;
    private readonly Dictionary<TMP_Text, string> resultMessagePrefixes = new Dictionary<TMP_Text, string>();
    private Transform blockModeContainer;
    private Transform streamModeContainer;
    private TMP_InputField streamMultiplierInput;
    private TMP_InputField streamIncrementInput;
    private TMP_InputField streamInitialStateInput;
    private TMP_Text streamMultiplierLabel;
    private TMP_Text streamIncrementLabel;
    private TMP_Text streamInitialStateLabel;
    private string step1MessageTemplate = "—";
    private string keyOutputTemplate = "—";
    private string emptyValuePlaceholder = "—";
    private string originalMessage = string.Empty;
    private byte[] plaintextBytes = new byte[0];
    private byte[] ciphertextBytes = new byte[0];
    private byte[] recoveredBytes = new byte[0];
    private byte[] streamKey;
    private byte blockKey;
    private int streamMultiplier;
    private int streamIncrement;
    private int streamInitialState;
    private int currentByteIndex;
    private int processedByteCount;
    private int lastProcessedByteIndex = -1;
    private bool currentByteProcessed;
    private bool isDecrypting;
    private bool initialized;
    private Coroutine byteAnimation;

    private StepView ActiveView => isDecrypting ? decryptionView : encryptionView;
    private byte[] ActiveSourceBytes => isDecrypting ? ciphertextBytes : plaintextBytes;
    private byte[] ActiveResultBytes => isDecrypting ? recoveredBytes : ciphertextBytes;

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

        if (binaryDisplay == null && messageInput != null)
        {
            binaryDisplay = messageInput.GetComponent<MessageBinaryDisplay>();
        }

        if (binaryDisplay == null)
        {
            throw new InvalidOperationException($"{nameof(SymmetricEncryptionDemo)} is missing its binary display component.");
        }

        if (step3Panel == null)
        {
            throw new InvalidOperationException($"{nameof(SymmetricEncryptionDemo)} needs the block-mode Step 3 panel to locate the mode containers.");
        }

        blockModeContainer = step3Panel.transform.parent;
        streamModeContainer = blockModeContainer != null && blockModeContainer.parent != null
            ? blockModeContainer.parent.Find("SzyfrowanieStrumieniowe")
            : null;
        if (streamModeContainer == null)
        {
            throw new InvalidOperationException("Could not find the 'SzyfrowanieStrumieniowe' container next to the block-mode panels.");
        }

        BindModePanels(isBlockMode);
        ValidateReferences();
        ConfigureBoundViews();

        messageInput.characterLimit = MaxMessageLength;
        if (messageInput.text.Length > MaxMessageLength)
        {
            messageInput.SetTextWithoutNotify(messageInput.text.Substring(0, MaxMessageLength));
        }

        encryptButton.onClick.AddListener(BeginDemo);
        backToMenuButton.onClick.AddListener(ReturnToMenu);
        AddModeListeners();
        messageInput.onValueChanged.AddListener(OnMessageChanged);

        initialized = true;
        ResetWorkflow();
    }

    private void BindModePanels(bool blockMode)
    {
        Transform modeContainer = blockMode ? blockModeContainer : streamModeContainer;
        step1Panel = FindChildPanel(modeContainer, "Krok1");
        step2Panel = FindChildPanel(modeContainer, "Krok2");
        step3Panel = FindChildPanel(modeContainer, "Krok3");
        step4Panel = FindChildPanel(modeContainer, "Krok4");

        convertToBytesButton = FindChildComponent<Button>(step1Panel, "ButtonEncryptAndDecrypt");
        step1NextButton = FindChildComponent<Button>(step1Panel, "ButtonNext");
        step1MessageOutput = FindChildComponent<TMP_Text>(step1Panel, "WiadomoscPlaceholder");
        generateKeyButton = FindChildComponent<Button>(step2Panel, "ButtonGenerateXor");
        step2NextButton = FindChildComponent<Button>(step2Panel, "ButtonNext");
        keyOutput = FindChildComponent<TMP_Text>(step2Panel, "WiadomoscPlaceholder");
        step2Description = FindChildComponent<TMP_Text>(step2Panel, "Opis");
        binaryDisplay.SetOutput(FindChildComponent<TMP_Text>(step1Panel, "ReprezentacjaPlaceholder"));
        step1MessageTemplate = step1MessageOutput.text;
        keyOutputTemplate = keyOutput.text;
        emptyValuePlaceholder = ExtractPlaceholderToken(step1MessageTemplate);

        streamMultiplierInput = null;
        streamIncrementInput = null;
        streamInitialStateInput = null;
        streamMultiplierLabel = null;
        streamIncrementLabel = null;
        streamInitialStateLabel = null;
        if (!blockMode)
        {
            streamMultiplierInput = FindPathComponent<TMP_InputField>(step2Panel, "Parametry/InputFieldA");
            streamIncrementInput = FindPathComponent<TMP_InputField>(step2Panel, "Parametry/InputFieldC");
            streamInitialStateInput = FindPathComponent<TMP_InputField>(step2Panel, "Parametry/InputFieldB0");
            streamMultiplierLabel = FindPathComponent<TMP_Text>(step2Panel, "Parametry/teksta");
            streamIncrementLabel = FindPathComponent<TMP_Text>(step2Panel, "Parametry/tekstc");
            streamInitialStateLabel = FindPathComponent<TMP_Text>(step2Panel, "Parametry/tekstb0");
        }

        encryptionView = BindEncryptionView(step3Panel, blockMode);
        decryptionView = BindDecryptionView(step4Panel, blockMode);
        step3MessageOutput = encryptionView.SourceMessage;
        ciphertextOutput = encryptionView.ResultMessage;
        step3Description = encryptionView.Description;
    }

    private void OnDestroy()
    {
        if (encryptButton != null) encryptButton.onClick.RemoveListener(BeginDemo);
        if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(ReturnToMenu);
        RemoveModeListeners();
        if (messageInput != null) messageInput.onValueChanged.RemoveListener(OnMessageChanged);

        ClearKeyMaterial();
    }

    private void AddModeListeners()
    {
        convertToBytesButton.onClick.AddListener(ConvertMessageToBytes);
        step1NextButton.onClick.AddListener(ShowKeyStep);
        generateKeyButton.onClick.AddListener(GenerateKey);
        step2NextButton.onClick.AddListener(ShowXorStep);
        AddStepViewListeners(encryptionView);
        AddStepViewListeners(decryptionView);
    }

    private void RemoveModeListeners()
    {
        if (convertToBytesButton != null) convertToBytesButton.onClick.RemoveListener(ConvertMessageToBytes);
        if (step1NextButton != null) step1NextButton.onClick.RemoveListener(ShowKeyStep);
        if (generateKeyButton != null) generateKeyButton.onClick.RemoveListener(GenerateKey);
        if (step2NextButton != null) step2NextButton.onClick.RemoveListener(ShowXorStep);
        RemoveStepViewListeners(encryptionView);
        RemoveStepViewListeners(decryptionView);
    }

    private void OnDisable()
    {
        if (byteAnimation != null)
        {
            StopCoroutine(byteAnimation);
            byteAnimation = null;
        }

        if (initialized)
        {
            UpdateStepControls(ActiveView);
        }
    }

    public void SetMode(bool blockMode)
    {
        if (isBlockMode == blockMode)
        {
            return;
        }

        if (initialized)
        {
            RemoveModeListeners();
        }

        isBlockMode = blockMode;
        if (initialized)
        {
            BindModePanels(isBlockMode);
            ValidateReferences();
            ConfigureBoundViews();
            AddModeListeners();
            ResetWorkflow();
        }
    }

    private void ConfigureBoundViews()
    {
        step1MessageOutput.raycastTarget = false;
        keyOutput.raycastTarget = false;
        step2Description.raycastTarget = false;
        step3Description.raycastTarget = false;
        if (streamMultiplierLabel != null) streamMultiplierLabel.raycastTarget = false;
        if (streamIncrementLabel != null) streamIncrementLabel.raycastTarget = false;
        if (streamInitialStateLabel != null) streamInitialStateLabel.raycastTarget = false;
        DisableTextRaycasts(encryptionView);
        DisableTextRaycasts(decryptionView);
    }

    private static void DisableTextRaycasts(StepView view)
    {
        view.Description.raycastTarget = false;
        view.SourceMessage.raycastTarget = false;
        view.ResultMessage.raycastTarget = false;
        view.SourceLabel.raycastTarget = false;
        view.SourceByte.raycastTarget = false;
        view.KeyLabel.raycastTarget = false;
        view.KeyByte.raycastTarget = false;
        view.ResultLabel.raycastTarget = false;
        view.ResultByte.raycastTarget = false;
        if (view.FullKeyStream != null)
        {
            view.FullKeyStream.raycastTarget = false;
        }
    }

    private void ValidateReferences()
    {
        StringBuilder missing = new StringBuilder();
        RequireReference(messageInput, nameof(messageInput), missing);
        RequireReference(binaryDisplay, nameof(binaryDisplay), missing);
        RequireReference(encryptButton, nameof(encryptButton), missing);
        RequireReference(backToMenuButton, nameof(backToMenuButton), missing);
        RequireReference(convertToBytesButton, nameof(convertToBytesButton), missing);
        RequireReference(step1NextButton, nameof(step1NextButton), missing);
        RequireReference(generateKeyButton, nameof(generateKeyButton), missing);
        RequireReference(step2NextButton, nameof(step2NextButton), missing);
        RequireReference(step0Panel, nameof(step0Panel), missing);
        RequireReference(step1Panel, nameof(step1Panel), missing);
        RequireReference(step2Panel, nameof(step2Panel), missing);
        RequireReference(step3Panel, nameof(step3Panel), missing);
        RequireReference(step4Panel, nameof(step4Panel), missing);
        RequireReference(step1MessageOutput, nameof(step1MessageOutput), missing);
        RequireReference(keyOutput, nameof(keyOutput), missing);
        RequireReference(step3MessageOutput, nameof(step3MessageOutput), missing);
        RequireReference(ciphertextOutput, nameof(ciphertextOutput), missing);
        RequireReference(step2Description, nameof(step2Description), missing);
        RequireReference(step3Description, nameof(step3Description), missing);

        if (!isBlockMode)
        {
            RequireReference(streamMultiplierInput, nameof(streamMultiplierInput), missing);
            RequireReference(streamIncrementInput, nameof(streamIncrementInput), missing);
            RequireReference(streamInitialStateInput, nameof(streamInitialStateInput), missing);
            RequireReference(streamMultiplierLabel, nameof(streamMultiplierLabel), missing);
            RequireReference(streamIncrementLabel, nameof(streamIncrementLabel), missing);
            RequireReference(streamInitialStateLabel, nameof(streamInitialStateLabel), missing);
        }

        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"{nameof(SymmetricEncryptionDemo)} is missing serialized references: {missing}.");
        }
    }

    private StepView BindEncryptionView(GameObject panel, bool blockMode)
    {
        string controlsPath = blockMode ? string.Empty : "Przyciski/";
        string valuesPath = blockMode ? string.Empty : "Wyjasniacze/";
        StepView view = new StepView
        {
            Panel = panel,
            ProcessButton = FindPathComponent<Button>(panel, controlsPath + "ButtonGenerateXor"),
            NextByteButton = FindPathComponent<Button>(panel, controlsPath + "ButonNastepnyBajt"),
            ProcessAllButton = FindPathComponent<Button>(panel, controlsPath + "ButtonWykonajDlaWszystkichBajtow"),
            NextStepButton = FindChildComponent<Button>(panel, "ButtonNastepnyKrok"),
            Description = FindChildComponent<TMP_Text>(panel, "Opis"),
            SourceMessage = FindChildComponent<TMP_Text>(panel, "WiadomoscPlaceholder"),
            ResultMessage = FindChildComponent<TMP_Text>(panel, "WiadomoscZaszyfrowana"),
            SourceLabel = FindPathComponent<TMP_Text>(panel, valuesPath + "BajtWejsciowyTekst"),
            SourceByte = FindPathComponent<TMP_Text>(panel, valuesPath + "BajtWejsciowyPlaceholder (1)"),
            KeyLabel = FindPathComponent<TMP_Text>(panel, valuesPath + "KluczTekst"),
            KeyByte = FindPathComponent<TMP_Text>(panel, valuesPath + "KluczPlaceholder"),
            ResultLabel = FindPathComponent<TMP_Text>(panel, valuesPath + "BajtWyjsciaTekst"),
            ResultByte = FindPathComponent<TMP_Text>(panel, valuesPath + "BajtZaszyfrowanyPlaceholder"),
            FullKeyStream = blockMode ? null : FindChildComponent<TMP_Text>(panel, "StrumienKluczaPlaceholder"),
            FullKeyStreamPrefix = string.Empty
        };
        if (view.FullKeyStream != null)
        {
            view.FullKeyStreamPrefix = StripTrailingPlaceholder(view.FullKeyStream.text);
        }

        view.ResultMessagePrefix = GetResultMessagePrefix(view.ResultMessage);
        view.SourceMessagePrefix = GetResultMessagePrefix(view.SourceMessage);
        return view;
    }

    private StepView BindDecryptionView(GameObject panel, bool blockMode)
    {
        string controlsPath = blockMode ? string.Empty : "Przyciski/";
        string labelsPath = blockMode ? string.Empty : "Pomagacze/Tekst/";
        string valuesPath = blockMode ? string.Empty : "Pomagacze/Placeholdery/";
        StepView view = new StepView
        {
            Panel = panel,
            ProcessButton = FindPathComponent<Button>(panel, controlsPath + "ButtonGenerateXor"),
            NextByteButton = FindPathComponent<Button>(panel, controlsPath + "ButonNastepnyBajt"),
            ProcessAllButton = FindPathComponent<Button>(panel, controlsPath + "ButtonWykonajDlaWszystkichBajtow"),
            NextStepButton = FindChildComponent<Button>(panel, "ButtonNastepnyKrok"),
            Description = FindChildComponent<TMP_Text>(panel, "Opis"),
            SourceMessage = FindChildComponent<TMP_Text>(panel, "WiadomoscZaszyfrowanaPlaceholder"),
            ResultMessage = FindChildComponent<TMP_Text>(panel, "WiadomoscOdszyfrowanaPlaceholder"),
            SourceLabel = FindPathComponent<TMP_Text>(panel, labelsPath + "BajtWejsciowyTekst"),
            SourceByte = FindPathComponent<TMP_Text>(panel, valuesPath + "BajtWejsciowyPlaceholder (1)"),
            KeyLabel = FindPathComponent<TMP_Text>(panel, labelsPath + "KluczTekst"),
            KeyByte = FindPathComponent<TMP_Text>(panel, valuesPath + "KluczPlaceholder"),
            ResultLabel = FindPathComponent<TMP_Text>(panel, labelsPath + "BajtWyjsciaTekst"),
            ResultByte = FindPathComponent<TMP_Text>(panel, valuesPath + "BajtZaszyfrowanyPlaceholder")
        };

        if (!blockMode)
        {
            view.FullKeyStream = FindChildComponent<TMP_Text>(panel, "StrumienKluczaPlaceholder");
            if (view.FullKeyStream != null)
            {
                view.FullKeyStreamPrefix = StripTrailingPlaceholder(view.FullKeyStream.text);
            }
        }

        view.SourceByte.text = emptyValuePlaceholder;
        view.KeyByte.text = emptyValuePlaceholder;
        view.ResultByte.text = emptyValuePlaceholder;
        view.ResultMessagePrefix = GetResultMessagePrefix(view.ResultMessage);
        view.SourceMessagePrefix = GetResultMessagePrefix(view.SourceMessage);
        return view;
    }

    private string GetResultMessagePrefix(TMP_Text output)
    {
        if (!resultMessagePrefixes.TryGetValue(output, out string prefix))
        {
            prefix = output.text;
            resultMessagePrefixes.Add(output, prefix);
        }

        return prefix;
    }

    private static string StripTrailingPlaceholder(string template)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        return template.TrimEnd('—', '-', ' ', '\n', '\r');
    }

    private static string ExtractPlaceholderToken(string template)
    {
        if (!string.IsNullOrEmpty(template) && template.Contains("—"))
        {
            return "—";
        }

        return "—";
    }

    private static string FillTemplate(string template, string value)
    {
        if (string.IsNullOrEmpty(template))
        {
            return value ?? string.Empty;
        }

        int placeholderIndex = template.IndexOf('—');
        if (placeholderIndex >= 0)
        {
            return template.Substring(0, placeholderIndex) + value + template.Substring(placeholderIndex + 1);
        }

        int colonIndex = template.LastIndexOf(':');
        if (colonIndex >= 0)
        {
            string prefix = template.Substring(0, colonIndex + 1).TrimEnd();
            string suffix = template.Substring(colonIndex + 1).TrimEnd();
            if (string.IsNullOrEmpty(suffix))
            {
                return prefix + " " + (value ?? string.Empty);
            }
        }

        return template.TrimEnd() + " " + (value ?? string.Empty);
    }

    private static GameObject FindChildPanel(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            throw new InvalidOperationException($"Could not find panel '{childName}' under '{parent.name}'.");
        }

        return child.gameObject;
    }

    private static T FindPathComponent<T>(GameObject parent, string path) where T : Component
    {
        Transform child = parent.transform.Find(path);
        if (child == null)
        {
            throw new InvalidOperationException($"Could not find '{path}' under '{parent.name}'.");
        }

        T component = child.GetComponent<T>();
        if (component == null)
        {
            component = child.GetComponentInChildren<T>(true);
        }

        if (component == null)
        {
            throw new InvalidOperationException($"'{path}' under '{parent.name}' is missing {typeof(T).Name}.");
        }

        return component;
    }

    private static T FindChildComponent<T>(GameObject parent, string childName) where T : Component
    {
        Transform child = parent.transform.Find(childName);
        if (child == null)
        {
            throw new InvalidOperationException($"Could not find '{childName}' under '{parent.name}'.");
        }

        T component = child.GetComponent<T>();
        if (component == null)
        {
            component = child.GetComponentInChildren<T>(true);
        }

        if (component == null)
        {
            throw new InvalidOperationException($"'{childName}' under '{parent.name}' is missing {typeof(T).Name}.");
        }

        return component;
    }

    private static T FindFirstChildComponent<T>(GameObject parent, params string[] childNames) where T : Component
    {
        foreach (string childName in childNames)
        {
            Transform child = parent.transform.Find(childName);
            if (child == null)
            {
                continue;
            }

            T component = child.GetComponent<T>();
            if (component == null)
            {
                component = child.GetComponentInChildren<T>(true);
            }

            if (component != null)
            {
                return component;
            }
        }

        throw new InvalidOperationException($"Could not find any of '{string.Join("', '", childNames)}' under '{parent.name}'.");
    }

    private void AddStepViewListeners(StepView view)
    {
        view.ProcessButton.onClick.AddListener(ExecuteCurrentByte);
        view.NextByteButton.onClick.AddListener(SelectNextByte);
        view.ProcessAllButton.onClick.AddListener(ExecuteRemainingBytes);
        view.NextStepButton.onClick.AddListener(AdvanceStep);
    }

    private void RemoveStepViewListeners(StepView view)
    {
        if (view == null)
        {
            return;
        }

        view.ProcessButton.onClick.RemoveListener(ExecuteCurrentByte);
        view.NextByteButton.onClick.RemoveListener(SelectNextByte);
        view.ProcessAllButton.onClick.RemoveListener(ExecuteRemainingBytes);
        view.NextStepButton.onClick.RemoveListener(AdvanceStep);
    }

    private static void RequireReference(UnityEngine.Object reference, string name, StringBuilder missing)
    {
        if (reference == null)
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
        if (byteAnimation != null)
        {
            StopCoroutine(byteAnimation);
            byteAnimation = null;
        }

        ClearKeyMaterial();
        originalMessage = string.Empty;
        plaintextBytes = new byte[0];
        ciphertextBytes = new byte[0];
        recoveredBytes = new byte[0];
        currentByteIndex = 0;
        processedByteCount = 0;
        lastProcessedByteIndex = -1;
        currentByteProcessed = false;
        isDecrypting = false;

        blockModeContainer.gameObject.SetActive(isBlockMode);
        streamModeContainer.gameObject.SetActive(!isBlockMode);
        step0Panel.SetActive(true);
        step1Panel.SetActive(false);
        step2Panel.SetActive(false);
        step3Panel.SetActive(false);
        decryptionView.Panel.SetActive(false);
        binaryDisplay.ClearRepresentation();

        convertToBytesButton.gameObject.SetActive(true);
        step1NextButton.gameObject.SetActive(false);
        generateKeyButton.gameObject.SetActive(true);
        step2NextButton.gameObject.SetActive(false);

        encryptButton.interactable = true;
        convertToBytesButton.interactable = true;
        generateKeyButton.interactable = true;

        step1MessageOutput.text = step1MessageTemplate;
        keyOutput.text = keyOutputTemplate;
        ClearStepView(encryptionView);
        ClearStepView(decryptionView);
    }

    private void ClearStepView(StepView view)
    {
        view.ProcessButton.gameObject.SetActive(true);
        view.NextByteButton.gameObject.SetActive(false);
        view.ProcessAllButton.gameObject.SetActive(false);
        view.NextStepButton.gameObject.SetActive(false);
        view.SourceMessage.text = view.SourceMessagePrefix;
        view.ResultMessage.text = view.ResultMessagePrefix;
        view.SourceByte.text = emptyValuePlaceholder;
        view.KeyByte.text = emptyValuePlaceholder;
        view.ResultByte.text = emptyValuePlaceholder;
        if (view.FullKeyStream != null)
        {
            view.FullKeyStream.text = string.IsNullOrEmpty(view.FullKeyStreamPrefix)
                ? emptyValuePlaceholder
                : view.FullKeyStreamPrefix + " " + emptyValuePlaceholder;
        }
    }

    private void OnMessageChanged(string message)
    {
        if (message.Length > MaxMessageLength)
        {
            message = message.Substring(0, MaxMessageLength);
            messageInput.SetTextWithoutNotify(message);
        }

        if (initialized && originalMessage.Length > 0)
        {
            ResetWorkflow();
        }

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

    private void BeginDemo()
    {
        if (string.IsNullOrEmpty(messageInput.text))
        {
            Debug.LogWarning("Wpisz wiadomość przed rozpoczęciem demonstracji szyfrowania.", this);
            return;
        }

        originalMessage = messageInput.text;
        plaintextBytes = new byte[0];
        ciphertextBytes = new byte[0];
        recoveredBytes = new byte[0];
        processedByteCount = 0;
        currentByteIndex = 0;
        lastProcessedByteIndex = -1;
        currentByteProcessed = false;
        binaryDisplay.ClearRepresentation();

        step1MessageOutput.text = FillTemplate(step1MessageTemplate, EscapeRichText(originalMessage));
        ShowPanel(step1Panel);
        step1NextButton.gameObject.SetActive(false);
        convertToBytesButton.gameObject.SetActive(true);
    }

    private void ConvertMessageToBytes()
    {
        if (string.IsNullOrEmpty(originalMessage))
        {
            Debug.LogWarning("Nie można zamienić pustej wiadomości na bajty.", this);
            return;
        }

        plaintextBytes = Encoding.UTF8.GetBytes(originalMessage);
        ciphertextBytes = new byte[plaintextBytes.Length];
        recoveredBytes = new byte[0];
        currentByteIndex = 0;
        processedByteCount = 0;
        lastProcessedByteIndex = -1;
        currentByteProcessed = false;
        binaryDisplay.ShowCurrentMessage();
        step1MessageOutput.text = FillTemplate(step1MessageTemplate, EscapeRichText(originalMessage));
        convertToBytesButton.gameObject.SetActive(false);
        step1NextButton.gameObject.SetActive(true);
        step1NextButton.interactable = true;
    }

    private void ShowKeyStep()
    {
        ShowPanel(step2Panel);
        keyOutput.text = keyOutputTemplate;
        step2NextButton.gameObject.SetActive(false);
        generateKeyButton.gameObject.SetActive(true);
    }

    private void GenerateKey()
    {
        if (isBlockMode)
        {
            try
            {
                byte[] key = new byte[1];
                FillWithRandomBytes(key);
                blockKey = key[0];
            }
            catch (CryptographicException exception)
            {
                Debug.LogException(exception, this);
                keyOutput.text = $"<color=#A64E3C>{EscapeRichText(exception.Message)}</color>";
                return;
            }
        }
        else
        {
            if (!TryReadStreamParameters())
            {
                return;
            }

            streamKey = new byte[plaintextBytes.Length];
            int state = streamInitialState;
            for (int i = 0; i < streamKey.Length; i++)
            {
                state = (streamMultiplier * state + streamIncrement) % 256;
                streamKey[i] = (byte)state;
            }

        }

        keyOutput.text = isBlockMode
            ? FillTemplate(keyOutputTemplate, $"0x{blockKey:X2} = {FormatBits(blockKey)}")
            : FillTemplate(keyOutputTemplate, FormatStreamKeyPreview());
        generateKeyButton.gameObject.SetActive(false);
        step2NextButton.gameObject.SetActive(true);
    }

    private string FormatStreamKeyPreview()
    {
        StringBuilder preview = new StringBuilder();
        preview.Append($"a={streamMultiplier} c={streamIncrement} b0={streamInitialState}\n");
        for (int i = 0; i < streamKey.Length; i++)
        {
            if (i > 0)
            {
                preview.Append(' ');
            }

            preview.Append(streamKey[i].ToString("X2"));
        }

        return preview.ToString();
    }

    private bool TryReadStreamParameters()
    {
        bool validMultiplier = byte.TryParse(streamMultiplierInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte multiplier);
        bool validIncrement = byte.TryParse(streamIncrementInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte increment);
        bool validInitialState = byte.TryParse(streamInitialStateInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte initialState);
        if (!validMultiplier || !validIncrement || !validInitialState)
        {
            keyOutput.text = keyOutputTemplate;
            return false;
        }

        streamMultiplier = multiplier;
        streamIncrement = increment;
        streamInitialState = initialState;
        return true;
    }

    private void ShowXorStep()
    {
        isDecrypting = false;
        ciphertextBytes = new byte[plaintextBytes.Length];
        recoveredBytes = new byte[0];
        ShowPanel(step3Panel);
        PrepareByteStage(encryptionView);
    }

    private void PrepareByteStage(StepView view)
    {
        currentByteIndex = 0;
        processedByteCount = 0;
        lastProcessedByteIndex = -1;
        currentByteProcessed = false;
        view.SourceMessage.text = RenderActiveSource(currentByteIndex);
        view.ResultMessage.text = view.ResultMessagePrefix;
        UpdateCurrentByteDisplay(view);
        UpdateStepControls(view);
    }

    private void ExecuteCurrentByte()
    {
        StepView view = ActiveView;
        if (!CanProcessCurrentByte() || byteAnimation != null)
        {
            return;
        }

        byteAnimation = StartCoroutine(ProcessCurrentByte(view));
    }

    private IEnumerator ProcessCurrentByte(StepView view)
    {
        try
        {
            SetProcessingControls(view, view.ProcessButton);
            view.SourceMessage.text = RenderActiveSource(currentByteIndex);
            yield return new WaitForSecondsRealtime(ByteHighlightDuration);

            ProcessByteValue(currentByteIndex);
            view.SourceMessage.text = RenderActiveSource(currentByteIndex);
            UpdateCurrentByteDisplay(view);
            UpdateResultMessage(view);
            yield return new WaitForSecondsRealtime(ByteHighlightDuration);
        }
        finally
        {
            byteAnimation = null;
            UpdateStepControls(view);
        }
    }

    private void SelectNextByte()
    {
        if (!currentByteProcessed || currentByteIndex + 1 >= ActiveSourceBytes.Length || byteAnimation != null)
        {
            return;
        }

        currentByteIndex++;
        currentByteProcessed = false;
        StepView view = ActiveView;
        view.SourceMessage.text = RenderActiveSource(currentByteIndex);
        UpdateCurrentByteDisplay(view);
        UpdateResultMessage(view);
        UpdateStepControls(view);
    }

    private void ExecuteRemainingBytes()
    {
        if (processedByteCount == 0 || byteAnimation != null || processedByteCount >= ActiveSourceBytes.Length)
        {
            return;
        }

        ProcessRemainingBytes(ActiveView);
    }

    private void ProcessRemainingBytes(StepView view)
    {
        try
        {
            SetProcessingControls(view, view.ProcessAllButton);
            int nextIndex = currentByteProcessed ? currentByteIndex + 1 : currentByteIndex;

            for (int i = nextIndex; i < ActiveSourceBytes.Length; i++)
            {
                currentByteIndex = i;
                currentByteProcessed = false;
                UpdateCurrentByteDisplay(view);
                view.SourceMessage.text = RenderActiveSource(currentByteIndex);

                ProcessByteValue(currentByteIndex);
                view.SourceMessage.text = RenderActiveSource(currentByteIndex);
                UpdateCurrentByteDisplay(view);
                UpdateResultMessage(view);
            }
        }
        finally
        {
            UpdateStepControls(view);
        }
    }

    private void ProcessByteValue(int index)
    {
        byte[] sourceBytes = ActiveSourceBytes;
        byte[] resultBytes = ActiveResultBytes;
        resultBytes[index] = (byte)(sourceBytes[index] ^ GetKeyByte(index));
        currentByteProcessed = true;
        processedByteCount++;
        lastProcessedByteIndex = index;
    }

    private byte GetKeyByte(int index)
    {
        return isBlockMode ? blockKey : streamKey[index];
    }

    private bool CanProcessCurrentByte()
    {
        return ActiveSourceBytes.Length > 0 &&
            currentByteIndex < ActiveSourceBytes.Length &&
            !currentByteProcessed &&
            currentByteIndex == processedByteCount;
    }

    private void UpdateCurrentByteDisplay(StepView view)
    {
        byte[] sourceBytes = ActiveSourceBytes;
        UpdateFullKeyStreamDisplay(view);

        if (sourceBytes.Length == 0 || currentByteIndex >= sourceBytes.Length)
        {
            view.SourceByte.text = emptyValuePlaceholder;
            view.KeyByte.text = emptyValuePlaceholder;
            view.ResultByte.text = emptyValuePlaceholder;
            return;
        }

        view.SourceByte.text = FormatByteBits(sourceBytes[currentByteIndex], false);
        view.KeyByte.text = FormatByteBits(GetKeyByte(currentByteIndex), false);

        byte[] resultBytes = ActiveResultBytes;
        view.ResultByte.text = currentByteProcessed
            ? FormatByteBits(resultBytes[currentByteIndex], true)
            : emptyValuePlaceholder;
    }

    private void UpdateFullKeyStreamDisplay(StepView view)
    {
        if (view.FullKeyStream == null)
        {
            return;
        }

        if (streamKey == null || streamKey.Length == 0)
        {
            view.FullKeyStream.text = string.IsNullOrEmpty(view.FullKeyStreamPrefix)
                ? emptyValuePlaceholder
                : view.FullKeyStreamPrefix + " " + emptyValuePlaceholder;
            return;
        }

        string streamValues = FormatStreamKeyBytes(currentByteIndex, " ");
        view.FullKeyStream.text = string.IsNullOrEmpty(view.FullKeyStreamPrefix)
            ? streamValues
            : view.FullKeyStreamPrefix + " " + streamValues;
    }

    private void UpdateResultMessage(StepView view)
    {
        if (processedByteCount == 0)
        {
            view.ResultMessage.text = view.ResultMessagePrefix;
            return;
        }

        if (isDecrypting)
        {
            string recovered = EscapeRichText(DecodeRecoveredText());
            if (processedByteCount < recoveredBytes.Length)
            {
                recovered += "…";
            }

            view.ResultMessage.text = FillTemplate(
                string.IsNullOrEmpty(view.ResultMessagePrefix) ? "—" : view.ResultMessagePrefix,
                recovered);
            return;
        }

        byte[] resultBytes = ciphertextBytes;
        StringBuilder hex = new StringBuilder();
        for (int i = 0; i < processedByteCount; i++)
        {
            if (i > 0)
            {
                hex.Append(' ');
            }

            string value = resultBytes[i].ToString("X2");
            if (i == lastProcessedByteIndex)
            {
                hex.Append("<color=#C8463D><b>");
                hex.Append(value);
                hex.Append("</b></color>");
            }
            else
            {
                hex.Append(value);
            }
        }

        view.ResultMessage.text = FillTemplate(
            string.IsNullOrEmpty(view.ResultMessagePrefix) ? "—" : view.ResultMessagePrefix,
            hex.ToString());
    }

    private string DecodeRecoveredText()
    {
        Decoder decoder = Encoding.UTF8.GetDecoder();
        char[] characters = new char[processedByteCount];
        decoder.Convert(
            recoveredBytes,
            0,
            processedByteCount,
            characters,
            0,
            characters.Length,
            false,
            out int bytesUsed,
            out int charactersUsed,
            out bool completed);
        return new string(characters, 0, charactersUsed);
    }

    private void UpdateStepControls(StepView view)
    {
        bool hasRemainingBytes = processedByteCount < ActiveSourceBytes.Length;
        bool canProcessCurrentByte = hasRemainingBytes && !currentByteProcessed;
        bool canSelectNextByte = hasRemainingBytes && currentByteProcessed;
        bool canProcessRemainingBytes = processedByteCount > 0 && hasRemainingBytes;
        bool canAdvance = !hasRemainingBytes && processedByteCount == ActiveSourceBytes.Length;

        view.ProcessButton.gameObject.SetActive(canProcessCurrentByte);
        view.ProcessButton.interactable = canProcessCurrentByte;
        view.NextByteButton.gameObject.SetActive(canSelectNextByte);
        view.NextByteButton.interactable = canSelectNextByte;
        view.ProcessAllButton.gameObject.SetActive(canProcessRemainingBytes);
        view.ProcessAllButton.interactable = canProcessRemainingBytes;
        view.NextStepButton.gameObject.SetActive(canAdvance);
        view.NextStepButton.interactable = canAdvance;
    }

    private static void SetProcessingControls(StepView view, Button activeButton)
    {
        view.ProcessButton.gameObject.SetActive(view.ProcessButton == activeButton);
        view.NextByteButton.gameObject.SetActive(view.NextByteButton == activeButton);
        view.ProcessAllButton.gameObject.SetActive(view.ProcessAllButton == activeButton);
        view.NextStepButton.gameObject.SetActive(view.NextStepButton == activeButton);
    }

    private void AdvanceStep()
    {
        if (processedByteCount != ActiveSourceBytes.Length)
        {
            return;
        }

        if (isDecrypting)
        {
            ResetWorkflow();
            return;
        }

        isDecrypting = true;
        recoveredBytes = new byte[ciphertextBytes.Length];
        ShowPanel(decryptionView.Panel);
        PrepareByteStage(decryptionView);
    }

    private string RenderActiveSource(int highlightedByteIndex)
    {
        return isDecrypting
            ? RenderCiphertextHex(highlightedByteIndex)
            : RenderSourceMessage(highlightedByteIndex);
    }

    private string RenderSourceMessage(int highlightedByteIndex)
    {
        StringBuilder message = new StringBuilder();
        int byteIndex = 0;
        for (int charIndex = 0; charIndex < originalMessage.Length;)
        {
            int charCount = char.IsSurrogatePair(originalMessage, charIndex) ? 2 : 1;
            string textElement = originalMessage.Substring(charIndex, charCount);
            int byteCount = Encoding.UTF8.GetByteCount(textElement);
            bool highlight = highlightedByteIndex >= byteIndex && highlightedByteIndex < byteIndex + byteCount;
            string escapedElement = EscapeRichText(textElement);

            if (highlight)
            {
                message.Append("<color=#F39C12><b>");
                message.Append(escapedElement);
                message.Append("</b></color>");
            }
            else
            {
                message.Append(escapedElement);
            }

            byteIndex += byteCount;
            charIndex += charCount;
        }

        string template = encryptionView != null ? encryptionView.SourceMessagePrefix : string.Empty;
        return string.IsNullOrEmpty(template) || template == message.ToString()
            ? message.ToString()
            : FillTemplate(template.Contains("—") ? template : template.TrimEnd() + " —", message.ToString());
    }

    private string RenderCiphertextHex(int highlightedByteIndex)
    {
        StringBuilder output = new StringBuilder();
        for (int i = 0; i < ciphertextBytes.Length; i++)
        {
            if (i > 0)
            {
                output.Append("   ");
            }

            string value = ciphertextBytes[i].ToString("X2");
            if (i == highlightedByteIndex)
            {
                output.Append("<color=#F39C12><b>");
                output.Append(value);
                output.Append("</b></color>");
            }
            else
            {
                output.Append(value);
            }
        }

        string template = decryptionView != null ? decryptionView.SourceMessagePrefix : string.Empty;
        if (!string.IsNullOrEmpty(template) && template.Contains("—"))
        {
            return FillTemplate(template, output.ToString());
        }

        if (!string.IsNullOrEmpty(template))
        {
            return template.TrimEnd() + " " + output.ToString();
        }

        return output.ToString();
    }

    private void ShowPanel(GameObject panel)
    {
        step0Panel.SetActive(panel == step0Panel);
        step1Panel.SetActive(panel == step1Panel);
        step2Panel.SetActive(panel == step2Panel);
        step3Panel.SetActive(panel == step3Panel);
        decryptionView.Panel.SetActive(panel == decryptionView.Panel);
    }

    private void ClearKeyMaterial()
    {
        if (streamKey != null)
        {
            Array.Clear(streamKey, 0, streamKey.Length);
            streamKey = null;
        }

        blockKey = 0;
    }

    private static string FormatByteBits(byte value, bool highlight)
    {
        string bits = $"<mspace=0.55em>{FormatBits(value)}</mspace>";
        return highlight ? $"<color=#C8463D><b>{bits}</b></color>" : bits;
    }

    private static string FormatBits(byte value)
    {
        string binary = Convert.ToString(value, 2).PadLeft(8, '0');
        return binary.Substring(0, 4) + " " + binary.Substring(4, 4);
    }

    private static string EscapeRichText(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static void FillWithRandomBytes(byte[] bytes)
    {
        using (RandomNumberGenerator random = RandomNumberGenerator.Create())
        {
            random.GetBytes(bytes);
        }
    }

    private string FormatStreamKeyBytes(int highlightedByteIndex, string separator)
    {
        StringBuilder output = new StringBuilder();
        for (int i = 0; i < streamKey.Length; i++)
        {
            if (i > 0)
            {
                output.Append(separator);
            }

            string value = streamKey[i].ToString("X2");
            if (i == highlightedByteIndex)
            {
                output.Append("<color=#F39C12><b>");
                output.Append(value);
                output.Append("</b></color>");
            }
            else
            {
                output.Append(value);
            }
        }

        return output.ToString();
    }
}
