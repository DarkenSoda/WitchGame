using UnityEngine;

namespace WitchGame.Environment
{
    public class LightIntensityAnimation : MonoBehaviour
    {
        private const float TWO_PI = 6.2831855f;

        [Header("Light Target")]
        [SerializeField] private Light targetLight;

        [Header("Intensity Settings")]
        [SerializeField] private float minIntensity = 0.5f;
        [SerializeField] private float maxIntensity = 2.0f;

        [Header("Animation Settings")]
        [SerializeField] private float frequency = 1.0f;
        [SerializeField] private float phaseOffset = 0.0f;
        [SerializeField] private bool randomizePhaseOnStart = false;
        [SerializeField] private bool useUnscaledTime = false;

        private float runtimePhaseOffset;

        public Light TargetLight => targetLight;
        public float MinIntensity => minIntensity;
        public float MaxIntensity => maxIntensity;
        public float Frequency => frequency;

        private void Awake()
        {
            CacheLightComponent();
        }

        private void Start()
        {
            InitializePhase();
        }

        private void Update()
        {
            if (targetLight == null)
            {
                return;
            }

            UpdateLightIntensity();
        }

        public void SetIntensityRange(float min, float max)
        {
            minIntensity = min;
            maxIntensity = max;
        }

        public void SetFrequency(float newFrequency)
        {
            frequency = newFrequency;
        }

        private void CacheLightComponent()
        {
            if (targetLight != null)
            {
                return;
            }

            TryGetComponent(out targetLight);
        }

        private void InitializePhase()
        {
            runtimePhaseOffset = randomizePhaseOnStart
                ? Random.Range(0f, TWO_PI)
                : phaseOffset;
        }

        private void UpdateLightIntensity()
        {
            float currentTime = useUnscaledTime ? Time.unscaledTime : Time.time;
            float sineWave = Mathf.Sin((currentTime * frequency * TWO_PI) + runtimePhaseOffset);

            // Map sine output from [-1, 1] to [0, 1] for smooth interpolation.
            float normalizedSine = (sineWave + 1f) * 0.5f;

            targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, normalizedSine);
        }
    }
}
