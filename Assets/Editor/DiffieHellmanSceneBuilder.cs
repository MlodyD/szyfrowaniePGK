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
/// Creates the scene-authored Diffie-Hellman walkthrough. Runtime code only navigates and fills results.
/// </summary>
public static class DiffieHellmanSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ScenaDiffieHellman.unity";
    private const int StepCount = 7;

    private static readonly Color BackgroundColor = new Color(0.07f, 0.12f, 0.15f, 1f);
    private static readonly Color PanelColor = new Color(0.12f, 0.20f, 0.23f, 1f);
    private static readonly Color DetailColor = new Color(0.15f, 0.25f, 0.28f, 1f);
    private static readonly Color ButtonColor = new Color(0.10196079f, 0.29803923f, 0.34901962f, 1f);
    private static readonly Color HighlightColor = new Color(0.91372555f, 0.7725491f, 0.63529414f, 1f);
    private static readonly Color TextColor = Color.white;
    private static readonly Color MutedTextColor = new Color(0.82f, 0.87f, 0.87f, 1f);

    private const string Public = "#8AB4F8";
    private const string Private = "#F48FB1";
    private const string Derived = "#62D6C8";
    private const string Secret = "#98E6A5";
    private const string NoteColor = "#C4D0D2";

    private sealed class UiReferences
    {
        public GameObject Intro;
        public GameObject VariablesPanel;
        public GameObject[] Steps = new GameObject[StepCount];
        public Button Begin;
        public Button Previous;
        public Button Next;
        public Button BackToMenu;
        public TMP_Text NextLabel;
        public TMP_Text[] VariableValues = new TMP_Text[8];
        public TMP_Text AlicePublicResult;
        public TMP_Text BobPublicResult;
        public TMP_Text AliceSharedResult;
        public TMP_Text BobSharedResult;
        public TMP_Text FinalResult;
    }

    [MenuItem("Tools/PGK/Build Diffie-Hellman Scene %#k")]
    public static void Build()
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
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800f, 600f);
        scaler.matchWidthOrHeight = 0.5f;

        DiffieHellmanDemo demo = canvasObject.AddComponent<DiffieHellmanDemo>();
        BuildInterface(canvasObject.transform, demo);
        AddSceneToBuildSettings();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Scena Diffie-Hellman gotowa: " + ScenePath);
    }

    private static void BuildInterface(Transform canvas, DiffieHellmanDemo demo)
    {
        RectTransform root = CreatePanel(canvas, "DiffieHellmanDemo", Vector2.zero, Vector2.one, BackgroundColor);
        CreateLabel(root, "Title", "Protokół Diffiego–Hellmana", 30f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.90f), new Vector2(0.72f, 0.99f));
        Button backToMenu = CreateButton(root, "BackToMenu", "Powrót do menu", 15f, HighlightColor,
            new Vector2(0.77f, 0.91f), new Vector2(0.96f, 0.98f));

        RectTransform content = CreatePanel(root, "DemonstrationPanel", new Vector2(0.04f, 0.04f),
            new Vector2(0.96f, 0.88f), PanelColor);
        UiReferences refs = new UiReferences();
        refs.Intro = CreateIntro(content, out refs.Begin);
        refs.VariablesPanel = CreateVariablesPanel(content, refs);
        for (int i = 0; i < StepCount; i++)
        {
            refs.Steps[i] = CreateStep(content, i, refs);
        }

        refs.Previous = CreateButton(content, "PreviousStep", "Poprzedni krok", 17f, ButtonColor,
            new Vector2(0.08f, 0.06f), new Vector2(0.34f, 0.16f));
        refs.Next = CreateButton(content, "NextStep", "Następny krok", 17f, ButtonColor,
            new Vector2(0.66f, 0.06f), new Vector2(0.92f, 0.16f));
        refs.BackToMenu = backToMenu;
        refs.NextLabel = FindLabel(refs.Next.transform, "Label");

        SerializedObject serializedDemo = new SerializedObject(demo);
        Set(serializedDemo, "introPanel", refs.Intro);
        Set(serializedDemo, "variablesPanel", refs.VariablesPanel);
        SerializedProperty steps = serializedDemo.FindProperty("stepPanels");
        steps.arraySize = StepCount;
        for (int i = 0; i < StepCount; i++)
        {
            steps.GetArrayElementAtIndex(i).objectReferenceValue = refs.Steps[i];
        }

        Set(serializedDemo, "beginButton", refs.Begin);
        Set(serializedDemo, "previousButton", refs.Previous);
        Set(serializedDemo, "nextButton", refs.Next);
        Set(serializedDemo, "backToMenuButton", refs.BackToMenu);
        Set(serializedDemo, "nextButtonLabel", refs.NextLabel);
        Set(serializedDemo, "valueP", refs.VariableValues[0]);
        Set(serializedDemo, "valueG", refs.VariableValues[1]);
        Set(serializedDemo, "valueA", refs.VariableValues[2]);
        Set(serializedDemo, "valueB", refs.VariableValues[3]);
        Set(serializedDemo, "valueAlicePublic", refs.VariableValues[4]);
        Set(serializedDemo, "valueBobPublic", refs.VariableValues[5]);
        Set(serializedDemo, "valueAliceSecret", refs.VariableValues[6]);
        Set(serializedDemo, "valueBobSecret", refs.VariableValues[7]);
        Set(serializedDemo, "alicePublicResult", refs.AlicePublicResult);
        Set(serializedDemo, "bobPublicResult", refs.BobPublicResult);
        Set(serializedDemo, "aliceSharedResult", refs.AliceSharedResult);
        Set(serializedDemo, "bobSharedResult", refs.BobSharedResult);
        Set(serializedDemo, "finalResult", refs.FinalResult);
        serializedDemo.ApplyModifiedPropertiesWithoutUndo();

        refs.Intro.SetActive(true);
        refs.VariablesPanel.SetActive(false);
        for (int i = 0; i < StepCount; i++)
        {
            refs.Steps[i].SetActive(false);
        }

        refs.Previous.gameObject.SetActive(false);
        refs.Next.gameObject.SetActive(false);
    }

    private static GameObject CreateIntro(Transform parent, out Button beginButton)
    {
        RectTransform view = CreatePanel(parent, "Intro", Vector2.zero, Vector2.one, Color.clear);
        CreateLabel(view, "IntroTitle", "Jak uzgodnić wspólny sekret?", 25f, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.77f), new Vector2(0.92f, 0.94f));
        CreateLabel(view, "IntroDescription",
            "Alice i Bob chcą otrzymać ten sam sekret, ale nie wysyłać go przez sieć.\n"
            + "Przejdź przez kolejne kroki i zobacz, jakie liczby są publiczne, a jakie zostają prywatne.\n\n"
            + $"Przykład używa małych liczb: {V("p", Public)} = {V("23", Public)}, "
            + $"{V("g", Public)} = {V("5", Public)}, "
            + $"{V("a", Private)} = {V("6", Private)}, "
            + $"{V("b", Private)} = {V("15", Private)}.\n"
            + "To przykład edukacyjny, nie prawdziwie bezpieczne ustawienia.",
            16f, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.75f),
            autoSize: true);
        beginButton = CreateButton(view, "Begin", "Rozpocznij krok po kroku", 18f, ButtonColor,
            new Vector2(0.28f, 0.12f), new Vector2(0.72f, 0.25f));
        return view.gameObject;
    }

    private static GameObject CreateVariablesPanel(Transform parent, UiReferences refs)
    {
        RectTransform panel = CreatePanel(parent, "VariablesPanel", new Vector2(0.055f, 0.20f),
            new Vector2(0.365f, 0.62f), DetailColor);
        CreateLabel(panel, "Heading", "LICZBY W PROTOKOLE", 13f, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.04f, 0.87f), new Vector2(0.96f, 0.98f));

        string[] names = { "p", "g", "a", "b", "A", "B", "K Alice", "K Bob" };
        string[] colors = { Public, Public, Private, Private, Derived, Derived, Secret, Secret };
        for (int i = 0; i < names.Length; i++)
        {
            float top = 0.84f - i * 0.09f;
            CreateLabel(panel, "VariableName" + i, V(names[i], colors[i]), 13f, TextColor,
                TextAlignmentOptions.Left, new Vector2(0.05f, top - 0.075f), new Vector2(0.43f, top));
            refs.VariableValues[i] = CreateLabel(panel, "VariableValue" + i, "—", 13f, TextColor,
                TextAlignmentOptions.Left, new Vector2(0.43f, top - 0.075f), new Vector2(0.95f, top));
        }

        CreateLabel(panel, "PrivacyNote",
            "a i b pokazujemy tylko\nna potrzeby tej lekcji.",
            11f, MutedTextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.025f), new Vector2(0.95f, 0.12f));
        return panel.gameObject;
    }

