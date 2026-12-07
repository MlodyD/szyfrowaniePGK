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

public static class HashSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ScenaHash.unity";
    private const string SelectionScenePath = "Assets/Scenes/ScenaWyboruAlgorytmu.unity";

    private static readonly Color BackgroundColor = new Color(0.07f, 0.12f, 0.15f, 1f);
    private static readonly Color PanelColor = new Color(0.12f, 0.20f, 0.23f, 1f);
    private static readonly Color DetailColor = new Color(0.15f, 0.25f, 0.28f, 1f);
    private static readonly Color ButtonColor = new Color(0.10196079f, 0.29803923f, 0.34901962f, 1f);
    private static readonly Color HighlightColor = new Color(0.91372555f, 0.7725491f, 0.63529414f, 1f);
    private static readonly Color TextColor = Color.white;
    private static readonly Color MutedTextColor = new Color(0.82f, 0.87f, 0.87f, 1f);
    private static readonly Color MessageColor = new Color(1f, 0.820f, 0.400f, 1f);
    private static readonly Color HashColor = new Color(0.384f, 0.839f, 0.784f, 1f);
    private static readonly Color ChangedColor = new Color(0.957f, 0.561f, 0.694f, 1f);
    private static readonly Color WarningColor = new Color(1f, 0.722f, 0.420f, 1f);

    [MenuItem("Tools/PGK/Build Hash Scene")]
    public static void Build()
    {
        EnsureSceneWithUi();
        WireHashButton();
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Scena funkcji skrótu gotowa (teksty w scenie): " + ScenePath);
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

        HashFunctionDemo demo = canvasObject.AddComponent<HashFunctionDemo>();
        BuildUi(canvasObject.transform, demo);

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    private static void BuildUi(Transform canvas, HashFunctionDemo demo)
    {
        RectTransform root = CreatePanel(canvas, "HashDemo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, BackgroundColor);

        CreateLabel(root, "Title", "Funkcja skrótu", 30f, TextColor, TextAlignmentOptions.Left,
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
        Button next = CreateButton(panel, "NextStep", "Następny krok", 17f, ButtonColor,
            new Vector2(0.66f, 0.06f), new Vector2(0.92f, 0.16f));
        Button restart = CreateButton(panel, "Restart", "Od początku", 17f, ButtonColor,
            new Vector2(0.66f, 0.06f), new Vector2(0.92f, 0.16f));
        previous.gameObject.SetActive(false);
        next.gameObject.SetActive(false);
        restart.gameObject.SetActive(false);

        TMP_InputField messageInput = Find<TMP_InputField>(intro.transform, "MessageInput");
        TMP_InputField modifiedInput = Find<TMP_InputField>(intro.transform, "ModifiedInput");
        Button beginButton = Find<Button>(intro.transform, "StartHash");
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
        so.FindProperty("modifiedInput").objectReferenceValue = modifiedInput;
        so.FindProperty("beginButton").objectReferenceValue = beginButton;
        so.FindProperty("emptyMessageWarning").objectReferenceValue = warning;
        so.FindProperty("backToMenuButton").objectReferenceValue = backButton;
        so.FindProperty("previousButton").objectReferenceValue = previous;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("restartButton").objectReferenceValue = restart;

        AssignDynamic(so, variables, steps);
        so.ApplyModifiedPropertiesWithoutUndo();

        intro.SetActive(true);
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i].SetActive(false);
        }
    }

    private static void AssignDynamic(SerializedObject so, Transform side, GameObject[] steps)
    {
        so.FindProperty("variablesMessage").objectReferenceValue = FindLabel(side, "VariablesMessage");
        so.FindProperty("variablesByteCount").objectReferenceValue = FindLabel(side, "VariablesByteCount");
        so.FindProperty("variablesSha256").objectReferenceValue = FindLabel(side, "VariablesSha256");
        so.FindProperty("variablesMd5").objectReferenceValue = FindLabel(side, "VariablesMd5");
        so.FindProperty("variablesModified").objectReferenceValue = FindLabel(side, "VariablesModified");

        so.FindProperty("step1Message").objectReferenceValue = FindLabel(steps[0].transform, "DynamicMessage");
        so.FindProperty("step3Message").objectReferenceValue = FindLabel(steps[2].transform, "DynamicMessage");
        so.FindProperty("step3Bytes").objectReferenceValue = FindLabel(steps[2].transform, "DynamicBytes");
        so.FindProperty("step3ByteCount").objectReferenceValue = FindLabel(steps[2].transform, "DynamicByteCount");
        so.FindProperty("step4Message").objectReferenceValue = FindLabel(steps[3].transform, "DynamicMessage");
        so.FindProperty("step4Sha256").objectReferenceValue = FindLabel(steps[3].transform, "DynamicSha256");
        so.FindProperty("step5Md5").objectReferenceValue = FindLabel(steps[4].transform, "DynamicMd5");
        so.FindProperty("step5Sha256").objectReferenceValue = FindLabel(steps[4].transform, "DynamicSha256");
        so.FindProperty("step6OriginalMessage").objectReferenceValue = FindLabel(steps[5].transform, "DynamicOriginalMessage");
        so.FindProperty("step6OriginalHash").objectReferenceValue = FindLabel(steps[5].transform, "DynamicOriginalHash");
        so.FindProperty("step6ModifiedMessage").objectReferenceValue = FindLabel(steps[5].transform, "DynamicModifiedMessage");
        so.FindProperty("step6ModifiedHash").objectReferenceValue = FindLabel(steps[5].transform, "DynamicModifiedHash");
        so.FindProperty("step6DiffSummary").objectReferenceValue = FindLabel(steps[5].transform, "DynamicDiffSummary");
    }

    private static GameObject CreateIntro(Transform parent)
    {
        RectTransform view = CreatePanel(parent, "Intro", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        CreateLabel(view, "IntroTitle", "Demonstracja funkcji skrótu", 24f, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.96f));
        CreateLabel(view, "IntroDescription",
            "Funkcja skrótu zamienia dowolną wiadomość w krótką, ustaloną „odcisk palca”.\n"
            + "To nie jest szyfrowanie — ze skrótu nie odzyskasz oryginału.",
            16f, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.84f));

        CreateLabel(view, "MessageLabel", "Wiadomość:", 16f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.10f, 0.58f), new Vector2(0.90f, 0.65f));
        CreateInput(view, "MessageInput", new Vector2(0.10f, 0.48f), new Vector2(0.90f, 0.58f), "Wpisz wiadomość", "Kot");

        CreateLabel(view, "ModifiedLabel", "Lekko zmieniona wiadomość (efekt lawinowy):", 16f, TextColor,
            TextAlignmentOptions.Left, new Vector2(0.10f, 0.38f), new Vector2(0.90f, 0.46f));
        CreateInput(view, "ModifiedInput", new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.38f), "Zmień jeden znak", "kot");

        CreateButton(view, "StartHash", "Rozpocznij demonstrację", 18f, ButtonColor,
            new Vector2(0.25f, 0.12f), new Vector2(0.75f, 0.24f));
        CreateLabel(view, "IntroNote",
            "Porównamy SHA-256 oraz MD5. MD5 pokazujemy tylko edukacyjnie — dziś jest uważany za słaby.",
            14f, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.11f));

        TMP_Text warning = CreateLabel(view, "EmptyMessageWarning", "Wpisz wiadomość przed rozpoczęciem.", 15f,
            WarningColor, TextAlignmentOptions.Center, new Vector2(0.20f, 0.24f), new Vector2(0.80f, 0.30f));
        warning.gameObject.SetActive(false);
        return view.gameObject;
    }

    private static GameObject[] CreateSteps(Transform parent)
    {
        GameObject[] steps = new GameObject[7];
        steps[0] = CreateStepShell(parent, "Step1", "Krok 1 / 7", "Czym jest funkcja skrótu?",
            "Hash bierze dowolnie długie dane i zwraca krótką, ustaloną wartość. Ze skrótu nie da się odtworzyć wiadomości.",
            out RectTransform body1);
        CreateLabel(body1, "StaticBody",
            "Wejście → wiadomość użytkownika\nWyjście → „odcisk palca”, np. SHA-256\n\n"
            + "Szyfrowanie: da się odszyfrować kluczem.\nHash: jest jednokierunkowy — nie ma klucza do odwrócenia.\n\n"
            + "Twoja wiadomość:",
            15f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.35f), new Vector2(0.96f, 0.96f));
        CreateLabel(body1, "DynamicMessage", "—", 16f, MessageColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.32f));

        steps[1] = CreateStepShell(parent, "Step2", "Krok 2 / 7", "Właściwości dobrego hasha",
            "Te cztery cechy sprawiają, że funkcje skrótu nadają się do sprawdzania integralności i haseł.",
            out RectTransform body2);
        CreateLabel(body2, "StaticBody",
            "1. Determinizm\nTa sama wiadomość → zawsze ten sam skrót.\n\n"
            + "2. Stała długość\nSHA-256 zawsze daje 256 bitów (64 znaki hex).\n\n"
            + "3. Jednokierunkowość\nZ hasha nie odzyskasz oryginału w rozsądnym czasie.\n\n"
            + "4. Efekt lawinowy\nZmiana jednego znaku całkowicie zmienia skrót.",
            14f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));

        steps[2] = CreateStepShell(parent, "Step3", "Krok 3 / 7", "Przygotowanie wiadomości",
            "Tekst zamieniamy na bajty UTF-8 — to właśnie te bajty trafiają do algorytmu haszującego.",
            out RectTransform body3);
        CreateLabel(body3, "LabelMessage", "Tekst:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.96f));
        CreateLabel(body3, "DynamicMessage", "—", 15f, MessageColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.70f), new Vector2(0.96f, 0.84f));
        CreateLabel(body3, "LabelBytes", "Bajty UTF-8:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.68f));
        CreateLabel(body3, "DynamicBytes", "—", 14f, MessageColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.30f), new Vector2(0.96f, 0.56f));
        CreateLabel(body3, "LabelCount", "Liczba bajtów:", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.16f), new Vector2(0.50f, 0.28f));
        CreateLabel(body3, "DynamicByteCount", "—", 15f, MessageColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.50f, 0.16f), new Vector2(0.96f, 0.28f));
        CreateLabel(body3, "StaticNote",
            "Nawet mała zmiana tekstu (np. wielkość litery) daje inny ciąg bajtów.",
            13f, MutedTextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.14f));

        steps[3] = CreateStepShell(parent, "Step4", "Krok 4 / 7", "Obliczenie SHA-256",
            "SHA-256 to obecnie popularna, silna funkcja skrótu. Wynik zapisujemy zwykle w hexadecymalnym.",
            out RectTransform body4);
        CreateLabel(body4, "LabelMessage", "SHA-256(wiadomość):", 14f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.96f));
        CreateLabel(body4, "DynamicMessage", "—", 14f, MessageColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.84f));
        CreateLabel(body4, "DynamicSha256", "—", 14f, HashColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.72f));
        CreateLabel(body4, "StaticMeta", "Długość: 32 bajty / 256 bitów\nZapis hex: 64 znaki",
            14f, HashColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.26f));

        steps[4] = CreateStepShell(parent, "Step5", "Krok 5 / 7", "Porównanie z MD5",
            "MD5 jest krótszy i historycznie ważny, ale dziś uważany za słaby (łatwe kolizje). Pokazujemy go tylko do nauki.",
            out RectTransform body5);
        CreateLabel(body5, "LabelMd5", "MD5 → 16 bajtów / 128 bitów", 14f, WarningColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.96f));
        CreateLabel(body5, "DynamicMd5", "—", 13f, WarningColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.86f));
        CreateLabel(body5, "LabelSha", "SHA-256 → 32 bajty / 256 bitów", 14f, HashColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.60f));
        CreateLabel(body5, "DynamicSha256", "—", 13f, HashColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.50f));
        CreateLabel(body5, "StaticConclusion",
            "Wniosek: dłuższy, nowszy hash (SHA-256 / SHA-3) jest bezpieczniejszy.",
            14f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.16f));

        steps[5] = CreateStepShell(parent, "Step6", "Krok 6 / 7", "Efekt lawinowy",
            "Jedna drobna zmiana wejścia całkowicie miesza wynik. Dlatego hash świetnie wykrywa manipulacje.",
            out RectTransform body6);
        CreateLabel(body6, "LabelOriginal", "Oryginał:", 13f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.98f));
        CreateLabel(body6, "DynamicOriginalMessage", "—", 13f, MessageColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.88f));
        CreateLabel(body6, "DynamicOriginalHash", "—", 12f, HashColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.58f), new Vector2(0.96f, 0.78f));
        CreateLabel(body6, "LabelModified", "Zmienione:", 13f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.58f));
        CreateLabel(body6, "DynamicModifiedMessage", "—", 13f, ChangedColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.48f));
        CreateLabel(body6, "DynamicModifiedHash", "—", 12f, ChangedColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.38f));
        CreateLabel(body6, "LabelDiff", "Różnica znaków hex:", 13f, MutedTextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.04f, 0.08f), new Vector2(0.55f, 0.16f));
        CreateLabel(body6, "DynamicDiffSummary", "—", 14f, TextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.55f, 0.08f), new Vector2(0.96f, 0.16f));

        steps[6] = CreateStepShell(parent, "Step7", "Krok 7 / 7", "Zastosowania i podsumowanie",
            "Hash nie chroni poufności. Chroni integralność i pomaga w bezpiecznym przechowywaniu haseł (z solą).",
            out RectTransform body7);
        CreateLabel(body7, "StaticBody",
            "Integralność plików — czy plik się nie zmienił?\n"
            + "Podpisy cyfrowe — podpisuje się skrót, nie cały dokument.\n"
            + "Hasła — w bazie trzyma się hash (najlepiej z solą), nie hasło.\n\n"
            + "Pamiętaj:\n"
            + "• hash ≠ szyfrowanie\n"
            + "• ta sama wiadomość → ten sam skrót\n"
            + "• mała zmiana → zupełnie inny skrót\n"
            + "• do zastosowań bezpieczeństwa wybieraj SHA-256 / SHA-3, nie MD5",
            14f, TextColor, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));

        return steps;
    }

    private static GameObject CreateStepShell(Transform parent, string name, string counter, string title,
        string description, out RectTransform body)
    {
        RectTransform view = CreatePanel(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        CreateLabel(view, "StepCounter", counter, 17f, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.07f, 0.87f), new Vector2(0.35f, 0.96f));
        CreateLabel(view, "StepTitle", title, 22f, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.10f, 0.77f), new Vector2(0.90f, 0.89f));
        CreateLabel(view, "StepDescription", description, 15f, MutedTextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.77f));

        body = CreatePanel(view, "StepDetails", new Vector2(0.385f, 0.20f), new Vector2(0.945f, 0.62f),
            Vector2.zero, Vector2.zero, DetailColor);
        return view.gameObject;
    }

    private static RectTransform CreateVariablesPanel(Transform parent)
    {
        RectTransform panel = CreatePanel(parent, "VariablesPanel", new Vector2(0.055f, 0.20f), new Vector2(0.365f, 0.62f),
            Vector2.zero, Vector2.zero, DetailColor);
        CreateLabel(panel, "VariablesHeading", "DANE WEJŚCIOWE", 13f, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        CreateLabel(panel, "LabelMessage", "wiadomość", 11f, MessageColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.86f));
        CreateLabel(panel, "VariablesMessage", "—", 12f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.70f), new Vector2(0.95f, 0.78f));

        CreateLabel(panel, "LabelBytes", "bajty", 11f, MessageColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.60f), new Vector2(0.95f, 0.68f));
        CreateLabel(panel, "VariablesByteCount", "—", 12f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.60f));

        CreateLabel(panel, "LabelSha", "SHA-256", 11f, HashColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.50f));
        CreateLabel(panel, "VariablesSha256", "—", 11f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.42f));

        CreateLabel(panel, "LabelMd5", "MD5", 11f, WarningColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.32f));
        CreateLabel(panel, "VariablesMd5", "—", 11f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.24f));

        CreateLabel(panel, "LabelModified", "zmienione", 11f, ChangedColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.16f));
        CreateLabel(panel, "VariablesModified", "—", 12f, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.08f));
        return panel;
    }

    private static void WireHashButton()
    {
        Scene selectionScene = EditorSceneManager.OpenScene(SelectionScenePath, OpenSceneMode.Single);
        GameObject buttonObject = GameObject.Find("ButtonHash");
        if (buttonObject == null)
        {
            Debug.LogError("Nie znaleziono ButtonHash na ScenaWyboruAlgorytmu.");
            return;
        }

        SceneNavigationButton navigation = buttonObject.GetComponent<SceneNavigationButton>();
        if (navigation == null)
        {
            navigation = buttonObject.AddComponent<SceneNavigationButton>();
        }

        SerializedObject serialized = new SerializedObject(navigation);
        serialized.FindProperty("sceneName").stringValue = "ScenaHash";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(selectionScene);
        EditorSceneManager.SaveScene(selectionScene);
    }

    private static void AddSceneToBuildSettings()
    {
        string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
        if (string.IsNullOrEmpty(sceneGuid))
        {
            Debug.LogError("Nie udało się odczytać GUID sceny Hash.");
            return;
        }

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(scene => scene.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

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
        input.characterLimit = 48;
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
