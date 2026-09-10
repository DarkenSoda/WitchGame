using System.Collections.Generic;
using UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utilities.SceneUtilities;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Menus")]
    [SerializeField] private MainMenu mainMenu;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private LeaderboardMenu leaderboardMenu;
    [SerializeField] private IntroSlideshow introSlideshow;

    [Header("Menu Visuals")]
    [SerializeField] private GameObject menuBackground;

    [Header("First Scene")]
    [SerializeField] private int firstScene = 1;


    private Stack<IMenu> menuStack = new Stack<IMenu>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        InitializeMenus();
    }

    private void InitializeMenus()
    {
        RegisterMenu(mainMenu);
        RegisterMenu(leaderboardMenu);
        RegisterMenu(settingsMenu);

        if (settingsMenu != null)
        {
            RegisterMenu(settingsMenu.DisplayMenu);
            RegisterMenu(settingsMenu.AudioMenu);
            RegisterMenu(settingsMenu.ControlsMenu);
        }

        if (mainMenu != null)
        {
            if (mainMenu.NewGameButton != null)
                mainMenu.NewGameButton.onClick.AddListener(OnNewGameClicked);

            if (mainMenu.SettingsButton != null)
                mainMenu.SettingsButton.onClick.AddListener(() => OpenMenu(settingsMenu));

            if (mainMenu.LeaderboardButton != null)
                mainMenu.LeaderboardButton.onClick.AddListener(() => OpenMenu(leaderboardMenu));

            mainMenu.Show();
            menuStack.Push(mainMenu);
        }
    }

    private void RegisterMenu(IMenu menu)
    {
        if (menu == null) return;

        menu.Hide();
        menu.OnBackPressed += GoBack;
    }

    // private void Update()
    // {
    //     if (Input.GetKeyDown(KeyCode.Escape))
    //     {
    //         GoBack();
    //     }
    // }

    public void OpenMenu(IMenu menu)
    {
        if (menu == null) return;

        if (menuStack.Count > 0)
        {
            menuStack.Peek().Hide();
        }

        menuStack.Push(menu);
        menu.Show();
    }

    public void GoBack()
    {
        if (menuStack.Count <= 1) return;

        var currentMenu = menuStack.Pop();
        currentMenu.Hide();

        menuStack.Peek().Show();
    }

    private void OnNewGameClicked()
    {
        if (introSlideshow != null)
        {
            if (mainMenu != null)
            {
                mainMenu.Hide();
            }

            if (menuBackground != null)
            {
                menuBackground.SetActive(false);
            }

            introSlideshow.PlaySlideshow(LoadGameplayScene);
            return;
        }

        LoadGameplayScene();
    }

    private void LoadGameplayScene()
    {
        if (ScreenTransition.Instance != null)
        {
            ScreenTransition.Instance.FadeOut(() =>
            {
                SceneManager.LoadScene(firstScene);
                ScreenTransition.Instance.FadeIn(null);
            });
        }
        else
        {
            SceneManager.LoadScene(firstScene);
        }
    }

    private void OnDestroy()
    {
        // Cleanup listeners
        if (mainMenu != null)
        {
            mainMenu.OnBackPressed -= GoBack;
            if (mainMenu.NewGameButton != null)
                mainMenu.NewGameButton.onClick.RemoveAllListeners();
            if (mainMenu.SettingsButton != null)
                mainMenu.SettingsButton.onClick.RemoveAllListeners();
        }

        if (settingsMenu != null)
        {
            settingsMenu.OnBackPressed -= GoBack;
            settingsMenu.DisplayMenu.OnBackPressed -= GoBack;
            settingsMenu.AudioMenu.OnBackPressed -= GoBack;
            settingsMenu.ControlsMenu.OnBackPressed -= GoBack;
        }
    }
}
