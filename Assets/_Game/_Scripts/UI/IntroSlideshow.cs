using System;
using System.Collections;
using System.Collections.Generic;
using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI
{
    public class IntroSlideshow : MonoBehaviour
    {
        private const float DEFAULT_FADE_DURATION = 0.8f;
        private const float DEFAULT_BLACK_HOLD_DURATION = 0.2f;

        [Header("Slides Configuration")]
        [SerializeField] private List<IntroSlide> slides = new List<IntroSlide>();

        [Header("Transition Settings")]
        [SerializeField] private float fadeInDuration = DEFAULT_FADE_DURATION;
        [SerializeField] private float fadeOutDuration = DEFAULT_FADE_DURATION;
        [SerializeField] private float blackHoldDuration = DEFAULT_BLACK_HOLD_DURATION;
        [SerializeField] private float extraVoiceDelay = 0.5f;

        [Header("Visual References")]
        [SerializeField] private CanvasGroup mainCanvasGroup;
        [SerializeField] private Image slideImage;
        [SerializeField] private CanvasGroup blackOverlayGroup;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private CanvasGroup subtitleCanvasGroup;

        [Header("Audio")]
        [SerializeField] private AudioSource voiceAudioSource;

        [Header("Skip Controls")]
        [SerializeField] private Button skipButton;
        [SerializeField] private bool allowKeySkip = true;
        [SerializeField] private Key[] skipKeys = new Key[] { Key.Space, Key.Escape, Key.Enter };
        [SerializeField] private GameObject skipPromptObject;

        private Coroutine slideshowCoroutine;
        private Action onCompleteCallback;
        private AudioSource activeVoiceAudioSource;
        private bool isPlaying;
        private bool isSkipping;
        private int currentSlideIndex = -1;

        public bool IsPlaying => isPlaying;
        public int CurrentSlideIndex => currentSlideIndex;
        public int SlideCount => slides.Count;

        public event Action OnSlideshowCompleted;
        public event Action OnSlideshowSkipped;
        public event Action<int> OnSlideChanged;

        private void Awake()
        {
            if (voiceAudioSource == null)
            {
                voiceAudioSource = GetComponent<AudioSource>();
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(SkipSlideshow);
            }

            // Initially hide the panel
            SetMainVisibility(false);
        }

        private void Update()
        {
            if (!isPlaying || !allowKeySkip || isSkipping || Keyboard.current == null) return;

            for (int i = 0; i < skipKeys.Length; i++)
            {
                if (Keyboard.current[skipKeys[i]].wasPressedThisFrame)
                {
                    SkipSlideshow();
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipSlideshow);
            }

            if (slideshowCoroutine != null)
            {
                StopCoroutine(slideshowCoroutine);
            }
        }

        public void PlaySlideshow(Action onComplete = null)
        {
            if (slides == null || slides.Count == 0)
            {
                Debug.LogWarning("[IntroSlideshow] No slides configured. Completing immediately.");
                onComplete?.Invoke();
                return;
            }

            if (slideshowCoroutine != null)
            {
                StopCoroutine(slideshowCoroutine);
            }

            onCompleteCallback = onComplete;
            isPlaying = true;
            isSkipping = false;
            currentSlideIndex = -1;

            SetMainVisibility(true);

            // Start fully covered in black
            SetBlackOverlayAlpha(1f);

            if (skipPromptObject != null)
            {
                skipPromptObject.SetActive(true);
            }

            slideshowCoroutine = StartCoroutine(SlideshowSequence());
        }

        public void SkipSlideshow()
        {
            if (!isPlaying || isSkipping) return;

            isSkipping = true;

            if (slideshowCoroutine != null)
            {
                StopCoroutine(slideshowCoroutine);
                slideshowCoroutine = null;
            }

            StopVoiceAudio();
            OnSlideshowSkipped?.Invoke();
            CompleteSlideshow(true);
        }

        public void StopSlideshow()
        {
            if (slideshowCoroutine != null)
            {
                StopCoroutine(slideshowCoroutine);
                slideshowCoroutine = null;
            }

            StopVoiceAudio();
            isPlaying = false;
            SetMainVisibility(false);
        }

        private IEnumerator SlideshowSequence()
        {
            for (int i = 0; i < slides.Count; i++)
            {
                currentSlideIndex = i;
                IntroSlide slide = slides[i];
                OnSlideChanged?.Invoke(i);

                // 1. Prepare slide content while hidden behind black
                SetupSlideContent(slide);

                // Optional hold in black before fading in
                if (blackHoldDuration > 0f)
                {
                    yield return new WaitForSeconds(blackHoldDuration);
                }

                // 2. Black -> Image (Fade out the black overlay)
                yield return StartCoroutine(FadeBlackOverlay(1f, 0f, fadeInDuration));

                // 3. Play Voiceline
                PlayVoiceAudio(slide.VoiceLine);

                // 4. Calculate display duration
                float waitDuration = slide.DisplayDuration;
                if (slide.MatchVoiceLineDuration && slide.VoiceLine != null)
                {
                    float audioDuration = slide.VoiceLine.length + extraVoiceDelay;
                    waitDuration = Mathf.Max(slide.DisplayDuration, audioDuration);
                }

                yield return new WaitForSeconds(waitDuration);

                // 5. Image -> Black (Fade in the black overlay)
                yield return StartCoroutine(FadeBlackOverlay(0f, 1f, fadeOutDuration));

                // 6. Stop any lingering audio before next slide
                StopVoiceAudio();
            }

            // Finished all slides
            OnSlideshowCompleted?.Invoke();
            CompleteSlideshow(false);
        }

        private IEnumerator FadeBlackOverlay(float startAlpha, float endAlpha, float duration)
        {
            if (blackOverlayGroup == null) yield break;

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = Mathf.Clamp01(timer / duration);
                blackOverlayGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, progress);
                yield return null;
            }

            blackOverlayGroup.alpha = endAlpha;
        }

        private void SetupSlideContent(IntroSlide slide)
        {
            if (slide == null) return;

            if (slideImage != null)
            {
                slideImage.sprite = slide.Image;
                slideImage.gameObject.SetActive(slide.Image != null);
            }

            if (subtitleText != null)
            {
                bool hasSubtitle = !string.IsNullOrEmpty(slide.Subtitle);
                subtitleText.text = hasSubtitle ? slide.Subtitle : string.Empty;
                subtitleText.gameObject.SetActive(hasSubtitle);
            }

            if (subtitleCanvasGroup != null)
            {
                subtitleCanvasGroup.alpha = 1f;
            }
        }

        private void PlayVoiceAudio(AudioClip clip)
        {
            if (clip == null) return;

            StopVoiceAudio();

            if (AudioManager.Instance != null)
            {
                activeVoiceAudioSource = AudioManager.Instance.PlaySFXClip(clip, transform);
            }
            else if (voiceAudioSource != null)
            {
                voiceAudioSource.clip = clip;
                voiceAudioSource.Play();
                activeVoiceAudioSource = voiceAudioSource;
            }
        }

        private void StopVoiceAudio()
        {
            if (activeVoiceAudioSource != null)
            {
                if (activeVoiceAudioSource != voiceAudioSource)
                {
                    Destroy(activeVoiceAudioSource.gameObject);
                }
                else
                {
                    activeVoiceAudioSource.Stop();
                    activeVoiceAudioSource.clip = null;
                }

                activeVoiceAudioSource = null;
            }
        }

        private void CompleteSlideshow(bool wasSkipped)
        {
            isPlaying = false;
            isSkipping = false;

            if (skipPromptObject != null)
            {
                skipPromptObject.SetActive(false);
            }

            SetMainVisibility(false);

            Action callback = onCompleteCallback;
            onCompleteCallback = null;
            callback?.Invoke();
        }

        private void SetMainVisibility(bool visible)
        {
            if (mainCanvasGroup != null)
            {
                mainCanvasGroup.alpha = visible ? 1f : 0f;
                mainCanvasGroup.interactable = visible;
                mainCanvasGroup.blocksRaycasts = visible;
            }

            gameObject.SetActive(visible);
        }

        private void SetBlackOverlayAlpha(float alpha)
        {
            if (blackOverlayGroup != null)
            {
                blackOverlayGroup.alpha = alpha;
            }
        }
    }
}
