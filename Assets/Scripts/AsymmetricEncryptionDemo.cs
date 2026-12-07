using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using BigInteger = System.Numerics.BigInteger;

public sealed class AsymmetricEncryptionDemo : MonoBehaviour
{
    private const int RsaPrimeP = 61;
    private const int RsaPrimeQ = 53;
    private const int RsaPublicExponent = 17;
    private const int RsaPrivateExponent = 2753;
    private const int DiffieHellmanPrime = 23;
    private const int DiffieHellmanGenerator = 5;
    private const int AlicePrivateExponent = 6;
    private const int BobPrivateExponent = 15;

    private static readonly Color BackgroundColor = new Color(0.07f, 0.12f, 0.15f, 1f);
    private static readonly Color PanelColor = new Color(0.12f, 0.20f, 0.23f, 1f);
    private static readonly Color DetailColor = new Color(0.15f, 0.25f, 0.28f, 1f);
    private static readonly Color ButtonColor = new Color(0.10196079f, 0.29803923f, 0.34901962f, 1f);
    private static readonly Color HighlightColor = new Color(0.91372555f, 0.7725491f, 0.63529414f, 1f);
    private static readonly Color TextColor = Color.white;
    private static readonly Color MutedTextColor = new Color(0.82f, 0.87f, 0.87f, 1f);
    private const string ChosenColor = "#FFB86B";
    private const string DerivedColor = "#62D6C8";
    private const string PublicColor = "#8AB4F8";
    private const string PrivateColor = "#F48FB1";
    private const string MessageColor = "#FFD166";
    private const string SecretColor = "#98E6A5";
    private const string OriginColor = "#C4D0D2";

    private enum Algorithm
    {
        None,
        Rsa,
        DiffieHellman
    }

    private TMP_FontAsset font;
    private TMP_InputField messageInput;
    private TMP_Text stepCounter;
    private TMP_Text stepTitle;
    private TMP_Text stepDescription;
    private TMP_Text stepBody;
    private TMP_Text variablesText;
    private Button previousButton;
    private Button nextButton;
    private GameObject introView;
    private GameObject workflowView;

    private Algorithm selectedAlgorithm;
    private int currentStep;
    private byte[] plainBytes = Array.Empty<byte>();
    private int[] cipherBytes = Array.Empty<int>();
    private byte[] recoveredBytes = Array.Empty<byte>();
    private int encryptedByteCount;
    private int decryptedByteCount;
    private BigInteger alicePublicValue;
    private BigInteger bobPublicValue;
    private BigInteger aliceSharedSecret;
    private BigInteger bobSharedSecret;

