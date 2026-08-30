using LitMotion;
using Managers;
using UnityEngine;

namespace WitchGame.Environment
{
    public class SpawnWindow : MonoBehaviour
    {
        [Header("Window References")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform visualTransform;

        [Header("Pulse Animation (LitMotion)")]
        [SerializeField] private float pulseScaleMultiplier = 1.15f;
        [SerializeField] private float pulseDuration = 0.35f;
        [SerializeField] private Ease pulseEase = Ease.OutBack;

        [Header("Feedback Effects")]
        [SerializeField] private ParticleSystem spawnParticles;
        [SerializeField] private AudioClip spawnAudioClip;

        private Vector3 initialScale = Vector3.one;
        private MotionHandle pulseMotionHandle;

        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;
        public Quaternion SpawnRotation => spawnPoint != null ? spawnPoint.rotation : transform.rotation;
        public Transform VisualTransform => visualTransform;

        private void Awake()
        {
            if (visualTransform == null)
            {
                visualTransform = transform;
            }

            initialScale = visualTransform.localScale;
        }

        private void OnDestroy()
        {
            StopPulseAnimation();
        }

        public void PlaySpawnFeedback()
        {
            PlayPulseAnimation();
            PlayParticleEffect();
            PlayAudioEffect();
        }

        private void PlayPulseAnimation()
        {
            if (visualTransform == null)
            {
                return;
            }

            StopPulseAnimation();
            visualTransform.localScale = initialScale;

            Vector3 targetScale = initialScale * pulseScaleMultiplier;

            // Animate scale up and back down using LitMotion
            pulseMotionHandle = LMotion.Create(initialScale, targetScale, pulseDuration * 0.5f)
                .WithEase(pulseEase)
                .WithOnComplete(() =>
                {
                    pulseMotionHandle = LMotion.Create(targetScale, initialScale, pulseDuration * 0.5f)
                        .WithEase(Ease.InOutSine)
                        .Bind(scale =>
                        {
                            if (visualTransform != null)
                            {
                                visualTransform.localScale = scale;
                            }
                        });
                })
                .Bind(scale =>
                {
                    if (visualTransform != null)
                    {
                        visualTransform.localScale = scale;
                    }
                });
        }

        private void StopPulseAnimation()
        {
            if (pulseMotionHandle.IsActive())
            {
                pulseMotionHandle.Cancel();
            }

            if (visualTransform != null)
            {
                visualTransform.localScale = initialScale;
            }
        }

        private void PlayParticleEffect()
        {
            if (spawnParticles != null)
            {
                spawnParticles.Play();
            }
        }

        private void PlayAudioEffect()
        {
            if (spawnAudioClip == null) return;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFXClip(spawnAudioClip, spawnPoint != null ? spawnPoint : transform);
            }
        }
    }
}
