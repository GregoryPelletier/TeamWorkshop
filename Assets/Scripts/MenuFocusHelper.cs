using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuFocusHelper : MonoBehaviour
{
    [Tooltip("First control to highlight when this panel opens (e.g., Music Volume Slider).")]
    [SerializeField] private Selectable firstSelectedOnOpen;

    [Tooltip("Button to re-select when this panel closes (e.g., OptionsButton or NewGameButton).")]
    [SerializeField] private Selectable returnToOnClose;

    [Tooltip("Optional Back button to invoke when pressing Gamepad B / Circle or Esc.")]
    [SerializeField] private Button backButton;

    [Tooltip("Drag your main menu buttons (New Game, Options, Quit) here so they cannot be selected while Options is open.")]
    [SerializeField] private Selectable[] backgroundControls;

    void OnEnable()
    {
        SetBackgroundInteractable(false);
        StartCoroutine(SelectFirstNextFrame());
    }

    void OnDisable()
    {
        SetBackgroundInteractable(true);

        if (returnToOnClose != null && EventSystem.current != null && returnToOnClose.gameObject.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(null);
            returnToOnClose.Select();
        }
    }

    IEnumerator SelectFirstNextFrame()
    {
        yield return null;
        if (firstSelectedOnOpen != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            firstSelectedOnOpen.Select();
        }
    }

    void SetBackgroundInteractable(bool enabledState)
    {
        if (backgroundControls == null)
        {
            return;
        }
        foreach (Selectable control in backgroundControls)
        {
            if (control != null)
            {
                control.interactable = enabledState;
            }
        }
    }

    void Update()
    {
        if (backButton == null)
        {
            return;
        }

        bool cancelPressed =
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);

        if (cancelPressed)
        {
            backButton.onClick.Invoke();
        }
    }
}