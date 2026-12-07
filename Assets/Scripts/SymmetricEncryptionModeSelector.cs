using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SymmetricEncryptionModeSelector : MonoBehaviour
{
    [SerializeField] private Button blockButton;
    [SerializeField] private Button streamButton;
    [SerializeField] private TMP_Text blockButtonLabel;
    [SerializeField] private TMP_Text streamButtonLabel;
    [SerializeField] private TMP_Text blockDescription;
    [SerializeField] private TMP_Text streamDescription;
    [SerializeField] private TMP_Text modeTitle;
    [SerializeField] private TMP_Text blockModeTitle;
    [SerializeField] private TMP_Text streamModeTitle;
    [SerializeField] private SymmetricEncryptionDemo encryptionDemo;
    [SerializeField] private Color selectedButtonColor = new Color(0.55f, 0.43f, 0.32f, 1f);
    [SerializeField] private Color selectedButtonLabelColor = new Color(1f, 0.9333334f, 0.85098046f, 1f);
    [SerializeField] private Color modeTitleColor = new Color(0.10196079f, 0.29803923f, 0.34901962f, 1f);

    private Color blockButtonLabelDefaultColor;
    private Color streamButtonLabelDefaultColor;
    private string blockTitleText = string.Empty;
    private string streamTitleText = string.Empty;

    private void Awake()
    {
        if (blockButton == null || streamButton == null || blockButtonLabel == null || streamButtonLabel == null ||
            blockDescription == null || streamDescription == null || modeTitle == null || encryptionDemo == null)
        {
            throw new InvalidOperationException($"{nameof(SymmetricEncryptionModeSelector)} is missing a button, label, description, title, or demo reference.");
        }

        blockButtonLabelDefaultColor = blockButtonLabel.color;
        streamButtonLabelDefaultColor = streamButtonLabel.color;
        CaptureModeTitlesFromScene();

        blockButton.onClick.AddListener(SelectBlockMode);
        streamButton.onClick.AddListener(SelectStreamMode);

        SelectBlockMode();
    }

    private void CaptureModeTitlesFromScene()
    {
        // Titles live in the scene TMP components — never hardcode Polish here.
        blockTitleText = blockModeTitle != null ? blockModeTitle.text : modeTitle.text;
        streamTitleText = streamModeTitle != null
            ? streamModeTitle.text
            : (streamButtonLabel != null ? streamButtonLabel.text : modeTitle.text);

        if (blockModeTitle != null && blockModeTitle != modeTitle)
        {
            blockModeTitle.gameObject.SetActive(false);
        }

        if (streamModeTitle != null && streamModeTitle != modeTitle)
        {
            streamModeTitle.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (blockButton != null)
        {
            blockButton.onClick.RemoveListener(SelectBlockMode);
        }

        if (streamButton != null)
        {
            streamButton.onClick.RemoveListener(SelectStreamMode);
        }
    }

    private void SelectBlockMode()
    {
        SetSelectedMode(isBlockMode: true);
    }

    private void SelectStreamMode()
    {
        SetSelectedMode(isBlockMode: false);
    }

    private void SetSelectedMode(bool isBlockMode)
    {
        blockDescription.gameObject.SetActive(isBlockMode);
        streamDescription.gameObject.SetActive(!isBlockMode);
        modeTitle.text = isBlockMode ? blockTitleText : streamTitleText;
        modeTitle.color = modeTitleColor;
        encryptionDemo.SetMode(isBlockMode);

        SetButtonSelected(blockButton, isBlockMode);
        SetButtonSelected(streamButton, !isBlockMode);
        blockButtonLabel.color = isBlockMode ? selectedButtonLabelColor : blockButtonLabelDefaultColor;
        streamButtonLabel.color = isBlockMode ? streamButtonLabelDefaultColor : selectedButtonLabelColor;
    }

    private void SetButtonSelected(Button button, bool isSelected)
    {
        ColorBlock colors = button.colors;
        colors.disabledColor = selectedButtonColor;
        button.colors = colors;
        button.interactable = !isSelected;
    }
}
