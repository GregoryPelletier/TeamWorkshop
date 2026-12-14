using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Makes every menu button, slider and toggle feel the same with a mouse, keyboard or controller:
//   - Moving the mouse over a button selects it, so only one button is ever highlighted
//     (before, the mouse and the keyboard could each highlight a different button).
//   - A soft tick plays when a new button is picked, and a click sound when one is pressed.
// It puts itself on every button in every scene, so nothing has to be added by hand.
public class MenuButtonFeel : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerClickHandler, ISubmitHandler
{
    static float quietUntil;   // no tick for the button a menu picks by itself when it opens

    Selectable myControl;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddToEveryControl();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddToEveryControl();
    }

    static void AddToEveryControl()
    {
        quietUntil = Time.unscaledTime + 0.4f;
        Selectable[] allControls = FindObjectsByType<Selectable>(FindObjectsInactive.Include);
        foreach (Selectable oneControl in allControls)
        {
            if (oneControl.GetComponent<MenuButtonFeel>() == null)
            {
                oneControl.gameObject.AddComponent<MenuButtonFeel>();
            }
        }
    }

    void Awake()
    {
        myControl = GetComponent<Selectable>();
    }

    void OnEnable()
    {
        // a panel that just opened picks its first button by itself: stay quiet for that
        quietUntil = Mathf.Max(quietUntil, Time.unscaledTime + 0.15f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (myControl == null || !myControl.IsInteractable() || EventSystem.current == null)
        {
            return;
        }
        if (EventSystem.current.currentSelectedGameObject != gameObject)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (Time.unscaledTime >= quietUntil)
        {
            PlayerMana.PlaySound("MenuHover", 0.45f);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PlayClick();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        PlayClick();
    }

    void PlayClick()
    {
        // sliders make no click (they are dragged, not pressed)
        if (myControl == null || myControl is Slider || !myControl.IsInteractable())
        {
            return;
        }
        PlayerMana.PlaySound("MenuClick", 0.6f);
    }
}
