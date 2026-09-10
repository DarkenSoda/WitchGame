using System;
using System.Collections;
using LitMotion;
using LitMotion.Extensions;
using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Utilities.SceneUtilities;
using WitchGame.Managers;
using StarterAssets;

namespace UI
{
    public class EndScreenUI : MonoBehaviour
    {
        private const float DEFAULT_FADE_DURATION = 0.35f;

        [Header("UI Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Text Displays (Optional)")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private string defaultTitle = "GAME OVER";
        [SerializeField] private TextMeshProUGUI waveReachedText;
        [SerializeField] private string waveReachedFormat = "Wave Reached: {0}";
        [SerializeField] private TextMeshProUGUI ghostsKilledText;
        [SerializeField] private string ghostsKilledFormat = "Ghosts Banished: {0}";

        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private int mainMenuSceneIndex = 0;
        [SerializeField] private bool useSceneIndexForMenu = false;

        [Header("Behavior Settings")]
        [SerializeField] private bool autoListenToWitchDeath = true;
        [SerializeField] private float showDelayAfterDeath = 0.0f;
        [SerializeField] private bool pauseTimeOnShow = true;
        [SerializeField] private float fadeDuration = DEFAULT_FADE_DURATION;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip showSound;
        [SerializeField] private AudioClip buttonClickSound;

        [Header("Source References (Optional)")]
        [SerializeField] private WitchHealth witchHealth;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private StarterAssetsInputs starterAssetsInputs;

        private MotionHandle fadeMotionHandle;
        private Coroutine delayedShowCoroutine;
        private bool isShown = false;

        public bool IsShown => isShown;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                TryGetComponent(out canvasGroup);
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponentInChildren<CanvasGroup>(true);
            }

            SetupButtons();
            FindDependencies();
        }

        private void Start()
        {
            HideImmediate();
        }

        private void OnEnable()
        {
            FindDependencies();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            CancelActiveCoroutinesAndMotions();
        }

        private void Update()
        {
            if (witchHealth == null)
            {
                FindDependencies();
                SubscribeEvents();
            }
            else if (autoListenToWitchDeath && witchHealth.IsDead && !isShown && delayedShowCoroutine == null)
            {
                HandleWitchDeath();
            }
        }

        private void OnDestroy()
        {
            CleanupButtons();
            CancelActiveCoroutinesAndMotions();
        }

        [ContextMenu("Test Show End Screen")]
        public void Show()
        {
            Show(null);
        }
        private async void SavePlayerData()
        {
            Debug.Log("Saving player data to leaderboard...");
            int score = waveManager != null ? waveManager.TotalGhostsKilled : 0;
            int wave = waveManager != null ? waveManager.CurrentWaveIndex + 1 : 0;

            try
            {
                await LeaderboardUIController.Instance.SubmitScoreAsync(wave);
                Debug.Log($"Player data saved: Wave {wave}, Score {score}");
            }
            catch (Exception e)
            {
                Debug.LogError("Error saving player data: " + e.Message);
            }

        }

        public void Show(string customTitle)
        {
            if (isShown)
            {
                return;
            }

            isShown = true;

            if (canvasGroup != null)
            {
                canvasGroup.gameObject.SetActive(true);
            }

            UpdateDisplayStats(customTitle);
            UnlockCursor();
            PlayAudio(showSound);

            SetCanvasState(true, true);

            AnimateFade(1f, () =>
            {
                if (pauseTimeOnShow)
                {
                    Time.timeScale = 0f;
                }
            });

            if (pauseTimeOnShow)
            {
                Time.timeScale = 0f;
            }
        }

        public void Hide()
        {
            if (!isShown)
            {
                return;
            }

            isShown = false;
            RestoreTimeScale();
            SetCanvasState(false, false);

            AnimateFade(0f, () =>
            {
                SetCanvasState(false, false);
            });
        }

        public void SetWaveManager(WaveManager manager)
        {
            waveManager = manager;
        }

