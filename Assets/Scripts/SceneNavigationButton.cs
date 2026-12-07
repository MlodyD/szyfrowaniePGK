using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class SceneNavigationButton : MonoBehaviour
{
    [SerializeField] private string sceneName;

    private Button button;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            throw new InvalidOperationException($"{nameof(SceneNavigationButton)} needs a target scene name.");
        }

        button = GetComponent<Button>();
        button.onClick.AddListener(LoadTargetScene);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(LoadTargetScene);
        }
    }

    private void LoadTargetScene()
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' is not included in the build settings.", this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
