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

public static class AsymmetricSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ScenaAsymetryczne.unity";
    private const string SelectionScenePath = "Assets/Scenes/ScenaWyboruAlgorytmu.unity";
    private const string TargetSceneName = "ScenaAsymetryczne";
    private const string DiffieHellmanSceneName = "ScenaDiffieHellman";
    private const int StepCount = 9;

    private static readonly Color BackgroundColor = new Color(0.07f, 0.12f, 0.15f, 1f);
    private static readonly Color PanelColor = new Color(0.12f, 0.20f, 0.23f, 1f);
    private static readonly Color DetailColor = new Color(0.15f, 0.25f, 0.28f, 1f);
    private static readonly Color ButtonColor = new Color(0.10196079f, 0.29803923f, 0.34901962f, 1f);
    private static readonly Color HighlightColor = new Color(0.91372555f, 0.7725491f, 0.63529414f, 1f);
    private static readonly Color TextColor = Color.white;
    private static readonly Color MutedTextColor = new Color(0.82f, 0.87f, 0.87f, 1f);
    private static readonly Color WarningColor = new Color(1f, 0.722f, 0.420f, 1f);
    private static readonly Color MessageUiColor = new Color(1f, 0.820f, 0.400f, 1f);
    private static readonly Color DerivedUiColor = new Color(0.384f, 0.839f, 0.784f, 1f);
    private static readonly Color SecretUiColor = new Color(0.596f, 0.902f, 0.647f, 1f);

    // Rich-text colors used in static scene copy.
    private const string Chosen = "#FFB86B";
    private const string Derived = "#62D6C8";
    private const string Public = "#8AB4F8";
    private const string Private = "#F48FB1";
    private const string Message = "#FFD166";
    private const string Secret = "#98E6A5";
    private const string Origin = "#C4D0D2";

    [MenuItem("Tools/PGK/Build Asymmetric Scene")]
    public static void Build()
    {
        EnsureSceneWithUi();
        WireAsymmetricButton();
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Scena RSA gotowa (teksty w scenie): " + ScenePath);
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

        AsymmetricEncryptionDemo demo = canvasObject.AddComponent<AsymmetricEncryptionDemo>();
        BuildUi(canvasObject.transform, demo);

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    private static void BuildUi(Transform canvas, AsymmetricEncryptionDemo demo)
    {
        RectTransform root = CreatePanel(canvas, "AsymmetricDemo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, BackgroundColor);

        CreateLabel(root, "Title", "Szyfrowanie asymetryczne", 30f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.90f), new Vector2(0.72f, 0.99f));
        Button backButton = CreateButton(root, "BackToMenu", "Powrót do menu", 15f, HighlightColor,
            new Vector2(0.77f, 0.91f), new Vector2(0.96f, 0.98f));

        RectTransform panel = CreatePanel(root, "DemonstrationPanel", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.88f),
            Vector2.zero, Vector2.zero, PanelColor);

        GameObject intro = CreateIntro(panel);
        RectTransform variables = CreateVariablesPanel(panel);
        variables.gameObject.SetActive(false);
        GameObject[] steps = CreateSteps(panel);

        Button previous = CreateButton(panel, "PreviousStep", "Poprzedni krok", 17f, ButtonColor,
            new Vector2(0.08f, 0.06f), new Vector2(0.34f, 0.16f));
        Button next = CreateButton(panel, "NextStep", NextStepLabel, 17f, ButtonColor,
            new Vector2(0.66f, 0.06f), new Vector2(0.92f, 0.16f));
        previous.gameObject.SetActive(false);
        next.gameObject.SetActive(false);

        TMP_InputField messageInput = Find<TMP_InputField>(intro.transform, "MessageInput");
        Button beginButton = Find<Button>(intro.transform, "StartRsa");
        GameObject warning = FindDeep(intro.transform, "EmptyMessageWarning").gameObject;

        SerializedObject so = new SerializedObject(demo);
        so.FindProperty("introPanel").objectReferenceValue = intro;
        so.FindProperty("variablesPanel").objectReferenceValue = variables.gameObject;
        SerializedProperty stepsProp = so.FindProperty("stepPanels");
        stepsProp.arraySize = steps.Length;
        for (int i = 0; i < steps.Length; i++)
        {
            stepsProp.GetArrayElementAtIndex(i).objectReferenceValue = steps[i];
        }

        so.FindProperty("messageInput").objectReferenceValue = messageInput;
        so.FindProperty("beginButton").objectReferenceValue = beginButton;
        so.FindProperty("emptyMessageWarning").objectReferenceValue = warning;
        so.FindProperty("backToMenuButton").objectReferenceValue = backButton;
        so.FindProperty("previousButton").objectReferenceValue = previous;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("nextButtonLabel").objectReferenceValue = FindLabel(next.transform, "Label");

        so.FindProperty("nextStepLabel").stringValue = NextStepLabel;
        so.FindProperty("restartLabel").stringValue = "Od początku";
        so.FindProperty("encryptByteLabelFormat").stringValue = "Zaszyfruj bajt {0}";
        so.FindProperty("decryptByteLabelFormat").stringValue = "Odszyfruj bajt {0}";

        AssignDynamic(so, variables, steps);
        so.ApplyModifiedPropertiesWithoutUndo();

        intro.SetActive(true);
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i].SetActive(false);
        }
    }

    private const string NextStepLabel = "Następny krok";

    private static void AssignDynamic(SerializedObject so, Transform variables, GameObject[] steps)
    {
        so.FindProperty("variablesM").objectReferenceValue = FindLabel(variables, "DynamicM");
        so.FindProperty("variablesC").objectReferenceValue = FindLabel(variables, "DynamicC");
        so.FindProperty("variablesMPrime").objectReferenceValue = FindLabel(variables, "DynamicMPrime");

        so.FindProperty("step6Message").objectReferenceValue = FindLabel(steps[5].transform, "DynamicMessage");
        so.FindProperty("step6Utf8Mapping").objectReferenceValue = FindLabel(steps[5].transform, "DynamicUtf8Mapping");
        so.FindProperty("step6Bytes").objectReferenceValue = FindLabel(steps[5].transform, "DynamicBytes");
        so.FindProperty("step7EncryptionDetails").objectReferenceValue = FindLabel(steps[6].transform, "DynamicEncryptionDetails");
        so.FindProperty("step8DecryptionDetails").objectReferenceValue = FindLabel(steps[7].transform, "DynamicDecryptionDetails");
        so.FindProperty("step9CipherList").objectReferenceValue = FindLabel(steps[8].transform, "DynamicCipherList");
        so.FindProperty("step9RecoveredMessage").objectReferenceValue = FindLabel(steps[8].transform, "DynamicRecoveredMessage");
    }

    // ---- Rich text helpers ----

    private static string V(string value, string color)
    {
        return $"<color={color}><b>{value}</b></color>";
    }

    private static string Pow(string baseValue, string exponent, string baseColor, string exponentColor)
    {
        return $"{V(baseValue, baseColor)}<sup>{V(exponent, exponentColor)}</sup>";
    }

    private static string Note(string text)
    {
        return $"<color={Origin}>{text}</color>";
    }

    // ---- Intro ----

    private static GameObject CreateIntro(Transform parent)
    {
        RectTransform view = CreatePanel(parent, "Intro", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        CreateLabel(view, "IntroTitle", "Szyfrowanie asymetryczne\nDemonstracja RSA", 24f, TextColor,
            TextAlignmentOptions.Center, new Vector2(0.08f, 0.79f), new Vector2(0.92f, 0.96f));
        CreateLabel(view, "IntroDescription",
            $"W RSA szyfrujemy kluczem {V("publicznym", Public)}, a odszyfrowujemy kluczem {V("prywatnym", Private)}.\n"
            + "Wartości w tej demonstracji są małe i służą wyłącznie do nauki.",
            16f, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.10f, 0.63f), new Vector2(0.90f, 0.79f));

        CreateLabel(view, "MessageLabel", "Wiadomość do zaszyfrowania (RSA):", 16f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.61f));
        CreateInput(view, "MessageInput", new Vector2(0.10f, 0.44f), new Vector2(0.90f, 0.54f), "Wpisz wiadomość", "A");

        TMP_Text warning = CreateLabel(view, "EmptyMessageWarning", "Wpisz wiadomość przed rozpoczęciem.", 15f,
            WarningColor, TextAlignmentOptions.Center, new Vector2(0.20f, 0.37f), new Vector2(0.80f, 0.43f));
        warning.gameObject.SetActive(false);

        CreateButton(view, "StartRsa", "Rozpocznij RSA", 18f, ButtonColor,
            new Vector2(0.10f, 0.23f), new Vector2(0.45f, 0.35f));
        Button dh = CreateButton(view, "DiffieHellmanButton", "Diffie–Hellman", 18f, ButtonColor,
            new Vector2(0.55f, 0.23f), new Vector2(0.90f, 0.35f));
        SceneNavigationButton navigation = dh.gameObject.AddComponent<SceneNavigationButton>();
        SerializedObject navigationObject = new SerializedObject(navigation);
        navigationObject.FindProperty("sceneName").stringValue = DiffieHellmanSceneName;
        navigationObject.ApplyModifiedPropertiesWithoutUndo();

        CreateLabel(view, "IntroNote",
            "RSA: szyfrowanie kluczem publicznym i odszyfrowywanie prywatnym.\n"
            + "Diffie–Hellman (uzgadnianie wspólnego sekretu) ma osobną, interaktywną scenę.",
            14f, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.20f));
        return view.gameObject;
    }

    // ---- Steps ----

    private static GameObject[] CreateSteps(Transform parent)
    {
        GameObject[] steps = new GameObject[StepCount];
        RectTransform body;
        Vector2 fullMin = new Vector2(0.04f, 0.04f);
        Vector2 fullMax = new Vector2(0.96f, 0.96f);

        // Step 1 - primes (fully static)
        steps[0] = CreateStepShell(parent, "Step1", 1, "Wybór liczb pierwszych",
            $"Wybieramy dwie różne liczby pierwsze: {V("p", Chosen)} i {V("q", Chosen)}. Z nich powstaną parametry kluczy.",
            out body);
        CreateLabel(body, "StaticBody",
            "W przykładzie wybieramy:\n\n"
            + $"{V("p", Chosen)} = {V("61", Chosen)}\n"
            + $"{V("q", Chosen)} = {V("53", Chosen)}\n\n"
            + Note("Liczby są małe tylko dla nauki — w praktyce RSA używa liczb pierwszych o setkach cyfr."),
            16f, TextColor, TextAlignmentOptions.TopLeft, fullMin, fullMax, autoSize: true);

        // Step 2 - n and phi(n) (fully static)
        steps[1] = CreateStepShell(parent, "Step2", 2, "Obliczenie parametrów",
            $"{V("n", Derived)} jest wspólną częścią obu kluczy. {V("φ(n)", Derived)} mówi, ile liczb od 1 do "
            + $"{V("n", Derived)} − 1 nie ma z {V("n", Derived)} wspólnych dzielników poza 1; "
            + $"liczymy ją z {V("p", Chosen)} i {V("q", Chosen)}.",
            out body);
        CreateLabel(body, "StaticBody",
            $"{V("n", Derived)} = {V("p", Chosen)} · {V("q", Chosen)} = {V("61", Chosen)} · {V("53", Chosen)} = {V("3233", Derived)}\n\n"
            + $"{V("φ(n)", Derived)} = ({V("p", Chosen)} − 1) · ({V("q", Chosen)} − 1) = "
            + $"{V("60", Derived)} · {V("52", Derived)} = {V("3120", Derived)}",
            16f, TextColor, TextAlignmentOptions.TopLeft, fullMin, fullMax, autoSize: true);

        // Step 3 - public exponent e (fully static)
        steps[2] = CreateStepShell(parent, "Step3", 3, $"Wybór {V("e", Public)}",
            $"{V("e", Public)} to publiczny wykładnik używany do szyfrowania. Wybieramy go tak, by nie miał z "
            + $"{V("φ(n)", Derived)} wspólnych dzielników poza 1. Pozwoli to dobrać prywatne {V("d", Private)}.",
            out body);
        CreateLabel(body, "StaticBody",
            $"Warunek: 1 < {V("e", Public)} < {V("φ(n)", Derived)} oraz "
            + $"{V("NWD", Derived)}({V("e", Public)}, {V("φ(n)", Derived)}) = 1.\n"
            + $"Tutaj: {V("e", Public)} = {V("17", Public)}, {V("φ(n)", Derived)} = {V("3120", Derived)}.\n\n"
            + $"Algorytm Euklidesa:\n"
            + $"{V("3120", Derived)} = {V("17", Public)} · {V("183", Derived)} + {V("9", Derived)}\n"
            + $"{V("17", Public)} = {V("9", Derived)} + {V("8", Derived)}\n"
            + $"{V("9", Derived)} = {V("8", Derived)} + 1\n"
            + $"więc {V("NWD", Derived)} wynosi 1, a {V("e", Public)} = {V("17", Public)} spełnia warunek.",
            14f, TextColor, TextAlignmentOptions.TopLeft, fullMin, fullMax, autoSize: true);

        // Step 4 - private exponent d (fully static)
        steps[3] = CreateStepShell(parent, "Step4", 4, $"Wybór {V("d", Private)}",
            $"Wybieramy {V("d", Private)} tak, by po pomnożeniu przez {V("e", Public)} i podzieleniu przez "
            + $"{V("φ(n)", Derived)} została reszta 1. Wtedy {V("d", Private)} pasuje do {V("e", Public)}.",
            out body);
        CreateLabel(body, "StaticBody",
            $"{V("e", Public)} · {V("d", Private)} = {V("17", Public)} · {V("2753", Private)} = {V("46801", Derived)}\n"
            + $"{V("φ(n)", Derived)} · {V("15", Derived)} + 1 = {V("3120", Derived)} · {V("15", Derived)} + 1 = {V("46801", Derived)}\n\n"
            + $"{V("46801", Derived)} − {V("46800", Derived)} = {V("1", Derived)}\n"
            + $"Po odjęciu pełnych wielokrotności {V("φ(n)", Derived)} zostaje reszta 1.\n\n"
            + $"Dlatego {V("d", Private)} = {V("2753", Private)}.",
            14f, TextColor, TextAlignmentOptions.TopLeft, fullMin, fullMax, autoSize: true);

        // Step 5 - key pair (fully static)
        steps[4] = CreateStepShell(parent, "Step5", 5, "Utworzenie pary kluczy",
            $"Klucz publiczny ({V("n", Derived)}, {V("e", Public)}) służy do szyfrowania i można go udostępnić. "
            + $"Klucz prywatny ({V("n", Derived)}, {V("d", Private)}) służy do odszyfrowywania i trzeba go chronić.",
            out body);
        CreateLabel(body, "StaticBody",
            "Klucz publiczny:\n"
            + $"({V("n", Derived)}, {V("e", Public)}) = ({V("3233", Derived)}, {V("17", Public)})\n\n"
            + "Klucz prywatny:\n"
            + $"({V("n", Derived)}, {V("d", Private)}) = ({V("3233", Derived)}, {V("2753", Private)})\n\n"
            + $"{V("e", Public)} · {V("d", Private)} ≡ 1 (mod {V("φ(n)", Derived)}) — warunek z poprzedniego kroku.",
            16f, TextColor, TextAlignmentOptions.TopLeft, fullMin, fullMax, autoSize: true);

        // Step 6 - message preparation (dynamic: message, UTF-8 mapping, bytes)
        steps[5] = CreateStepShell(parent, "Step6", 6, "Przygotowanie wiadomości",
            $"Kodujemy tekst do bajtów UTF-8. Każdy bajt jest liczbą {V("m[i]", Message)} mniejszą od modułu "
            + $"{V("n", Derived)} i będzie szyfrowany osobno.",
            out body);
        CreateLabel(body, "LabelMessage", "Tekst:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.97f));
        CreateLabel(body, "DynamicMessage", "—", 15f, MessageUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.70f), new Vector2(0.96f, 0.84f), autoSize: true);
        CreateLabel(body, "LabelUtf8Mapping", "Znak → bajt(y) UTF-8:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.58f), new Vector2(0.96f, 0.70f));
        CreateLabel(body, "DynamicUtf8Mapping", "—", 14f, MessageUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.58f), autoSize: true);
        CreateLabel(body, "LabelBytes", "Cała wiadomość jako bajty:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.36f));
        CreateLabel(body, "DynamicBytes", "—", 14f, MessageUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.24f), autoSize: true);
        CreateLabel(body, "StaticNote", $"{V("m[i]", Message)} oznacza bajt numer i z tej tablicy.", 13f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.00f), new Vector2(0.96f, 0.10f));

        // Step 7 - encryption (dynamic: progressive details)
        steps[6] = CreateStepShell(parent, "Step7", 7, "Szyfrowanie wiadomości",
            $"Nadawca używa publicznych {V("e", Public)} i {V("n", Derived)}: każdy bajt {V("m[i]", Message)} daje szyfrogram "
            + $"{V("c[i]", Derived)}. „mod {V("n", Derived)}” oznacza resztę z dzielenia przez {V("n", Derived)}, "
            + $"więc wynik jest mniejszy od {V("n", Derived)}.",
            out body);
        CreateLabel(body, "StaticFormula",
            $"{V("c[i]", Derived)} = {Pow("m[i]", "e", Message, Public)} mod {V("n", Derived)} = "
            + $"{Pow("m[i]", "17", Message, Public)} mod {V("3233", Derived)}",
            15f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.98f));
        CreateLabel(body, "DynamicEncryptionDetails", "—", 14f, DerivedUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.20f), new Vector2(0.96f, 0.80f), autoSize: true);
        CreateLabel(body, "StaticHint", "Kliknij przycisk, aby wykonać jedno obliczenie.", 13f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.18f));

        // Step 8 - decryption (dynamic: progressive details)
        steps[7] = CreateStepShell(parent, "Step8", 8, "Odszyfrowywanie wiadomości",
            $"Odbiorca używa prywatnego {V("d", Private)} oraz {V("n", Derived)}, by z każdego {V("c[i]", Derived)} odzyskać "
            + $"{V("m'[i]", Secret)}. Działa to dzięki {V("e", Public)} · {V("d", Private)} ≡ 1 (mod {V("φ(n)", Derived)}).",
            out body);
        CreateLabel(body, "StaticFormula",
            $"{V("m'[i]", Secret)} = {Pow("c[i]", "d", Derived, Private)} mod {V("n", Derived)} = "
            + $"{Pow("c[i]", "2753", Derived, Private)} mod {V("3233", Derived)}",
            15f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.98f));
        CreateLabel(body, "DynamicDecryptionDetails", "—", 14f, SecretUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.20f), new Vector2(0.96f, 0.80f), autoSize: true);
        CreateLabel(body, "StaticHint", "Kliknij przycisk, aby odzyskać jeden bajt.", 13f, MutedTextColor,
            TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.18f));

        // Step 9 - result (dynamic: cipher list, recovered message)
        steps[8] = CreateStepShell(parent, "Step9", 9, "Wynik demonstracji",
            $"Odzyskane bajty {V("m'[i]", Secret)} składają się z powrotem na tekst UTF-8.",
            out body);
        CreateLabel(body, "LabelCipher", "Szyfrogram (bajty):", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.97f));
        CreateLabel(body, "DynamicCipherList", "—", 15f, DerivedUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.82f), autoSize: true);
        CreateLabel(body, "LabelRecovered", "Odszyfrowana wiadomość:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.50f));
        CreateLabel(body, "DynamicRecoveredMessage", "—", 18f, SecretUiColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.38f), autoSize: true);
        CreateLabel(body, "StaticConclusion",
            $"Tylko {V("d", Private)} pozwoliło odzyskać oryginał: {V("m'[i]", Secret)} = {V("m[i]", Message)}.",
            13f, MutedTextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.16f));

        return steps;
    }

    private static GameObject CreateStepShell(Transform parent, string name, int number, string title,
        string description, out RectTransform body)
    {
        RectTransform view = CreatePanel(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        CreateLabel(view, "StepCounter", $"RSA · Krok {number} / {StepCount}", 17f, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.07f, 0.87f), new Vector2(0.45f, 0.96f));
        CreateLabel(view, "StepTitle", title, 23f, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.10f, 0.77f), new Vector2(0.90f, 0.89f));
        CreateLabel(view, "StepDescription", description, 15f, MutedTextColor, TextAlignmentOptions.Center,
            new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.77f), autoSize: true);

        body = CreatePanel(view, "StepDetails", new Vector2(0.385f, 0.20f), new Vector2(0.945f, 0.62f),
            Vector2.zero, Vector2.zero, DetailColor);
        return view.gameObject;
    }

    // ---- Variables panel (shared, sibling of the step panels) ----

    private static RectTransform CreateVariablesPanel(Transform parent)
    {
        RectTransform panel = CreatePanel(parent, "VariablesPanel", new Vector2(0.055f, 0.20f), new Vector2(0.365f, 0.62f),
            Vector2.zero, Vector2.zero, DetailColor);
        CreateLabel(panel, "VariablesHeading", "ZMIENNE", 13f, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.03f, 0.89f), new Vector2(0.97f, 0.99f), tightPadding: true);

        string small = "<size=80%>";
        string end = "</size>";
        CreateLabel(panel, "StaticConstants",
            $"{V("p", Chosen)} = {V("61", Chosen)} {small}{Note("← wybrana")}{end}\n"
            + $"{V("q", Chosen)} = {V("53", Chosen)} {small}{Note("← wybrana")}{end}\n"
            + $"{V("n", Derived)} = {V("3233", Derived)} {small}{Note($"← p × q")}{end}\n"
            + $"{V("φ(n)", Derived)} = {V("3120", Derived)} {small}{Note("← (p − 1)(q − 1)")}{end}\n"
            + $"{V("e", Public)} = {V("17", Public)} {small}{Note("← publiczny")}{end}\n"
            + $"{V("d", Private)} = {V("2753", Private)} {small}{Note("← prywatny")}{end}",
            11f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.03f, 0.50f), new Vector2(0.97f, 0.89f),
            autoSize: true, tightPadding: true);

        CreateLabel(panel, "DynamicM", "—", 11f, MessageUiColor, TextAlignmentOptions.Left,
            new Vector2(0.03f, 0.41f), new Vector2(0.97f, 0.50f), autoSize: true, tightPadding: true);
        CreateLabel(panel, "OriginM", $"{small}{Note("← bajt UTF-8 wiadomości")}{end}", 10f, MutedTextColor,
            TextAlignmentOptions.Left, new Vector2(0.03f, 0.34f), new Vector2(0.97f, 0.41f), autoSize: true, tightPadding: true);

        CreateLabel(panel, "DynamicC", "—", 11f, DerivedUiColor, TextAlignmentOptions.Left,
            new Vector2(0.03f, 0.25f), new Vector2(0.97f, 0.34f), autoSize: true, tightPadding: true);
        CreateLabel(panel, "OriginC", $"{small}{Note($"← m[i]<sup>e</sup> mod n")}{end}", 10f, MutedTextColor,
            TextAlignmentOptions.Left, new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.25f), autoSize: true, tightPadding: true);

        CreateLabel(panel, "DynamicMPrime", "—", 11f, SecretUiColor, TextAlignmentOptions.Left,
            new Vector2(0.03f, 0.09f), new Vector2(0.97f, 0.18f), autoSize: true, tightPadding: true);
        CreateLabel(panel, "OriginMPrime", $"{small}{Note($"← c[i]<sup>d</sup> mod n")}{end}", 10f, MutedTextColor,
            TextAlignmentOptions.Left, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.09f), autoSize: true, tightPadding: true);
        return panel;
    }

    // ---- Selection-scene wiring and build settings ----

    private static void WireAsymmetricButton()
    {
        Scene selectionScene = EditorSceneManager.OpenScene(SelectionScenePath, OpenSceneMode.Single);
        GameObject buttonObject = GameObject.Find("ButtonAsymetryczne");
        if (buttonObject == null)
        {
            Debug.LogError("Nie znaleziono ButtonAsymetryczne na ScenaWyboruAlgorytmu.");
            return;
        }

        SceneNavigationButton navigation = buttonObject.GetComponent<SceneNavigationButton>();
        if (navigation == null)
        {
            navigation = buttonObject.AddComponent<SceneNavigationButton>();
        }

        SerializedObject serialized = new SerializedObject(navigation);
        serialized.FindProperty("sceneName").stringValue = TargetSceneName;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(selectionScene);
        EditorSceneManager.SaveScene(selectionScene);
    }

    private static void AddSceneToBuildSettings()
    {
        string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
        if (string.IsNullOrEmpty(sceneGuid))
        {
            Debug.LogError("Nie udało się odczytać GUID sceny RSA.");
            return;
        }

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    // ---- UI factory helpers ----

    private static RectTransform CreatePanel(Transform parent, string name, Vector2 min, Vector2 max,
        Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, Color color,
        TextAlignmentOptions alignment, Vector2 min, Vector2 max, bool autoSize = false, bool tightPadding = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = tightPadding ? new Vector2(4f, 1f) : new Vector2(8f, 4f);
        rect.offsetMax = tightPadding ? new Vector2(-4f, -1f) : new Vector2(-8f, -4f);

        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = true;
        label.richText = true;
        label.raycastTarget = false;
        if (autoSize)
        {
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = Mathf.Max(7f, fontSize * 0.55f);
        }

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
        input.characterLimit = 20;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.text = initialText;
        return input;
    }

    private static T Find<T>(Transform root, string name) where T : Object
    {
        Transform found = root.Find(name);
        if (found == null)
        {
            throw new System.InvalidOperationException($"Missing '{name}' under '{root.name}'.");
        }

        if (typeof(T) == typeof(Transform))
        {
            return found as T;
        }

        T component = found.GetComponent<T>();
        if (component == null)
        {
            throw new System.InvalidOperationException($"'{name}' is missing component {typeof(T).Name}.");
        }

        return component;
    }

    private static TMP_Text FindLabel(Transform root, string name)
    {
        Transform found = root.Find(name);
        if (found == null)
        {
            found = FindDeep(root, name);
        }

        if (found == null)
        {
            throw new System.InvalidOperationException($"Missing label '{name}' under '{root.name}'.");
        }

        return found.GetComponent<TMP_Text>();
    }

    private static Transform FindDeep(Transform root, string name)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == name)
            {
                return child;
            }

            Transform nested = FindDeep(child, name);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }
}
#endif