        private void SetupButtons()
        {
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void CleanupButtons()
        {
            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(OnRetryClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
            }
        }

        private void FindDependencies()
        {
            if (witchHealth == null)
            {
                witchHealth = FindFirstObjectByType<WitchHealth>();
            }

            if (waveManager == null)
            {
                waveManager = FindFirstObjectByType<WaveManager>();
            }

            if (starterAssetsInputs == null)
            {
                starterAssetsInputs = FindFirstObjectByType<StarterAssetsInputs>();
            }
        }

        private void SubscribeEvents()
        {
            if (!autoListenToWitchDeath || witchHealth == null)
            {
                return;
            }

            witchHealth.OnWitchDeath -= HandleWitchDeath;
            witchHealth.OnWitchDeath += HandleWitchDeath;
        }

        private void UnsubscribeEvents()
        {
            if (witchHealth != null)
            {
                witchHealth.OnWitchDeath -= HandleWitchDeath;
            }
        }

        private void HandleWitchDeath()
        {
            Debug.Log("Witch has died. Handling end screen display...");
            if (isShown)
            {
                return;
            }

            SavePlayerData();
            if (showDelayAfterDeath > 0f)
            {
                if (delayedShowCoroutine != null)
                {
                    StopCoroutine(delayedShowCoroutine);
                }

                delayedShowCoroutine = StartCoroutine(DelayedShowRoutine(showDelayAfterDeath));
                return;
            }
            Show();
        }

        private IEnumerator DelayedShowRoutine(float delaySeconds)
        {
            yield return new WaitForSecondsRealtime(delaySeconds);
            delayedShowCoroutine = null;
            Show();
        }

        private void UpdateDisplayStats(string customTitle)
        {
            if (titleText != null)
            {
                titleText.text = !string.IsNullOrEmpty(customTitle) ? customTitle : defaultTitle;
            }

            if (waveReachedText != null && waveManager != null)
            {
                waveReachedText.text = string.Format(waveReachedFormat, waveManager.CurrentWaveIndex + 1);
            }

            if (ghostsKilledText != null && waveManager != null)
            {
                ghostsKilledText.text = string.Format(ghostsKilledFormat, waveManager.TotalGhostsKilled);
            }
        }

        private void OnRetryClicked()
        {
            PlayAudio(buttonClickSound);
            RestoreTimeScale();

            int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
            LoadScene(currentSceneIndex);
        }

        private void OnMainMenuClicked()
        {
            PlayAudio(buttonClickSound);
            RestoreTimeScale();

            if (useSceneIndexForMenu)
            {
                LoadScene(mainMenuSceneIndex);
            }
            else
            {
                LoadSceneByName(mainMenuSceneName);
            }
        }

        private void LoadScene(int sceneIndex)
        {
            if (ScreenTransition.Instance != null)
            {
                ScreenTransition.Instance.FadeOut(() =>
                {
                    SceneManager.LoadScene(sceneIndex);
                    ScreenTransition.Instance.FadeIn(null);
                });
                return;
            }

            SceneManager.LoadScene(sceneIndex);
        }

        private void LoadSceneByName(string sceneName)
        {
            if (ScreenTransition.Instance != null)
            {
                ScreenTransition.Instance.FadeOut(() =>
                {
                    SceneManager.LoadScene(sceneName);
                    ScreenTransition.Instance.FadeIn(null);
                });
                return;
            }

            SceneManager.LoadScene(sceneName);
        }

        private void AnimateFade(float targetAlpha, Action onComplete = null)
        {
            if (canvasGroup == null)
            {
                onComplete?.Invoke();
                return;
            }

            if (fadeMotionHandle.IsActive())
            {
                fadeMotionHandle.Cancel();
            }

            if (fadeDuration <= 0f)
            {
                canvasGroup.alpha = targetAlpha;
                onComplete?.Invoke();
                return;
            }

            fadeMotionHandle = LMotion.Create(canvasGroup.alpha, targetAlpha, fadeDuration)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    onComplete?.Invoke();
                })
                .Bind(alpha =>
                {
                    if (canvasGroup != null)
                    {
                        canvasGroup.alpha = alpha;
                    }
                });
        }

        private void HideImmediate()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                SetCanvasState(false, false);
            }

            isShown = false;
        }

        private void SetCanvasState(bool interactable, bool blocksRaycasts)
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.interactable = interactable;
            canvasGroup.blocksRaycasts = blocksRaycasts;
        }

        private void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (starterAssetsInputs != null)
            {
                starterAssetsInputs.SetCursorLocked(false);
            }
        }

        private void RestoreTimeScale()
        {
            Time.timeScale = 1f;
        }

        private void PlayAudio(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFXClip(clip);
            }
        }

        private void CancelActiveCoroutinesAndMotions()
        {
            if (delayedShowCoroutine != null)
            {
                StopCoroutine(delayedShowCoroutine);
                delayedShowCoroutine = null;
            }

            if (fadeMotionHandle.IsActive())
            {
                fadeMotionHandle.Cancel();
            }
        }
    }
}
