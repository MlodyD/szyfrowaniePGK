using System;
using System.Text;
using TMPro;
using UnityEngine;

public class MessageBinaryDisplay : MonoBehaviour
{
    [SerializeField] private TMP_InputField messageInput;
    [SerializeField] private TMP_Text binaryOutput;

    private string binaryLabel = string.Empty;

    private void Awake()
    {
        if (messageInput == null || binaryOutput == null)
        {
            throw new InvalidOperationException($"{nameof(MessageBinaryDisplay)} is missing an input or output reference.");
        }

        binaryOutput.raycastTarget = false;
        CaptureLabel();
        ClearRepresentation();
    }

    public void ShowCurrentMessage()
    {
        UpdateBinaryRepresentation(messageInput.text);
    }

    public void SetOutput(TMP_Text output)
    {
        if (output == null)
        {
            throw new ArgumentNullException(nameof(output));
        }

        binaryOutput = output;
        binaryOutput.raycastTarget = false;
        CaptureLabel();
        ClearRepresentation();
    }

    public void ClearRepresentation()
    {
        binaryOutput.text = binaryLabel;
    }

    private void CaptureLabel()
    {
        binaryLabel = binaryOutput != null ? binaryOutput.text.TrimEnd('—', '-', ' ', '\n', '\r') : string.Empty;
    }

    private void UpdateBinaryRepresentation(string message)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        StringBuilder bits = new StringBuilder(bytes.Length * 9);

        for (int i = 0; i < bytes.Length; i++)
        {
            if (i > 0)
            {
                bits.Append(' ');
            }

            bits.Append(Convert.ToString(bytes[i], 2).PadLeft(8, '0'));
        }

        if (string.IsNullOrEmpty(binaryLabel))
        {
            binaryOutput.text = bits.ToString();
            return;
        }

        binaryOutput.text = binaryLabel + "\n" + bits;
    }
}
