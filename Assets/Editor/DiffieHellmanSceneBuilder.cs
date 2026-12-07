#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bakes the complete Diffie-Hellman UI (static Polish copy included) into ScenaDiffieHellman.
/// Runtime script only fills Dynamic* labels with values.
/// Does NOT touch ScenaWyboruAlgorytmu: there is no dedicated Diffie-Hellman button there,
/// and ButtonAsymetryczne is left exactly as it is.
/// </summary>
public static class DiffieHellmanSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ScenaDiffieHellman.unity";

    private static readonly Color BackgroundColor = new Color(0.07f, 0.12f, 0.15f, 1f);
    private static readonly Color PanelColor = new Color(0.12f, 0.20f, 0.23f, 1f);
    private static readonly Color ButtonColor = new Color(0.10196079f, 0.29803923f, 0.34901962f, 1f);
    private static readonly Color HighlightColor = new Color(0.91372555f, 0.7725491f, 0.63529414f, 1f);
    private static readonly Color TextColor = Color.white;
    private static readonly Color MutedTextColor = new Color(0.82f, 0.87f, 0.87f, 1f);
    private static readonly Color ValueColor = new Color(0.384f, 0.839f, 0.784f, 1f);
    private static readonly Color SecretColor = new Color(1f, 0.820f, 0.400f, 1f);
    private static readonly Color SuccessColor = new Color(0.35f, 0.65f, 0.40f, 1f);
    private static readonly Color ErrorColor = new Color(0.957f, 0.561f, 0.427f, 1f);

    private sealed class UiRefs
    {
        public GameObject[] Steps = new GameObject[6];
        public Button Begin, ApplyParams, Step1Next, GenerateAlice, Step2Next, GenerateBob, Step3Next,
            Exchange, Step4Next, ComputeShared, Restart, BackToMenu;
        public TMP_InputField PrimeInput, GeneratorInput, AliceInput, BobInput;
        public TMP_Text ParamsOutput, AlicePublicOutput, BobPublicOutput, ChannelParamsOutput,
            ChannelAliceToBobOutput, ChannelBobToAliceOutput, SharedAliceOutput, SharedBobOutput, SharedResultOutput;
        public TMP_Text ParamsError, AliceError, BobError, ChannelError, SharedError;
    }

    [MenuItem("Tools/PGK/Build Diffie-Hellman Scene")]
    public static void Build()
    {
        EnsureSceneWithUi();
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Scena Diffie-Hellman gotowa (teksty w scenie): " + ScenePath);
    }

    private static void EnsureSceneWithUi()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Camera camera = Object.FindObjectOfType<Camera>();
        if (camera != null)
        {
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.backgroundColor = BackgroundColor;
            camera.clearFlags = CameraClearFlags.SolidColor;
        }

        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal
            | AdditionalCanvasShaderChannels.Tangent;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800f, 600f);
        scaler.matchWidthOrHeight = 0.5f;

        DiffieHellmanDemo demo = canvasObject.AddComponent<DiffieHellmanDemo>();
        BuildUi(canvasObject.transform, demo);

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    private static void BuildUi(Transform canvas, DiffieHellmanDemo demo)
    {
        UiRefs r = new UiRefs();
        RectTransform root = CreatePanel(canvas, "DiffieHellmanDemo", Vector2.zero, Vector2.one, BackgroundColor);

        CreateLabel(root, "Title", "Protokół Diffiego–Hellmana", 30f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.90f), new Vector2(0.72f, 0.99f));
        r.BackToMenu = CreateButton(root, "BackToMenu", "Powrót do menu", 15f, HighlightColor,
            new Vector2(0.77f, 0.91f), new Vector2(0.96f, 0.98f));

        RectTransform panel = CreatePanel(root, "DemonstrationPanel", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.88f), PanelColor);

        BuildStep0(panel, r);
        BuildStep1(panel, r);
        BuildStep2(panel, r);
        BuildStep3(panel, r);
        BuildStep4(panel, r);
        BuildStep5(panel, r);

        Assign(demo, r);

        for (int i = 0; i < r.Steps.Length; i++)
        {
            r.Steps[i].SetActive(i == 0);
        }
    }

    // ---------- Steps ----------

    private static void BuildStep0(Transform parent, UiRefs r)
    {
        RectTransform view = CreatePanel(parent, "Krok0", Vector2.zero, Vector2.one, Color.clear);
        r.Steps[0] = view.gameObject;

        CreateLabel(view, "StepTitle", "Wspólny sekret bez przesyłania klucza", 24f, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f));
        CreateLabel(view, "Opis",
            "Demonstracja uzgadniania wspólnego sekretu przez publiczny kanał.\n\n"
            + "Publiczne: p, g, A, B\n"
            + "Prywatne: a (Alice), b (Bob)\n"
            + "Wspólny sekret: K = B^a mod p = A^b mod p\n\n"
            + "DH nie szyfruje wiadomości — ustala klucz do szyfrowania symetrycznego.",
            16f, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.82f));
        r.Begin = CreateButton(view, "ButtonBegin", "Rozpocznij", 18f, ButtonColor,
            new Vector2(0.30f, 0.08f), new Vector2(0.70f, 0.20f));
    }

    private static void BuildStep1(Transform parent, UiRefs r)
    {
        RectTransform view = CreateStepShell(parent, "Krok1", "Krok 1 / 5", "Parametry publiczne",
            "Wybierz liczbę pierwszą p oraz generator g. W demonstracji domyślnie p = 23, g = 5.");
        r.Steps[1] = view.gameObject;

        CreateLabel(view, "LabelP", "p =", 18f, TextColor, TextAlignmentOptions.Right,
            new Vector2(0.10f, 0.54f), new Vector2(0.26f, 0.64f));
        r.PrimeInput = CreateInput(view, "InputP", new Vector2(0.27f, 0.54f), new Vector2(0.42f, 0.64f), "np. 23", "23");
        CreateLabel(view, "LabelG", "g =", 18f, TextColor, TextAlignmentOptions.Right,
            new Vector2(0.50f, 0.54f), new Vector2(0.66f, 0.64f));
        r.GeneratorInput = CreateInput(view, "InputG", new Vector2(0.67f, 0.54f), new Vector2(0.82f, 0.64f), "np. 5", "5");

        CreateLabel(view, "LabelParams", "Parametry publiczne (widoczne dla wszystkich):", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.45f), new Vector2(0.92f, 0.53f));
        r.ParamsOutput = CreateLabel(view, "DynamicParams", "—", 16f, ValueColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.30f), new Vector2(0.45f, 0.45f));
        CreateLabel(view, "StaticNote", "Alice i Bob będą liczyć potęgi modulo p.", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.30f));
        r.ParamsError = CreateError(view, "ErrorParams", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.21f));

        r.ApplyParams = CreateButton(view, "ButtonApplyParams", "Zatwierdź p i g", 17f, ButtonColor,
            new Vector2(0.08f, 0.03f), new Vector2(0.40f, 0.13f));
        r.Step1Next = CreateButton(view, "ButtonNext", "Dalej → Alice", 17f, ButtonColor,
            new Vector2(0.60f, 0.03f), new Vector2(0.92f, 0.13f));
    }

    private static void BuildStep2(Transform parent, UiRefs r)
    {
        RectTransform view = CreateStepShell(parent, "Krok2", "Krok 2 / 5", "Alice",
            "Wpisz sekret a (2…p−2) albo zostaw puste pole, aby wylosować. Alice liczy A = g^a mod p.");
        r.Steps[2] = view.gameObject;

        CreateLabel(view, "LabelA", "a =", 18f, TextColor, TextAlignmentOptions.Right,
            new Vector2(0.22f, 0.54f), new Vector2(0.36f, 0.64f));
        r.AliceInput = CreateInput(view, "InputA", new Vector2(0.37f, 0.54f), new Vector2(0.55f, 0.64f), "np. 6", string.Empty);

        CreateLabel(view, "LabelAlicePublic", "Sekret a pozostaje prywatny; publiczne jest tylko A:", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.52f));
        r.AlicePublicOutput = CreateLabel(view, "DynamicAlicePublic", "—", 16f, SecretColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.44f));
        CreateLabel(view, "StaticNote", "Alice wyśle A do Boba.", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.30f));
        r.AliceError = CreateError(view, "ErrorAlice", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.21f));

        r.GenerateAlice = CreateButton(view, "ButtonGenerateAlice", "Oblicz A", 17f, ButtonColor,
            new Vector2(0.08f, 0.03f), new Vector2(0.40f, 0.13f));
        r.Step2Next = CreateButton(view, "ButtonNext", "Dalej → Bob", 17f, ButtonColor,
            new Vector2(0.60f, 0.03f), new Vector2(0.92f, 0.13f));
    }

    private static void BuildStep3(Transform parent, UiRefs r)
    {
        RectTransform view = CreateStepShell(parent, "Krok3", "Krok 3 / 5", "Bob",
            "Wpisz sekret b (2…p−2) albo zostaw puste pole, aby wylosować. Bob liczy B = g^b mod p.");
        r.Steps[3] = view.gameObject;

        CreateLabel(view, "LabelB", "b =", 18f, TextColor, TextAlignmentOptions.Right,
            new Vector2(0.22f, 0.54f), new Vector2(0.36f, 0.64f));
        r.BobInput = CreateInput(view, "InputB", new Vector2(0.37f, 0.54f), new Vector2(0.55f, 0.64f), "np. 15", string.Empty);

        CreateLabel(view, "LabelBobPublic", "Sekret b pozostaje prywatny; publiczne jest tylko B:", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.52f));
        r.BobPublicOutput = CreateLabel(view, "DynamicBobPublic", "—", 16f, SecretColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.44f));
        CreateLabel(view, "StaticNote", "Bob wyśle B do Alice.", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.30f));
        r.BobError = CreateError(view, "ErrorBob", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.21f));

        r.GenerateBob = CreateButton(view, "ButtonGenerateBob", "Oblicz B", 17f, ButtonColor,
            new Vector2(0.08f, 0.03f), new Vector2(0.40f, 0.13f));
        r.Step3Next = CreateButton(view, "ButtonNext", "Dalej → wymiana", 17f, ButtonColor,
            new Vector2(0.60f, 0.03f), new Vector2(0.92f, 0.13f));
    }

    private static void BuildStep4(Transform parent, UiRefs r)
    {
        RectTransform view = CreateStepShell(parent, "Krok4", "Krok 4 / 5", "Wymiana przez kanał publiczny",
            "Alice i Bob przesyłają sobie wyłącznie A oraz B. Podsłuchujący widzi p, g, A i B — ale nie a ani b.");
        r.Steps[4] = view.gameObject;

        CreateLabel(view, "LabelChannel", "Kanał publiczny (widoczne dla wszystkich):", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.64f));
        r.ChannelParamsOutput = CreateLabel(view, "DynamicChannelParams", "—", 16f, ValueColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.56f));
        CreateLabel(view, "LabelAliceToBob", "Alice → Bob:", 15f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.38f), new Vector2(0.35f, 0.47f));
        r.ChannelAliceToBobOutput = CreateLabel(view, "DynamicAliceToBob", "—", 16f, ValueColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.35f, 0.38f), new Vector2(0.92f, 0.47f));
        CreateLabel(view, "LabelBobToAlice", "Bob → Alice:", 15f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.29f), new Vector2(0.35f, 0.38f));
        r.ChannelBobToAliceOutput = CreateLabel(view, "DynamicBobToAlice", "—", 16f, ValueColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.35f, 0.29f), new Vector2(0.92f, 0.38f));
        CreateLabel(view, "StaticNote", "a i b pozostają tajne.", 14f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.29f));
        r.ChannelError = CreateError(view, "ErrorChannel", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.21f));

        r.Exchange = CreateButton(view, "ButtonExchange", "Wykonaj wymianę", 17f, ButtonColor,
            new Vector2(0.08f, 0.03f), new Vector2(0.40f, 0.13f));
        r.Step4Next = CreateButton(view, "ButtonNext", "Dalej → sekret", 17f, ButtonColor,
            new Vector2(0.60f, 0.03f), new Vector2(0.92f, 0.13f));
    }

    private static void BuildStep5(Transform parent, UiRefs r)
    {
        RectTransform view = CreateStepShell(parent, "Krok5", "Krok 5 / 5", "Wspólny sekret",
            "Każda strona używa swojego sekretu i cudzej wartości publicznej. Jeśli protokół działa, wyniki będą identyczne.");
        r.Steps[5] = view.gameObject;

        CreateLabel(view, "LabelAliceShared", "Alice: K = B^a mod p", 15f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.55f), new Vector2(0.42f, 0.64f));
        r.SharedAliceOutput = CreateLabel(view, "DynamicAliceShared", "—", 16f, ValueColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.42f, 0.55f), new Vector2(0.92f, 0.64f));
        CreateLabel(view, "LabelBobShared", "Bob: K = A^b mod p", 15f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.45f), new Vector2(0.42f, 0.54f));
        r.SharedBobOutput = CreateLabel(view, "DynamicBobShared", "—", 16f, ValueColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.42f, 0.45f), new Vector2(0.92f, 0.54f));
        CreateLabel(view, "LabelSharedResult", "Wspólny sekret:", 17f, TextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.08f, 0.35f), new Vector2(0.42f, 0.44f));
        r.SharedResultOutput = CreateLabel(view, "DynamicSharedResult", "—", 18f, SuccessColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.42f, 0.35f), new Vector2(0.92f, 0.44f));
        CreateLabel(view, "StaticNote",
            "Ten sekret może zasilić szyfrowanie symetryczne (np. XOR z poprzedniej sceny).\n"
            + "Uwaga: małe p jest tylko dydaktyczne — w praktyce używa się dużo większych liczb lub ECDH.",
            13f, MutedTextColor, TextAlignmentOptions.TopLeft, new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.34f));
        r.SharedError = CreateError(view, "ErrorShared", new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.20f));

        r.ComputeShared = CreateButton(view, "ButtonComputeShared", "Oblicz K", 17f, ButtonColor,
            new Vector2(0.08f, 0.03f), new Vector2(0.40f, 0.13f));
        r.Restart = CreateButton(view, "ButtonRestart", "Od początku", 17f, ButtonColor,
            new Vector2(0.60f, 0.03f), new Vector2(0.92f, 0.13f));
    }

    private static RectTransform CreateStepShell(Transform parent, string name, string counter, string title, string description)
    {
        RectTransform view = CreatePanel(parent, name, Vector2.zero, Vector2.one, Color.clear);
        CreateLabel(view, "StepCounter", counter, 17f, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.07f, 0.90f), new Vector2(0.35f, 0.98f));
        CreateLabel(view, "StepTitle", title, 22f, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.10f, 0.80f), new Vector2(0.90f, 0.91f));
        CreateLabel(view, "Opis", description, 15f, MutedTextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.80f));
        return view;
    }

    private static TMP_Text CreateError(Transform parent, string name, Vector2 min, Vector2 max)
    {
        TMP_Text label = CreateLabel(parent, name, string.Empty, 14f, ErrorColor, TextAlignmentOptions.TopLeft, min, max);
        label.gameObject.SetActive(false);
        return label;
    }

    // ---------- Wiring ----------

    private static void Assign(DiffieHellmanDemo demo, UiRefs r)
    {
        SerializedObject so = new SerializedObject(demo);
        Set(so, "step0Panel", r.Steps[0]);
        Set(so, "step1Panel", r.Steps[1]);
        Set(so, "step2Panel", r.Steps[2]);
        Set(so, "step3Panel", r.Steps[3]);
        Set(so, "step4Panel", r.Steps[4]);
        Set(so, "step5Panel", r.Steps[5]);

        Set(so, "beginButton", r.Begin);
        Set(so, "applyParamsButton", r.ApplyParams);
        Set(so, "step1NextButton", r.Step1Next);
        Set(so, "generateAliceButton", r.GenerateAlice);
        Set(so, "step2NextButton", r.Step2Next);
        Set(so, "generateBobButton", r.GenerateBob);
        Set(so, "step3NextButton", r.Step3Next);
        Set(so, "exchangeButton", r.Exchange);
        Set(so, "step4NextButton", r.Step4Next);
        Set(so, "computeSharedButton", r.ComputeShared);
        Set(so, "restartButton", r.Restart);
        Set(so, "backToMenuButton", r.BackToMenu);

        Set(so, "primeInput", r.PrimeInput);
        Set(so, "generatorInput", r.GeneratorInput);
        Set(so, "alicePrivateInput", r.AliceInput);
        Set(so, "bobPrivateInput", r.BobInput);

        Set(so, "paramsOutput", r.ParamsOutput);
        Set(so, "alicePublicOutput", r.AlicePublicOutput);
        Set(so, "bobPublicOutput", r.BobPublicOutput);
        Set(so, "channelParamsOutput", r.ChannelParamsOutput);
        Set(so, "channelAliceToBobOutput", r.ChannelAliceToBobOutput);
        Set(so, "channelBobToAliceOutput", r.ChannelBobToAliceOutput);
        Set(so, "sharedAliceOutput", r.SharedAliceOutput);
        Set(so, "sharedBobOutput", r.SharedBobOutput);
        Set(so, "sharedResultOutput", r.SharedResultOutput);

        Set(so, "paramsError", r.ParamsError);
        Set(so, "aliceError", r.AliceError);
        Set(so, "bobError", r.BobError);
        Set(so, "channelError", r.ChannelError);
        Set(so, "sharedError", r.SharedError);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(SerializedObject so, string field, Object value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null)
        {
            throw new System.InvalidOperationException($"DiffieHellmanDemo has no serialized field '{field}'.");
        }

        property.objectReferenceValue = value;
    }

    private static void AddSceneToBuildSettings()
    {
        if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(ScenePath)))
        {
            Debug.LogError("Nie udało się odczytać GUID sceny Diffie-Hellman.");
            return;
        }

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    // ---------- UI helpers ----------

    private static RectTransform CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, Color color,
        TextAlignmentOptions alignment, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = new Vector2(8f, 4f);
        rect.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = true;
        label.richText = true;
        label.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }

        return label;
    }

    private static Button CreateButton(Transform parent, string name, string label, float fontSize, Color color,
        Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        CreateLabel(go.transform, "Label", label, fontSize, TextColor, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one);
        return button;
    }

    private static TMP_InputField CreateInput(Transform parent, string name, Vector2 min, Vector2 max,
        string placeholderText, string initialText)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image background = go.GetComponent<Image>();
        background.color = Color.white;
        background.raycastTarget = true;

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(go.transform, false);
        RectTransform textAreaRect = textArea.GetComponent<RectTransform>();
        textAreaRect.anchorMin = Vector2.zero;
        textAreaRect.anchorMax = Vector2.one;
        textAreaRect.offsetMin = new Vector2(10f, 4f);
        textAreaRect.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI text = CreateLabel(textArea.transform, "Text", initialText, 18f, BackgroundColor,
            TextAlignmentOptions.Left, Vector2.zero, Vector2.one).GetComponent<TextMeshProUGUI>();
        text.enableWordWrapping = false;
        text.raycastTarget = true;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI placeholder = CreateLabel(textArea.transform, "Placeholder", placeholderText, 18f,
            new Color(0.45f, 0.45f, 0.45f, 1f), TextAlignmentOptions.Left, Vector2.zero, Vector2.one)
            .GetComponent<TextMeshProUGUI>();
        placeholder.fontStyle = FontStyles.Italic;
        placeholder.rectTransform.offsetMin = Vector2.zero;
        placeholder.rectTransform.offsetMax = Vector2.zero;

        TMP_InputField input = go.GetComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = textAreaRect;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.characterLimit = 9;
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.text = initialText;
        return input;
    }
}
#endif