private static GameObject CreateStep(Transform parent, int index, UiReferences refs)
{
    RectTransform panel = CreatePanel(parent, "Step" + (index + 1), Vector2.zero, Vector2.one, Color.clear);
    CreateLabel(panel, "StepCounter", $"Diffie–Hellman · Krok {index + 1} / {StepCount}", 17f,
        HighlightColor, TextAlignmentOptions.Left, new Vector2(0.07f, 0.87f), new Vector2(0.45f, 0.96f));
    RectTransform details = CreatePanel(panel, "StepDetails", new Vector2(0.385f, 0.20f),
        new Vector2(0.945f, 0.62f), DetailColor);

    string title;
    string description;
    string body;
    bool hasResult = false;
    switch (index)
    {
        case 0:
            title = "Jawne liczby na start";
            description = "Alice i Bob umawiają się na dwie liczby. Każdy może je znać — nie trzeba ich ukrywać.";
            body = $"{V("p", Public)} = {V("23", Public)} — liczba, przez którą dzielimy, żeby wyniki nie rosły w nieskończoność.\n\n"
                + $"{V("g", Public)} = {V("5", Public)} — wspólna baza do obliczeń.\n\n"
                + "Zapis „mod p” oznacza po prostu: weź resztę z dzielenia przez p.";
            break;
        case 1:
            title = "Alice szykuje swoją liczbę";
            description = $"Alice wymyśla tajne {V("a", Private)} i na jego podstawie wylicza jawne {V("A", Derived)}.";
            body = $"Tajna liczba Alice: {V("a", Private)} = {V("6", Private)} (zostaje tylko u niej).\n\n"
                + $"Wzór: {V("A", Derived)} = {V("g", Public)}<sup>{V("a", Private)}</sup> "
                + $"mod {V("p", Public)}.\n"
                + "To Alice wyśle Bobowi:";
            hasResult = true;
            refs.AlicePublicResult = CreateResult(details, "AlicePublicResult", new Vector2(0.04f, 0.05f),
                new Vector2(0.96f, 0.27f));
            break;
        case 2:
            title = "Bob szykuje swoją liczbę";
            description = $"Bob robi dokładnie to samo — wybiera tajne {V("b", Private)} i wylicza jawne {V("B", Derived)}.";
            body = $"Tajna liczba Boba: {V("b", Private)} = {V("15", Private)} (nikomu jej nie zdradza).\n\n"
                + $"Wzór: {V("B", Derived)} = {V("g", Public)}<sup>{V("b", Private)}</sup> "
                + $"mod {V("p", Public)}.\n"
                + "To Bob wyśle Alice:";
            hasResult = true;
            refs.BobPublicResult = CreateResult(details, "BobPublicResult", new Vector2(0.04f, 0.05f),
                new Vector2(0.96f, 0.27f));
            break;
        case 3:
            title = "Jawna wymiana wyników";
            description = "Alice i Bob wysyłają sobie A i B. Nawet jeśli ktoś to podsłucha, nic z tym nie zrobi.";
            body = $"{V("Alice → Bob", Public)}: przesyła {V("A", Derived)}.\n\n"
                + $"{V("Bob → Alice", Public)}: przesyła {V("B", Derived)}.\n\n"
                + $"Podsłuchujący widzi {V("p", Public)}, {V("g", Public)}, "
                + $"{V("A", Derived)} i {V("B", Derived)}, ale tajne "
                + $"{V("a", Private)} oraz {V("b", Private)} nigdy nie opuszczają ich urządzeń.";
            break;
        case 4:
            title = "Alice wylicza wspólny klucz";
            description = $"Alice bierze {V("B", Derived)} od Boba i łączy je ze swoją tajną liczbą {V("a", Private)}.";
            body = $"Wzór: {V("K Alice", Secret)} = {V("B", Derived)}"
                + $"<sup>{V("a", Private)}</sup> mod {V("p", Public)}.\n"
                + "Uzyskany klucz:";
            hasResult = true;
            refs.AliceSharedResult = CreateResult(details, "AliceSharedResult", new Vector2(0.04f, 0.05f),
                new Vector2(0.96f, 0.27f));
            break;
        case 5:
            title = "Bob wylicza wspólny klucz";
            description = $"Bob robi to samo — łączy {V("A", Derived)} od Alice ze swoją tajną liczbą {V("b", Private)}.";
            body = $"Wzór: {V("K Bob", Secret)} = {V("A", Derived)}"
                + $"<sup>{V("b", Private)}</sup> mod {V("p", Public)}.\n"
                + "Uzyskany klucz:";
            hasResult = true;
            refs.BobSharedResult = CreateResult(details, "BobSharedResult", new Vector2(0.04f, 0.05f),
                new Vector2(0.96f, 0.27f));
            break;
        default:
            title = "Gotowe — ten sam sekret!";
            description = "Bez wysyłania hasła przez sieć oboje doszli do identycznej liczby.";
            body = $"Alice policzyła ({V("g", Public)}<sup>{V("b", Private)}</sup>)"
                + $"<sup>{V("a", Private)}</sup>, a Bob ({V("g", Public)}"
                + $"<sup>{V("a", Private)}</sup>)<sup>{V("b", Private)}</sup>.\n"
                + $"Matematycznie to dokładnie to samo co {V("g", Public)}<sup>{V("a", Private)}"
                + $"{V("b", Private)}</sup> — kolejność potęgowania nie ma znaczenia.\n\n"
                + "Ten klucz posłuży teraz do szyfrowania rozmowy (sam Diffie–Hellman tylko go uzgadnia).";
            hasResult = true;
            refs.FinalResult = CreateResult(details, "FinalResult", new Vector2(0.04f, 0.05f),
                new Vector2(0.96f, 0.27f));
            break;
    }

    CreateLabel(panel, "StepTitle", title, 23f, TextColor, TextAlignmentOptions.Center,
        new Vector2(0.10f, 0.77f), new Vector2(0.90f, 0.89f), autoSize: true);
    CreateLabel(panel, "Description", description, 15f, MutedTextColor, TextAlignmentOptions.Center,
        new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.77f), autoSize: true);
    CreateLabel(details, "StaticBody", body, 15f, TextColor, TextAlignmentOptions.TopLeft,
        new Vector2(0.04f, hasResult ? 0.34f : 0.04f), new Vector2(0.96f, 0.96f), autoSize: true);
    return panel.gameObject;
}



    private static TMP_Text CreateResult(Transform parent, string name, Vector2 min, Vector2 max)
    {
        return CreateLabel(parent, name, "—", 17f, TextColor, TextAlignmentOptions.Center, min, max, autoSize: true);
    }

    private static string V(string value, string color)
    {
        return $"<color={color}><b>{value}</b></color>";
    }

    private static void AddSceneToBuildSettings()
    {
        string guid = AssetDatabase.AssetPathToGUID(ScenePath);
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("Scena została zapisana, ale Unity nie zwróciło jej GUID.");
        }
    }

    private static void Set(SerializedObject serializedObject, string name, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(name);
        if (property == null)
        {
            throw new System.InvalidOperationException($"DiffieHellmanDemo has no serialized field '{name}'.");
        }

        property.objectReferenceValue = value;
    }

    private static TMP_Text FindLabel(Transform parent, string name)
    {
        TMP_Text[] labels = parent.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].name == name)
            {
                return labels[i];
            }
        }

        throw new System.InvalidOperationException($"Could not find TextMeshPro label '{name}' under '{parent.name}'.");
    }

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
        TextAlignmentOptions alignment, Vector2 min, Vector2 max, bool autoSize = false)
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
        label.enableAutoSizing = autoSize;
        if (autoSize)
        {
            label.fontSizeMin = 11f;
            label.fontSizeMax = fontSize;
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
}
#endif
