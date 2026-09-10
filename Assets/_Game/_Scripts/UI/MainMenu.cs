using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MenuBase
{
    [Header("Main Menu Buttons")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button exitButton;
    

    public Button NewGameButton => newGameButton;
    public Button SettingsButton => settingsButton;
    public Button LeaderboardButton => leaderboardButton;
    public Button ExitButton => exitButton;

    protected override void Awake()
    {
        base.Awake();

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnExitClicked);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(OnExitClicked);
        }
    }

    public override void Show()
    {
        base.Show();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
