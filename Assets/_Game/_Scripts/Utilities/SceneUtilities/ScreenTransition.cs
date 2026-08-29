using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Utilities.Bases;

namespace Utilities.SceneUtilities
{
    public class ScreenTransition : Singleton<ScreenTransition>, IScreenTransition
    {
        public float fadeDuration = 1f;

        [SerializeField] private CanvasGroup _screenCanvas;

        private void Start()
        {
            FadeIn(null);
        }

        public void FadeIn(Action onComplete)
        {
            StartCoroutine(FadeCoroutine(1, 0, onComplete));
            // _screenCanvas.gameObject.SetActive(false);
        }

        public void FadeOut(Action onComplete)
        {
            _screenCanvas.gameObject.SetActive(true);
            StartCoroutine(FadeCoroutine(0, 1, onComplete));
        }

        private IEnumerator FadeCoroutine(float start, float end, Action onComplete)
        {
            float timer = 0;
            while (timer < fadeDuration)
            {
                float alpha = Mathf.Lerp(start, end, timer / fadeDuration);
                alpha = Mathf.Clamp01(alpha);

                SetAlpha(alpha);
                yield return null;
                timer += Time.deltaTime;
            }
            SetAlpha(end);
            onComplete?.Invoke();
        }

        private void SetAlpha(float alpha)
        {
            _screenCanvas.alpha = alpha;
        }
    }
}