    private void Awake()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            throw new InvalidOperationException($"{nameof(AsymmetricEncryptionDemo)} must be attached to a Canvas.");
        }

        TMP_Text existingText = GetComponentInChildren<TMP_Text>(true);
        font = TMP_Settings.defaultFontAsset != null
            ? TMP_Settings.defaultFontAsset
            : existingText != null ? existingText.font : null;
        if (font == null)
        {
            throw new InvalidOperationException("The asymmetric encryption scene needs a TextMesh Pro font.");
        }

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(800, 600);
            scaler.matchWidthOrHeight = 0.5f;
        }

        RectTransform canvasRect = canvas.transform as RectTransform;
        canvasRect.localScale = Vector3.one;
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).gameObject.SetActive(false);
        }

        BuildInterface(canvas.transform);
        ShowIntro();
    }

    private void BuildInterface(Transform canvasTransform)
    {
        RectTransform root = CreateRect("AsymmetricDemo", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        AddImage(root.gameObject, BackgroundColor);

        CreateText(root, "Title", "Szyfrowanie asymetryczne", 30, TextColor, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.90f), new Vector2(0.72f, 0.99f));
        CreateButton(root, "BackToMenu", "Powrót do menu", 15, HighlightColor,
            new Vector2(0.77f, 0.91f), new Vector2(0.96f, 0.98f), ReturnToMenu);

        RectTransform panel = CreateRect("DemonstrationPanel", root, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.88f),
            Vector2.zero, Vector2.zero);
        AddImage(panel.gameObject, PanelColor);
        introView = CreateIntroView(panel);
        workflowView = CreateWorkflowView(panel);
    }

    private GameObject CreateIntroView(Transform parent)
    {
        RectTransform view = CreateRect("Intro", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CreateText(view, "IntroTitle", "Wybierz demonstrację", 24, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.79f), new Vector2(0.92f, 0.94f));
        CreateText(view, "IntroDescription",
            "Przejdź przez kolejne etapy algorytmu. Wartości są małe i służą wyłącznie do nauki.",
            17, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.10f, 0.65f), new Vector2(0.90f, 0.80f));

        CreateText(view, "MessageLabel", "Wiadomość do zaszyfrowania (RSA):", 16, TextColor,
            TextAlignmentOptions.Left, new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.61f));
        messageInput = CreateInput(view, new Vector2(0.10f, 0.44f), new Vector2(0.90f, 0.54f),
            "Wpisz wiadomość", "A");

        CreateButton(view, "StartRsa", "Rozpocznij RSA", 18, ButtonColor,
            new Vector2(0.10f, 0.25f), new Vector2(0.45f, 0.37f), BeginRsa);
        CreateButton(view, "StartDiffieHellman", "Rozpocznij Diffie–Hellman", 18, ButtonColor,
            new Vector2(0.55f, 0.25f), new Vector2(0.90f, 0.37f), BeginDiffieHellman);
        CreateText(view, "IntroNote",
            "RSA: szyfrowanie kluczem publicznym i odszyfrowywanie prywatnym.\n"
            + "Diffie–Hellman: uzgadnianie wspólnego sekretu przez publiczny kanał.",
            15, MutedTextColor, TextAlignmentOptions.Center, new Vector2(0.10f, 0.07f), new Vector2(0.90f, 0.21f));
        return view.gameObject;
    }

    private GameObject CreateWorkflowView(Transform parent)
    {
        RectTransform view = CreateRect("Workflow", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        stepCounter = CreateText(view, "StepCounter", string.Empty, 17, HighlightColor, TextAlignmentOptions.Left,
            new Vector2(0.07f, 0.87f), new Vector2(0.35f, 0.96f));
        stepTitle = CreateText(view, "StepTitle", string.Empty, 23, TextColor, TextAlignmentOptions.Center,
            new Vector2(0.10f, 0.77f), new Vector2(0.90f, 0.89f));
        stepDescription = CreateText(view, "StepDescription", string.Empty, 16, MutedTextColor, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.77f));

        RectTransform variablesPanel = CreateRect("VariablesPanel", view, new Vector2(0.055f, 0.20f), new Vector2(0.365f, 0.62f),
            Vector2.zero, Vector2.zero);
        AddImage(variablesPanel.gameObject, DetailColor);
        CreateText(variablesPanel, "VariablesHeading", "ZMIENNE I POCHODZENIE", 13, HighlightColor,
            TextAlignmentOptions.Left, new Vector2(0.035f, 0.86f), new Vector2(0.965f, 0.98f));
        variablesText = CreateText(variablesPanel, "Variables", string.Empty, 12, TextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.87f));
        variablesText.richText = true;

        RectTransform detailPanel = CreateRect("StepDetails", view, new Vector2(0.385f, 0.20f), new Vector2(0.945f, 0.62f),
            Vector2.zero, Vector2.zero);
        AddImage(detailPanel.gameObject, DetailColor);
        stepBody = CreateText(detailPanel, "StepBody", string.Empty, 17, TextColor, TextAlignmentOptions.TopLeft,
            new Vector2(0.035f, 0.06f), new Vector2(0.965f, 0.94f));
        stepBody.richText = true;
        stepBody.enableAutoSizing = true;
        stepBody.fontSizeMin = 12;
        stepBody.fontSizeMax = 17;

        previousButton = CreateButton(view, "PreviousStep", "Poprzedni krok", 17, ButtonColor,
            new Vector2(0.08f, 0.06f), new Vector2(0.34f, 0.16f), PreviousStep);
        nextButton = CreateButton(view, "NextStep", "Następny krok", 17, ButtonColor,
            new Vector2(0.66f, 0.06f), new Vector2(0.92f, 0.16f), NextStep);

        return view.gameObject;
    }

    private void BeginRsa()
    {
        if (string.IsNullOrEmpty(messageInput.text))
        {
            Debug.LogWarning("Wpisz wiadomość przed rozpoczęciem demonstracji RSA.", this);
            return;
        }

        selectedAlgorithm = Algorithm.Rsa;
        plainBytes = Encoding.UTF8.GetBytes(messageInput.text);
        cipherBytes = new int[plainBytes.Length];
        recoveredBytes = new byte[plainBytes.Length];
        encryptedByteCount = 0;
        decryptedByteCount = 0;
        currentStep = 1;
        ShowStep();
    }

    private void BeginDiffieHellman()
    {
        selectedAlgorithm = Algorithm.DiffieHellman;
        alicePublicValue = BigInteger.Zero;
        bobPublicValue = BigInteger.Zero;
        aliceSharedSecret = BigInteger.Zero;
        bobSharedSecret = BigInteger.Zero;
        currentStep = 1;
        ShowStep();
    }

    private void ShowIntro()
    {
        selectedAlgorithm = Algorithm.None;
        introView.SetActive(true);
        workflowView.SetActive(false);
    }

    private void ShowStep()
    {
        introView.SetActive(false);
        workflowView.SetActive(true);

        if (selectedAlgorithm == Algorithm.Rsa)
        {
            ShowRsaStep();
        }
        else
        {
            ShowDiffieHellmanStep();
        }
    }

    private void ShowRsaStep()
    {
        switch (currentStep)
        {
            case 1:
                SetStep("Wybór liczb pierwszych",
                    $"Wybieramy dwie różne liczby pierwsze: {ColorVariable("p", ChosenColor)} i {ColorVariable("q", ChosenColor)}. Z nich powstaną parametry kluczy.",
                    $"W przykładzie wybieramy:\n\n"
                    + $"{ColorVariable("p", ChosenColor)} = {ColorVariable(RsaPrimeP.ToString(), ChosenColor)}\n"
                    + $"{ColorVariable("q", ChosenColor)} = {ColorVariable(RsaPrimeQ.ToString(), ChosenColor)}");
                break;
            case 2:
                int modulus = RsaPrimeP * RsaPrimeQ;
                int totient = (RsaPrimeP - 1) * (RsaPrimeQ - 1);
                SetStep("Obliczenie parametrów",
                    $"{ColorVariable("n", DerivedColor)} jest wspólną częścią obu kluczy. "
                    + $"{ColorVariable("φ(n)", DerivedColor)} mówi, ile liczb od 1 do "
                    + $"{ColorVariable("n", DerivedColor)} − 1 nie ma z {ColorVariable("n", DerivedColor)} "
                    + "wspólnych dzielników poza 1; jej wartość wyliczamy z wybranych "
                    + $"{ColorVariable("p", ChosenColor)} i {ColorVariable("q", ChosenColor)}.",
                    $"{ColorVariable("n", DerivedColor)} = {ColorVariable("p", ChosenColor)} · {ColorVariable("q", ChosenColor)}"
                    + $" = {ColorVariable(RsaPrimeP.ToString(), ChosenColor)} · {ColorVariable(RsaPrimeQ.ToString(), ChosenColor)}"
                    + $" = {ColorVariable(modulus.ToString(), DerivedColor)}\n\n"
                    + $"{ColorVariable("φ(n)", DerivedColor)} = ({ColorVariable("p", ChosenColor)} − 1)"
                    + $" · ({ColorVariable("q", ChosenColor)} − 1) = "
                    + $"{ColorVariable((RsaPrimeP - 1).ToString(), DerivedColor)}"
                    + $" · {ColorVariable((RsaPrimeQ - 1).ToString(), DerivedColor)}"
                    + $" = {ColorVariable(totient.ToString(), DerivedColor)}");
                break;
            case 3:
                int rsaTotient = (RsaPrimeP - 1) * (RsaPrimeQ - 1);
                SetStep($"Wybór {ColorVariable("e", PublicColor)}",
                    $"{ColorVariable("e", PublicColor)} to publiczny wykładnik używany do szyfrowania. "
                    + "Wybieramy go tak, by nie miał z "
                    + $"{ColorVariable("φ(n)", DerivedColor)} wspólnych dzielników poza 1. "
                    + $"Ten warunek pozwoli w następnym kroku dobrać prywatne {ColorVariable("d", PrivateColor)}.",
                    $"Wybieramy {ColorVariable("e", PublicColor)} tak, by "
                    + $"1 < {ColorVariable("e", PublicColor)} < {ColorVariable("φ(n)", DerivedColor)} "
                    + $"i {ColorVariable("NWD", DerivedColor)}({ColorVariable("e", PublicColor)}, "
                    + $"{ColorVariable("φ(n)", DerivedColor)}) = 1.\n"
                    + $"   Tutaj: {ColorVariable("e", PublicColor)} = {ColorVariable(RsaPublicExponent.ToString(), PublicColor)}, "
                    + $"{ColorVariable("φ(n)", DerivedColor)} = {ColorVariable(rsaTotient.ToString(), DerivedColor)}; "
                    + $"sprawdzenie: {ColorVariable(rsaTotient.ToString(), DerivedColor)} = "
                    + $"{ColorVariable(RsaPublicExponent.ToString(), PublicColor)} · "
                    + $"{ColorVariable("183", DerivedColor)} + {ColorVariable("9", DerivedColor)}, "
                    + $"{ColorVariable(RsaPublicExponent.ToString(), PublicColor)} = "
                    + $"{ColorVariable("9", DerivedColor)} + {ColorVariable("8", DerivedColor)}, "
                    + $"{ColorVariable("9", DerivedColor)} = {ColorVariable("8", DerivedColor)} + 1, "
                    + $"więc {ColorVariable("NWD", DerivedColor)} wynosi 1.\n\n"
                    + $"Ten przykład pokazuje, że {ColorVariable("e", PublicColor)} = "
                    + $"{ColorVariable(RsaPublicExponent.ToString(), PublicColor)} spełnia warunek.");
                break;
            case 4:
                int rsaTotientForD = (RsaPrimeP - 1) * (RsaPrimeQ - 1);
                int inverseProduct = RsaPublicExponent * RsaPrivateExponent;
                int inverseQuotient = inverseProduct / rsaTotientForD;
                int inverseRemainder = inverseProduct - inverseQuotient * rsaTotientForD;
                SetStep($"Wybór {ColorVariable("d", PrivateColor)}",
                    $"Wybieramy {ColorVariable("d", PrivateColor)} tak, by po pomnożeniu przez "
                    + $"{ColorVariable("e", PublicColor)} i podzieleniu przez "
                    + $"{ColorVariable("φ(n)", DerivedColor)} została reszta 1. "
                    + $"Wtedy {ColorVariable("d", PrivateColor)} pasuje do "
                    + $"{ColorVariable("e", PublicColor)} w obliczeniach RSA.",
                    $"Mnożymy {ColorVariable("e", PublicColor)} przez "
                    + $"{ColorVariable("d", PrivateColor)}:\n"
                    + $"{ColorVariable("e", PublicColor)} · {ColorVariable("d", PrivateColor)} = "
                    + $"{ColorVariable(RsaPublicExponent.ToString(), PublicColor)} · "
                    + $"{ColorVariable(RsaPrivateExponent.ToString(), PrivateColor)} = "
                    + $"{ColorVariable(inverseProduct.ToString(), DerivedColor)}\n"
                    + $"Pełna wielokrotność {ColorVariable("φ(n)", DerivedColor)}: "
                    + $"{ColorVariable(rsaTotientForD.ToString(), DerivedColor)} · "
                    + $"{ColorVariable(inverseQuotient.ToString(), DerivedColor)} + 1 = "
                    + $"{ColorVariable(inverseProduct.ToString(), DerivedColor)}\n\n"
                    + $"{ColorVariable(inverseProduct.ToString(), DerivedColor)} − "
                    + $"{ColorVariable((inverseProduct - inverseRemainder).ToString(), DerivedColor)} = "
                    + $"{ColorVariable(inverseRemainder.ToString(), DerivedColor)}. "
                    + $"Po odjęciu pełnych wielokrotności {ColorVariable("φ(n)", DerivedColor)} "
                    + "zostaje reszta 1.\n\n"
                    + $"Dlatego {ColorVariable("d", PrivateColor)} = "
                    + $"{ColorVariable(RsaPrivateExponent.ToString(), PrivateColor)}.");
                break;
            case 5:
                SetStep("Utworzenie pary kluczy",
                    $"Klucz publiczny ({ColorVariable("n", DerivedColor)}, {ColorVariable("e", PublicColor)}) służy do szyfrowania "
                    + "i można go udostępnić. Klucz prywatny "
                    + $"({ColorVariable("n", DerivedColor)}, {ColorVariable("d", PrivateColor)}) służy do odszyfrowywania i trzeba go chronić.",
                    $"Klucz publiczny:\n"
                    + $"({ColorVariable("n", DerivedColor)}, {ColorVariable("e", PublicColor)}) = "
                    + $"({ColorVariable("3233", DerivedColor)}, {ColorVariable(RsaPublicExponent.ToString(), PublicColor)})\n\n"
                    + $"Klucz prywatny:\n"
                    + $"({ColorVariable("n", DerivedColor)}, {ColorVariable("d", PrivateColor)}) = "
                    + $"({ColorVariable("3233", DerivedColor)}, {ColorVariable(RsaPrivateExponent.ToString(), PrivateColor)})\n\n"
                    + $"{ColorVariable("e", PublicColor)} · {ColorVariable("d", PrivateColor)} "
                    + $"≡ 1 (mod {ColorVariable("φ(n)", DerivedColor)}) — warunek z poprzedniego kroku.");
                break;
            case 6:
                SetStep("Przygotowanie wiadomości",
                    $"Kodujemy tekst do bajtów UTF-8. Każdy bajt jest liczbą {ColorVariable("m[i]", MessageColor)} "
                    + $"mniejszą od modułu {ColorVariable("n", DerivedColor)} i będzie szyfrowany osobno.",
                    $"Tekst: {ColorVariable(EscapeRichText(messageInput.text), MessageColor)}\n\n"
                    + $"Znak → bajt(y) UTF-8:\n{FormatUtf8Mapping(messageInput.text)}\n\n"
                    + $"Cała wiadomość jako bajty: {ColorVariable("[" + FormatByteList(plainBytes) + "]", MessageColor)}\n"
                    + $"{ColorVariable("m[i]", MessageColor)} oznacza bajt numer i z tej tablicy.");
                break;
            case 7:
                SetStep("Szyfrowanie wiadomości",
                    $"Nadawca używa publicznych {ColorVariable("e", PublicColor)} i "
                    + $"{ColorVariable("n", DerivedColor)}: każdy bajt {ColorVariable("m[i]", MessageColor)} "
                    + $"daje szyfrogram {ColorVariable("c[i]", DerivedColor)}. „mod {ColorVariable("n", DerivedColor)}” "
                    + $"oznacza resztę z dzielenia przez {ColorVariable("n", DerivedColor)}, więc wynik jest mniejszy od "
                    + $"{ColorVariable("n", DerivedColor)}.",
                    GetRsaEncryptionDetails());
                SetNavigationLabels(encryptedByteCount < plainBytes.Length
                    ? $"Zaszyfruj bajt {encryptedByteCount + 1}"
                    : "Następny krok");
                return;
            case 8:
                SetStep("Odszyfrowywanie wiadomości",
                    $"Odbiorca używa prywatnego {ColorVariable("d", PrivateColor)} oraz "
                    + $"{ColorVariable("n", DerivedColor)}, by z każdego {ColorVariable("c[i]", DerivedColor)} "
                    + $"odzyskać {ColorVariable("m'[i]", SecretColor)}. Działa to dzięki "
                    + $"{ColorVariable("e", PublicColor)} · {ColorVariable("d", PrivateColor)} "
                    + $"≡ 1 (mod {ColorVariable("φ(n)", DerivedColor)}).",
                    GetRsaDecryptionDetails());
                SetNavigationLabels(decryptedByteCount < cipherBytes.Length
                    ? $"Odszyfruj bajt {decryptedByteCount + 1}"
                    : "Następny krok");
                return;
            case 9:
                SetStep("Wynik demonstracji",
                    $"Odzyskane bajty {ColorVariable("m'[i]", SecretColor)} składają się z powrotem na tekst UTF-8.",
                    $"Szyfrogram (bajty): {ColorVariable(FormatIntList(cipherBytes), DerivedColor)}\n\n"
                    + $"Odszyfrowana wiadomość: {ColorVariable(EscapeRichText(Encoding.UTF8.GetString(recoveredBytes)), SecretColor)}");
                break;
            default:
                throw new InvalidOperationException($"Unknown RSA step: {currentStep}.");
        }

        SetNavigationLabels(currentStep == 9 ? "Od początku" : "Następny krok");
    }

    private string GetRsaEncryptionDetails()
    {
        if (encryptedByteCount == 0)
        {
            return $"Wiadomość ma {plainBytes.Length} bajtów.\n\n"
                + $"Następny bajt: {ColorVariable(plainBytes[0].ToString(), MessageColor)}\n"
                + $"Dla {ColorVariable("m[1]", MessageColor)} obliczymy {ColorVariable("c[1]", DerivedColor)} = "
                + $"{ColorPower("m[1]", "e", MessageColor, PublicColor)} mod {ColorVariable("n", DerivedColor)}.\n\n"
                + "Kliknij przycisk, aby wykonać jedno obliczenie.";
        }

        int index = encryptedByteCount - 1;
        return $"Bajt {index + 1} z {plainBytes.Length}:\n"
            + $"{ColorVariable($"m[{index + 1}]", MessageColor)} = {ColorVariable(plainBytes[index].ToString(), MessageColor)}\n"
            + $"{ColorVariable($"c[{index + 1}]", DerivedColor)} = "
            + $"{ColorPower($"m[{index + 1}]", "e", MessageColor, PublicColor)}"
            + $" mod {ColorVariable("n", DerivedColor)} = "
            + $"{ColorPower(plainBytes[index].ToString(), RsaPublicExponent.ToString(), MessageColor, PublicColor)}"
            + " mod "
            + ColorVariable("3233", DerivedColor)
            + $" = {ColorVariable(cipherBytes[index].ToString(), DerivedColor)}\n\n"
            + $"Do tej pory zaszyfrowano: {ColorVariable(FormatIntList(cipherBytes, encryptedByteCount), DerivedColor)}";
    }

    private string GetRsaDecryptionDetails()
    {
        if (decryptedByteCount == 0)
        {
            return $"Szyfrogram ma {cipherBytes.Length} bajtów.\n\n"
                + $"{ColorVariable("c[1]", DerivedColor)} = {ColorVariable(cipherBytes[0].ToString(), DerivedColor)}\n"
                + $"Obliczymy {ColorVariable("m'[1]", SecretColor)} = "
                + $"{ColorPower("c[1]", "d", DerivedColor, PrivateColor)} mod {ColorVariable("n", DerivedColor)}.\n\n"
                + "Kliknij przycisk, aby odzyskać jeden bajt.";
        }

        int index = decryptedByteCount - 1;
        return $"Bajt {index + 1} z {cipherBytes.Length}:\n"
            + $"{ColorVariable($"c[{index + 1}]", DerivedColor)} = {ColorVariable(cipherBytes[index].ToString(), DerivedColor)}\n"
            + $"{ColorVariable($"m'[{index + 1}]", SecretColor)} = "
            + $"{ColorPower($"c[{index + 1}]", "d", DerivedColor, PrivateColor)}"
            + $" mod {ColorVariable("n", DerivedColor)} = "
            + $"{ColorPower(cipherBytes[index].ToString(), RsaPrivateExponent.ToString(), DerivedColor, PrivateColor)}"
            + " mod "
            + ColorVariable("3233", DerivedColor)
            + $" = {ColorVariable(recoveredBytes[index].ToString(), SecretColor)}\n\n"
            + $"Do tej pory odzyskano: {ColorVariable(FormatByteList(recoveredBytes, decryptedByteCount), SecretColor)}";
    }

    private void ShowDiffieHellmanStep()
    {
        switch (currentStep)
        {
            case 1:
                SetStep("Parametry publiczne",
                    $"Zaczynamy od publicznych {ColorVariable("p", PublicColor)} i "
                    + $"{ColorVariable("g", PublicColor)}. Obie strony mogą je znać.",
                    $"{ColorVariable("p", PublicColor)} = {ColorVariable(DiffieHellmanPrime.ToString(), PublicColor)}  "
                    + $"<color=#C4D0D2>— moduł: wszystkie potęgi redukujemy modulo {ColorVariable("p", PublicColor)}</color>\n"
                    + $"{ColorVariable("g", PublicColor)} = {ColorVariable(DiffieHellmanGenerator.ToString(), PublicColor)}  "
                    + "<color=#C4D0D2>— generator, z którego tworzymy wartości publiczne</color>\n\n"
                    + $"<color=#C4D0D2>Uwaga: {ColorVariable("a", PrivateColor)} i "
                    + $"{ColorVariable("b", PrivateColor)} w panelu są widoczne tylko w tej demonstracji.</color>");
                break;
            case 2:
                SetStep("Sekrety uczestników",
                    $"Alicja wybiera prywatne {ColorVariable("a", PrivateColor)}, a Bob prywatne "
                    + $"{ColorVariable("b", PrivateColor)}. Nie wysyłają tych wartości drugiej stronie.",
                    $"Alicja: {ColorVariable("a", PrivateColor)} = {ColorVariable(AlicePrivateExponent.ToString(), PrivateColor)}\n"
                    + $"Bob: {ColorVariable("b", PrivateColor)} = {ColorVariable(BobPrivateExponent.ToString(), PrivateColor)}\n\n"
                    + "<color=#C4D0D2>Dla nauki pokazujemy obie liczby obok siebie.</color>");
                break;
            case 3:
                alicePublicValue = BigInteger.ModPow(DiffieHellmanGenerator, AlicePrivateExponent, DiffieHellmanPrime);
                SetStep("Wartość publiczna Alicji",
                    $"Alicja oblicza {ColorVariable("A", PublicColor)} z publicznego "
                    + $"{ColorVariable("g", PublicColor)} i swojego sekretnego {ColorVariable("a", PrivateColor)}.",
                    $"{ColorVariable("A", PublicColor)} = {ColorVariable("g", PublicColor)}"
                    + $"<sup>{ColorVariable("a", PrivateColor)}</sup> mod {ColorVariable("p", PublicColor)}\n"
                    + $"{ColorVariable("A", PublicColor)} = "
                    + $"{ColorPower(DiffieHellmanGenerator.ToString(), AlicePrivateExponent.ToString(), PublicColor, PrivateColor)}"
                    + $" mod {ColorVariable(DiffieHellmanPrime.ToString(), PublicColor)}"
                    + $" = {ColorVariable(alicePublicValue.ToString(), PublicColor)}");
                break;
            case 4:
                bobPublicValue = BigInteger.ModPow(DiffieHellmanGenerator, BobPrivateExponent, DiffieHellmanPrime);
                SetStep("Wartość publiczna Boba",
                    $"Bob oblicza {ColorVariable("B", PublicColor)} z publicznego "
                    + $"{ColorVariable("g", PublicColor)} i swojego sekretnego {ColorVariable("b", PrivateColor)}.",
                    $"{ColorVariable("B", PublicColor)} = {ColorVariable("g", PublicColor)}"
                    + $"<sup>{ColorVariable("b", PrivateColor)}</sup> mod {ColorVariable("p", PublicColor)}\n"
                    + $"{ColorVariable("B", PublicColor)} = "
                    + $"{ColorPower(DiffieHellmanGenerator.ToString(), BobPrivateExponent.ToString(), PublicColor, PrivateColor)}"
                    + $" mod {ColorVariable(DiffieHellmanPrime.ToString(), PublicColor)}"
                    + $" = {ColorVariable(bobPublicValue.ToString(), PublicColor)}");
                break;
            case 5:
                aliceSharedSecret = BigInteger.ModPow(bobPublicValue, AlicePrivateExponent, DiffieHellmanPrime);
                SetStep("Sekret obliczony przez Alicję",
                    $"Alicja używa otrzymanego {ColorVariable("B", PublicColor)} i własnego "
                    + $"{ColorVariable("a", PrivateColor)}; jej wynik to wspólny sekret.",
                    $"{ColorVariable("sA", SecretColor)} = {ColorVariable("B", PublicColor)}"
                    + $"<sup>{ColorVariable("a", PrivateColor)}</sup> mod {ColorVariable("p", PublicColor)}\n"
                    + $"{ColorVariable("sA", SecretColor)} = "
                    + $"{ColorPower(bobPublicValue.ToString(), AlicePrivateExponent.ToString(), PublicColor, PrivateColor)}"
                    + $" mod {ColorVariable(DiffieHellmanPrime.ToString(), PublicColor)}"
                    + $" = {ColorVariable(aliceSharedSecret.ToString(), SecretColor)}");
                break;
            case 6:
                bobSharedSecret = BigInteger.ModPow(alicePublicValue, BobPrivateExponent, DiffieHellmanPrime);
                SetStep("Sekret obliczony przez Boba",
                    $"Bob używa otrzymanego {ColorVariable("A", PublicColor)} i własnego "
                    + $"{ColorVariable("b", PrivateColor)}; również uzyskuje wspólny sekret.",
                    $"{ColorVariable("sB", SecretColor)} = {ColorVariable("A", PublicColor)}"
                    + $"<sup>{ColorVariable("b", PrivateColor)}</sup> mod {ColorVariable("p", PublicColor)}\n"
                    + $"{ColorVariable("sB", SecretColor)} = "
                    + $"{ColorPower(alicePublicValue.ToString(), BobPrivateExponent.ToString(), PublicColor, PrivateColor)}"
                    + $" mod {ColorVariable(DiffieHellmanPrime.ToString(), PublicColor)}"
                    + $" = {ColorVariable(bobSharedSecret.ToString(), SecretColor)}");
                break;
            case 7:
                if (aliceSharedSecret != bobSharedSecret)
                {
                    throw new InvalidOperationException("Diffie–Hellman participants computed different shared secrets.");
                }

                SetStep("Wspólny sekret",
                    $"Obie strony uzyskują tę samą wartość: {ColorPower("g", "ab", PublicColor, PrivateColor)} "
                    + $"mod {ColorVariable("p", PublicColor)}; prywatne {ColorVariable("a", PrivateColor)} "
                    + $"i {ColorVariable("b", PrivateColor)} nie są wysyłane.",
                    $"({ColorPower("g", "b", PublicColor, PrivateColor)})"
                    + $"<sup>{ColorVariable("a", PrivateColor)}</sup> ≡ "
                    + $"{ColorPower("g", "ab", PublicColor, PrivateColor)} ≡ "
                    + $"({ColorPower("g", "a", PublicColor, PrivateColor)})"
                    + $"<sup>{ColorVariable("b", PrivateColor)}</sup> "
                    + $"(mod {ColorVariable("p", PublicColor)})\n\n"
                    + $"{ColorVariable("sA", SecretColor)} = {ColorVariable(aliceSharedSecret.ToString(), SecretColor)}\n"
                    + $"{ColorVariable("sB", SecretColor)} = {ColorVariable(bobSharedSecret.ToString(), SecretColor)}\n\n"
                    + $"Ponieważ {ColorVariable("sA", SecretColor)} = {ColorVariable("sB", SecretColor)}, "
                    + $"wspólny sekret to {ColorVariable(aliceSharedSecret.ToString(), SecretColor)}.");
                break;
            default:
                throw new InvalidOperationException($"Unknown Diffie–Hellman step: {currentStep}.");
        }

        SetNavigationLabels(currentStep == 7 ? "Od początku" : "Następny krok");
    }

    private void SetStep(string title, string description, string body)
    {
        string algorithmName = selectedAlgorithm == Algorithm.Rsa ? "RSA" : "Diffie–Hellman";
        int totalSteps = selectedAlgorithm == Algorithm.Rsa ? 9 : 7;
        stepCounter.text = $"{algorithmName} · Krok {currentStep} / {totalSteps}";
        stepTitle.text = title;
        stepTitle.richText = true;
        stepDescription.text = description;
        stepDescription.richText = true;
        stepBody.text = body;
        UpdateVariablePanel();
    }

    private void UpdateVariablePanel()
    {
        variablesText.text = selectedAlgorithm == Algorithm.Rsa
            ? BuildRsaVariables()
            : BuildDiffieHellmanVariables();
    }

    private string BuildRsaVariables()
    {
        StringBuilder values = new StringBuilder();
        values.AppendLine(VariableLine("p", RsaPrimeP.ToString(), "wybrana liczba pierwsza", ChosenColor));
        values.AppendLine(VariableLine("q", RsaPrimeQ.ToString(), "wybrana liczba pierwsza", ChosenColor));
        values.AppendLine(VariableLine("n", "3233",
            $"{ColorVariable("p", ChosenColor)} × {ColorVariable("q", ChosenColor)}", DerivedColor));
        values.AppendLine(VariableLine("φ(n)", "3120",
            $"({ColorVariable("p", ChosenColor)} − 1) × ({ColorVariable("q", ChosenColor)} − 1)", DerivedColor));
        values.AppendLine(VariableLine("e", RsaPublicExponent.ToString(),
            $"publiczny; {ColorVariable("NWD", DerivedColor)}({ColorVariable("e", PublicColor)}, "
            + $"{ColorVariable("φ(n)", DerivedColor)}) = 1", PublicColor));
        values.AppendLine(VariableLine("d", RsaPrivateExponent.ToString(),
            $"prywatny; odwrotność {ColorVariable("e", PublicColor)} modulo "
            + $"{ColorVariable("φ(n)", DerivedColor)}", PrivateColor));
        values.AppendLine("<size=75%><color=#C4D0D2>Aktualny bajt:</color></size>");

        int index = GetCurrentRsaByteIndex();
        string plain = index < plainBytes.Length ? plainBytes[index].ToString() : "—";
        string cipher = index < encryptedByteCount ? cipherBytes[index].ToString() : "—";
        string recovered = index < decryptedByteCount ? recoveredBytes[index].ToString() : "—";
        string sourceCharacter = GetCharacterForByteIndex(messageInput.text, index);
        string byteOrigin = $"UTF-8 znaku {ColorVariable(EscapeRichText(sourceCharacter), MessageColor)}";
        values.AppendLine(VariableLine($"m[{index + 1}]", plain, byteOrigin, MessageColor));
        values.AppendLine(VariableLine($"c[{index + 1}]", cipher,
            $"{ColorPower("m[i]", "e", MessageColor, PublicColor)} mod {ColorVariable("n", DerivedColor)}",
            DerivedColor));
        values.Append(VariableLine($"m'[{index + 1}]", recovered,
            $"{ColorPower("c[i]", "d", DerivedColor, PrivateColor)} mod {ColorVariable("n", DerivedColor)}",
            SecretColor));
        values.Append(VariableColorLegend());
        return values.ToString();
    }

    private string BuildDiffieHellmanVariables()
    {
        StringBuilder values = new StringBuilder();
        values.AppendLine(VariableLine("p", DiffieHellmanPrime.ToString(), "publiczna liczba pierwsza", PublicColor));
        values.AppendLine(VariableLine("g", DiffieHellmanGenerator.ToString(), "publiczny generator", PublicColor));
        values.AppendLine(VariableLine("a", AlicePrivateExponent.ToString(), "prywatny sekret Alicji", PrivateColor));
        values.AppendLine(VariableLine("b", BobPrivateExponent.ToString(), "prywatny sekret Boba", PrivateColor));
        values.AppendLine(VariableLine("A", FormatIfComputed(alicePublicValue),
            $"{ColorPower("g", "a", PublicColor, PrivateColor)} mod {ColorVariable("p", PublicColor)}",
            PublicColor));
        values.AppendLine(VariableLine("B", FormatIfComputed(bobPublicValue),
            $"{ColorPower("g", "b", PublicColor, PrivateColor)} mod {ColorVariable("p", PublicColor)}",
            PublicColor));
        values.AppendLine(VariableLine("sA", FormatIfComputed(aliceSharedSecret),
            $"{ColorPower("B", "a", PublicColor, PrivateColor)} mod {ColorVariable("p", PublicColor)}",
            SecretColor));
        values.Append(VariableLine("sB", FormatIfComputed(bobSharedSecret),
            $"{ColorPower("A", "b", PublicColor, PrivateColor)} mod {ColorVariable("p", PublicColor)}",
            SecretColor));
        values.Append(VariableColorLegend());
        return values.ToString();
    }

    private static string VariableColorLegend()
    {
        return "\n<size=70%>Kolory: " + ColorVariable("wybrane", ChosenColor) + " · "
            + ColorVariable("wyliczone", DerivedColor) + "\n"
            + ColorVariable("publiczne", PublicColor) + " · "
            + ColorVariable("prywatne", PrivateColor) + " · "
            + ColorVariable("bajty", MessageColor) + " · "
            + ColorVariable("sekret", SecretColor) + "</size>";
    }

    private int GetCurrentRsaByteIndex()
    {
        if (plainBytes.Length == 0)
        {
            return 0;
        }

        if (currentStep == 8 || currentStep == 9)
        {
            return Mathf.Clamp(decryptedByteCount > 0 ? decryptedByteCount - 1 : 0, 0, plainBytes.Length - 1);
        }

        return Mathf.Clamp(encryptedByteCount > 0 ? encryptedByteCount - 1 : 0, 0, plainBytes.Length - 1);
    }

    private static string VariableLine(string name, string value, string origin, string color)
    {
        return $"{ColorVariable(name, color)} = {ColorVariable(value, color)} "
            + $"<size=75%><color={OriginColor}>← {origin}</color></size>";
    }

    private static string FormatIfComputed(BigInteger value)
    {
        return value == BigInteger.Zero ? "—" : value.ToString();
    }

    private static string ColorVariable(string value, string color)
    {
        return $"<color={color}><b>{value}</b></color>";
    }

    private static string ColorPower(string baseValue, string exponent, string baseColor, string exponentColor)
    {
        return $"{ColorVariable(baseValue, baseColor)}<sup>{ColorVariable(exponent, exponentColor)}</sup>";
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
            mapping.Append(ColorVariable($"[{EscapeRichText(character)}]", MessageColor));
            mapping.Append(" → ");
            mapping.Append(ColorVariable($"[{FormatByteList(bytes)}]", MessageColor));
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

    private static string EscapeRichText(string value)
    {
        return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private void SetNavigationLabels(string nextLabel)
    {
        previousButton.interactable = true;
        SetButtonLabel(nextButton, nextLabel);
    }

    private void NextStep()
    {
        if (selectedAlgorithm == Algorithm.Rsa)
        {
            if (currentStep == 7 && encryptedByteCount < plainBytes.Length)
            {
                int index = encryptedByteCount;
                cipherBytes[index] = (int)BigInteger.ModPow(plainBytes[index], RsaPublicExponent, 3233);
                encryptedByteCount++;
                ShowStep();
                return;
            }

            if (currentStep == 8 && decryptedByteCount < cipherBytes.Length)
            {
                int index = decryptedByteCount;
                recoveredBytes[index] = (byte)BigInteger.ModPow(cipherBytes[index], RsaPrivateExponent, 3233);
                decryptedByteCount++;
                ShowStep();
                return;
            }
        }

        int totalSteps = selectedAlgorithm == Algorithm.Rsa ? 9 : 7;
        if (currentStep >= totalSteps)
        {
            ShowIntro();
            return;
        }

        currentStep++;
        if (selectedAlgorithm == Algorithm.Rsa && currentStep == 7)
        {
            encryptedByteCount = 0;
        }
        else if (selectedAlgorithm == Algorithm.Rsa && currentStep == 8)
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

    private void ReturnToMenu()
    {
        const string menuScene = "ScenaWyboruAlgorytmu";
        if (!Application.CanStreamedLevelBeLoaded(menuScene))
        {
            Debug.LogError($"Scene '{menuScene}' is not included in the build settings.", this);
            return;
        }

        SceneManager.LoadScene(menuScene);
    }

    private TMP_InputField CreateInput(Transform parent, Vector2 min, Vector2 max, string placeholderText, string initialText)
    {
        RectTransform rect = CreateRect("MessageInput", parent, min, max, Vector2.zero, Vector2.zero);
        Image background = AddImage(rect.gameObject, Color.white, true);
        TMP_InputField input = rect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.characterLimit = 20;
        input.lineType = TMP_InputField.LineType.SingleLine;

        RectTransform textRect = CreateRect("Text", rect, Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
        TMP_Text text = AddText(textRect, initialText, 18, BackgroundColor, TextAlignmentOptions.Left);
        text.enableWordWrapping = false;

        RectTransform placeholderRect = CreateRect("Placeholder", rect, Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
        TMP_Text placeholder = AddText(placeholderRect, placeholderText, 18, new Color(0.45f, 0.45f, 0.45f, 1f),
            TextAlignmentOptions.Left);
        placeholder.fontStyle = FontStyles.Italic;

        input.textViewport = rect;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.text = initialText;
        return input;
    }

    private Button CreateButton(Transform parent, string name, string label, float fontSize, Color color,
        Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = CreateRect(name, parent, min, max, Vector2.zero, Vector2.zero);
        Image image = AddImage(rect.gameObject, color, true);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        CreateText(rect, "Label", label, fontSize, TextColor, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        return button;
    }

    private TMP_Text CreateText(Transform parent, string name, string value, float size, Color color,
        TextAlignmentOptions alignment, Vector2 min, Vector2 max)
    {
        RectTransform rect = CreateRect(name, parent, min, max, new Vector2(10, 5), new Vector2(-10, -5));
        return AddText(rect, value, size, color, alignment);
    }

    private TMP_Text AddText(RectTransform rect, string value, float size, Color color, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private static void SetButtonLabel(Button button, string value)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label == null)
        {
            throw new InvalidOperationException($"Button '{button.name}' is missing its label.");
        }

        label.text = value;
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

    private static RectTransform CreateRect(string name, Transform parent, Vector2 min, Vector2 max,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private static Image AddImage(GameObject gameObject, Color color, bool raycastTarget = false)
    {
        Image image = gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }
}
