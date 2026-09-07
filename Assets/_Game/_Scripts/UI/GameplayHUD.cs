using System;
using LitMotion;
using LitMotion.Extensions;
using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WitchGame.Managers;
using StarterAssets;

namespace UI
{
    public class GameplayHUD : MonoBehaviour
    {
        private const float DEFAULT_ANIMATION_DURATION = 0.25f;
        private const float COUNTDOWN_PUNCH_SCALE = 1.3f;
        private const float COUNTDOWN_PUNCH_DURATION = 0.35f;

        [Header("Health Bar")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private float healthLerpDuration = DEFAULT_ANIMATION_DURATION;

        [Header("Wave Display")]
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private string waveFormat = "Wave {0}";

        [Header("Score & Ghost Counters")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private string scoreFormat = "Score: {0}";
        [SerializeField] private TextMeshProUGUI aliveGhostsText;
        [SerializeField] private string aliveGhostsFormat = "Alive: {0}";

        public enum CountdownSpriteOrder
        {
            AutoDetect,
            Descending321,
            Ascending123
        }

        [Header("Countdown Banner")]
        [SerializeField] private CanvasGroup countdownCanvasGroup;
        [SerializeField] private Image countdownImage;
        [SerializeField] private Sprite[] countdownSprites;
        [SerializeField] private CountdownSpriteOrder spriteOrder = CountdownSpriteOrder.AutoDetect;
        [SerializeField] private float countdownFadeDuration = 0.2f;

        [Header("Tutorial Overlay")]
        [SerializeField] private CanvasGroup tutorialCanvasGroup;
        [SerializeField] private Button tutorialStartButton;
        [SerializeField] private bool showTutorialOnStart = true;
        [SerializeField] private bool unlockCursorDuringTutorial = true;
        [SerializeField] private float tutorialFadeDuration = 0.25f;
        [SerializeField] private AudioClip tutorialStartSound;

        [Header("Source References (Optional)")]
        [SerializeField] private WitchHealth witchHealth;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private StarterAssetsInputs starterAssetsInputs;

        private MotionHandle healthBarMotionHandle;
        private MotionHandle countdownMotionHandle;
        private MotionHandle countdownFadeMotionHandle;
        private MotionHandle tutorialFadeMotionHandle;
        private Vector3 initialCountdownImageScale = Vector3.one;

        private void Awake()
        {
            if (countdownImage != null)
            {
                initialCountdownImageScale = countdownImage.transform.localScale;
            }

            if (tutorialStartButton != null)
            {
                tutorialStartButton.onClick.AddListener(OnTutorialStartClicked);
            }

            FindDependencies();
        }

        private void Start()
        {
            InitializeDisplay();

            if (tutorialCanvasGroup != null && showTutorialOnStart)
            {
                SetCursorState(true);
            }
        }

        private void OnEnable()
        {
            FindDependencies();
            SubscribeEvents();
            InitializeDisplay();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            CancelActiveMotions();
        }

        private void OnDestroy()
        {
            if (tutorialStartButton != null)
            {
                tutorialStartButton.onClick.RemoveListener(OnTutorialStartClicked);
            }

            UnsubscribeEvents();
            CancelActiveMotions();
        }

        public void SetHealthFill(float fillAmount, bool animate = true)
        {
            fillAmount = Mathf.Clamp01(fillAmount);

            if (healthFillImage != null)
            {
                if (animate && healthLerpDuration > 0f)
                {
                    if (healthBarMotionHandle.IsActive())
                    {
                        healthBarMotionHandle.Cancel();
                    }

                    healthBarMotionHandle = LMotion.Create(healthFillImage.fillAmount, fillAmount, healthLerpDuration)
                        .WithEase(Ease.OutQuad)
                        .Bind(fill => healthFillImage.fillAmount = fill);
                }
                else
                {
                    healthFillImage.fillAmount = fillAmount;
                }
            }
        }

        public void SetHealthValues(float currentHealth, float maxHealth, bool animate = true)
        {
            float fill = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
            SetHealthFill(fill, animate);
        }

        public void SetWitchHealth(WitchHealth health)
        {
            if (witchHealth != null)
            {
                witchHealth.OnHealthChanged -= HandleWitchHealthChanged;
            }

            witchHealth = health;

            if (witchHealth != null && isActiveAndEnabled)
            {
                witchHealth.OnHealthChanged += HandleWitchHealthChanged;
                SetHealthValues(witchHealth.CurrentHealth, witchHealth.MaxHealth, false);
            }
        }

        public void SetWaveManager(WaveManager manager)
        {
            if (waveManager != null)
            {
                UnsubscribeWaveManagerEvents();
            }

            waveManager = manager;

            if (waveManager != null && isActiveAndEnabled)
            {
                SubscribeWaveManagerEvents();
                UpdateWaveDisplay(waveManager.CurrentWaveIndex);
                UpdateScoreDisplay(waveManager.TotalGhostsKilled);
                UpdateAliveGhostsDisplay(waveManager.CurrentAliveGhosts);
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
            if (witchHealth != null)
            {
                witchHealth.OnHealthChanged -= HandleWitchHealthChanged;
                witchHealth.OnHealthChanged += HandleWitchHealthChanged;
            }

            SubscribeWaveManagerEvents();
        }

        private void SubscribeWaveManagerEvents()
        {
            if (waveManager == null) return;

            waveManager.OnWaveStarted -= HandleWaveStarted;
            waveManager.OnWaveStarted += HandleWaveStarted;

            waveManager.OnGhostCountChanged -= HandleGhostCountChanged;
            waveManager.OnGhostCountChanged += HandleGhostCountChanged;

            waveManager.OnGhostKilled -= HandleGhostKilled;
            waveManager.OnGhostKilled += HandleGhostKilled;

            waveManager.OnWaveCountdownTick -= HandleWaveCountdownTick;
            waveManager.OnWaveCountdownTick += HandleWaveCountdownTick;

            waveManager.OnWaveCountdownFinished -= HandleWaveCountdownFinished;
            waveManager.OnWaveCountdownFinished += HandleWaveCountdownFinished;
        }

        private void UnsubscribeEvents()
        {
            if (witchHealth != null)
            {
                witchHealth.OnHealthChanged -= HandleWitchHealthChanged;
            }

            UnsubscribeWaveManagerEvents();
        }

        private void UnsubscribeWaveManagerEvents()
        {
            if (waveManager == null) return;

            waveManager.OnWaveStarted -= HandleWaveStarted;
            waveManager.OnGhostCountChanged -= HandleGhostCountChanged;
            waveManager.OnGhostKilled -= HandleGhostKilled;
            waveManager.OnWaveCountdownTick -= HandleWaveCountdownTick;
            waveManager.OnWaveCountdownFinished -= HandleWaveCountdownFinished;
        }

        private void InitializeDisplay()
        {
            if (witchHealth != null)
            {
                SetHealthValues(witchHealth.CurrentHealth, witchHealth.MaxHealth, false);
            }
            else if (healthFillImage != null && healthFillImage.fillAmount == 0f)
            {
                healthFillImage.fillAmount = 1f;
            }

            if (waveManager != null)
            {
                UpdateWaveDisplay(waveManager.CurrentWaveIndex);
                UpdateScoreDisplay(waveManager.TotalGhostsKilled);
                UpdateAliveGhostsDisplay(waveManager.CurrentAliveGhosts);
            }
            else
            {
                UpdateWaveDisplay(1);
                UpdateScoreDisplay(0);
                UpdateAliveGhostsDisplay(0);
            }

            HideCountdownImmediately();

            if (tutorialCanvasGroup != null)
            {
                if (showTutorialOnStart)
                {
                    ShowTutorial();
                }
                else
                {
                    HideTutorialImmediately();
                }
            }
        }

        private void HandleWitchHealthChanged(int currentHealth)
        {
            float maxHealth = witchHealth != null ? witchHealth.MaxHealth : 100f;
            SetHealthValues(currentHealth, maxHealth, true);
        }

        private void HandleWaveStarted(int waveIndex)
        {
            UpdateWaveDisplay(waveIndex);
            HideCountdown(true);
        }

        private void HandleGhostCountChanged(int aliveGhosts, int totalGhostsInWave)
        {
            UpdateAliveGhostsDisplay(aliveGhosts);
        }

        private void HandleGhostKilled(int totalKills)
        {
            UpdateScoreDisplay(totalKills);
        }

        private void HandleWaveCountdownTick(int remainingSeconds, int nextWaveIndex)
        {
            ShowCountdownTick(remainingSeconds);
        }

        private void HandleWaveCountdownFinished()
        {
            HideCountdown(true);
        }

        private void UpdateWaveDisplay(int waveIndex)
        {
            if (waveText == null) return;
            waveText.text = string.Format(waveFormat, waveIndex);
        }

        private void UpdateScoreDisplay(int score)
        {
            if (scoreText == null) return;
            scoreText.text = string.Format(scoreFormat, score);
        }

        private void UpdateAliveGhostsDisplay(int aliveCount)
        {
            if (aliveGhostsText == null) return;
            aliveGhostsText.text = string.Format(aliveGhostsFormat, aliveCount);
        }

        private void ShowCountdownTick(int remainingSeconds)
        {
            if (countdownCanvasGroup == null || countdownImage == null) return;

            Sprite targetSprite = GetCountdownSprite(remainingSeconds);
            if (targetSprite == null)
            {
                Debug.LogWarning($"[GameplayHUD] No countdown sprite found for {remainingSeconds}s remaining.");
                return;
            }

            countdownImage.sprite = targetSprite;
            countdownImage.gameObject.SetActive(true);

            // Ensure CanvasGroup is fully visible
            if (countdownFadeMotionHandle.IsActive())
            {
                countdownFadeMotionHandle.Cancel();
            }

            countdownCanvasGroup.alpha = 1f;
            countdownCanvasGroup.gameObject.SetActive(true);

            // Punch animation on scale
            if (countdownMotionHandle.IsActive())
            {
                countdownMotionHandle.Cancel();
            }

            Vector3 punchScale = initialCountdownImageScale * COUNTDOWN_PUNCH_SCALE;
            countdownImage.transform.localScale = punchScale;

            countdownMotionHandle = LMotion.Create(punchScale, initialCountdownImageScale, COUNTDOWN_PUNCH_DURATION)
                .WithEase(Ease.OutBack)
                .Bind(scale =>
                {
                    if (countdownImage != null)
                    {
                        countdownImage.transform.localScale = scale;
                    }
                });
        }

        private Sprite GetCountdownSprite(int remainingSeconds)
        {
            if (countdownSprites == null || countdownSprites.Length == 0)
            {
                return null;
            }

            // 1. AutoDetect by sprite name (e.g. "3", "Sprite_3", "Number_3")
            if (spriteOrder == CountdownSpriteOrder.AutoDetect)
            {
                string digitStr = remainingSeconds.ToString();
                for (int i = 0; i < countdownSprites.Length; i++)
                {
                    if (countdownSprites[i] != null && countdownSprites[i].name.Contains(digitStr))
                    {
                        return countdownSprites[i];
                    }
                }
            }

            // 2. Ascending order (Index 0 = "1", Index 1 = "2", Index 2 = "3")
            if (spriteOrder == CountdownSpriteOrder.Ascending123)
            {
                int index = remainingSeconds - 1;
                if (index >= 0 && index < countdownSprites.Length)
                {
                    return countdownSprites[index];
                }
            }

            // 3. Descending order (Index 0 = "3", Index 1 = "2", Index 2 = "1")
            if (spriteOrder == CountdownSpriteOrder.Descending321 || spriteOrder == CountdownSpriteOrder.AutoDetect)
            {
                int descIndex = countdownSprites.Length - remainingSeconds;
                if (descIndex >= 0 && descIndex < countdownSprites.Length)
                {
                    return countdownSprites[descIndex];
                }
            }

            // Fallback
            int clamped = Mathf.Clamp(remainingSeconds - 1, 0, countdownSprites.Length - 1);
            return countdownSprites[clamped];
        }

        private void HideCountdown(bool animated)
        {
            if (countdownCanvasGroup == null) return;

            if (animated && countdownFadeDuration > 0f)
            {
                if (countdownFadeMotionHandle.IsActive())
                {
                    countdownFadeMotionHandle.Cancel();
                }

                countdownFadeMotionHandle = LMotion.Create(countdownCanvasGroup.alpha, 0f, countdownFadeDuration)
                    .WithEase(Ease.OutQuad)
                    .WithOnComplete(() =>
                    {
                        if (countdownCanvasGroup != null)
                        {
                            countdownCanvasGroup.alpha = 0f;
                            countdownCanvasGroup.gameObject.SetActive(false);
                        }
                    })
                    .Bind(alpha => countdownCanvasGroup.alpha = alpha);
            }
            else
            {
                HideCountdownImmediately();
            }
        }

        private void HideCountdownImmediately()
        {
            if (countdownCanvasGroup == null) return;

            countdownCanvasGroup.alpha = 0f;
            countdownCanvasGroup.gameObject.SetActive(false);

            if (countdownImage != null)
            {
                countdownImage.transform.localScale = initialCountdownImageScale;
            }
        }

        public void ShowTutorial()
        {
            if (tutorialCanvasGroup == null) return;

            if (tutorialFadeMotionHandle.IsActive())
            {
                tutorialFadeMotionHandle.Cancel();
            }

            SetCursorState(true);

            tutorialCanvasGroup.alpha = 1f;
            tutorialCanvasGroup.interactable = true;
            tutorialCanvasGroup.blocksRaycasts = true;
            tutorialCanvasGroup.gameObject.SetActive(true);
        }

        public void HideTutorial(bool animated = true)
        {
            SetCursorState(false);

            if (tutorialCanvasGroup == null) return;

            tutorialCanvasGroup.interactable = false;
            tutorialCanvasGroup.blocksRaycasts = false;

            if (animated && tutorialFadeDuration > 0f)
            {
                if (tutorialFadeMotionHandle.IsActive())
                {
                    tutorialFadeMotionHandle.Cancel();
                }

                tutorialFadeMotionHandle = LMotion.Create(tutorialCanvasGroup.alpha, 0f, tutorialFadeDuration)
                    .WithEase(Ease.OutQuad)
                    .WithOnComplete(() =>
                    {
                        if (tutorialCanvasGroup != null)
                        {
                            tutorialCanvasGroup.alpha = 0f;
                            tutorialCanvasGroup.gameObject.SetActive(false);
                        }
                    })
                    .Bind(alpha =>
                    {
                        if (tutorialCanvasGroup != null)
                        {
                            tutorialCanvasGroup.alpha = alpha;
                        }
                    });
            }
            else
            {
                HideTutorialImmediately();
            }
        }

        private void HideTutorialImmediately()
        {
            SetCursorState(false);

            if (tutorialCanvasGroup == null) return;

            tutorialCanvasGroup.alpha = 0f;
            tutorialCanvasGroup.interactable = false;
            tutorialCanvasGroup.blocksRaycasts = false;
            tutorialCanvasGroup.gameObject.SetActive(false);
        }

        private void SetCursorState(bool isTutorialActive)
        {
            if (!unlockCursorDuringTutorial) return;

            if (starterAssetsInputs != null)
            {
                starterAssetsInputs.SetCursorLocked(!isTutorialActive);
                return;
            }

            if (isTutorialActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnTutorialStartClicked()
        {
            if (tutorialStartSound != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFXClip(tutorialStartSound);
            }

            HideTutorial(true);

            if (waveManager != null && !waveManager.IsWaveActive && !waveManager.IsSpawning)
            {
                waveManager.StartGame();
            }
        }

        private void CancelActiveMotions()
        {
            if (healthBarMotionHandle.IsActive())
            {
                healthBarMotionHandle.Cancel();
            }

            if (countdownMotionHandle.IsActive())
            {
                countdownMotionHandle.Cancel();
            }

            if (countdownFadeMotionHandle.IsActive())
            {
                countdownFadeMotionHandle.Cancel();
            }

            if (tutorialFadeMotionHandle.IsActive())
            {
                tutorialFadeMotionHandle.Cancel();
            }
        }
    }
}
