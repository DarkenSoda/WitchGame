using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MenuBase
{
    [Header("Tab Buttons")]
    [SerializeField] private Button displayTabButton;
    [SerializeField] private Button audioTabButton;
    [SerializeField] private Button controlsTabButton;

    [Header("Tab Menus")]
    [SerializeField] private DisplayMenu displayMenu;
    [SerializeField] private AudioMenu audioMenu;
    [SerializeField] private ControlsMenu controlsMenu;

    public DisplayMenu DisplayMenu => displayMenu;
    public AudioMenu AudioMenu => audioMenu;
    public ControlsMenu ControlsMenu => controlsMenu;

    protected override void Awake()
    {
        base.Awake();

        if (displayTabButton != null)
            displayTabButton.onClick.AddListener(() => UIManager.Instance.OpenMenu(displayMenu));

        if (audioTabButton != null)
            audioTabButton.onClick.AddListener(() => UIManager.Instance.OpenMenu(audioMenu));

        if (controlsTabButton != null)
            controlsTabButton.onClick.AddListener(() => UIManager.Instance.OpenMenu(controlsMenu));
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (displayTabButton != null)
            displayTabButton.onClick.RemoveAllListeners();

        if (audioTabButton != null)
            audioTabButton.onClick.RemoveAllListeners();

        if (controlsTabButton != null)
            controlsTabButton.onClick.RemoveAllListeners();
    }
}

