using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;
using WitchGame.Environment;
using WitchGame.GhostAI;

namespace WitchGame.Managers
{
    public class WaveManager : MonoBehaviour
    {
        [Header("Spawning References")]
        [SerializeField] private GhostController ghostPrefab;
        [SerializeField] private Transform playerTarget;
        [SerializeField] private Material[] ghostMaterials;
        [SerializeField] private List<SpawnWindow> windows = new();
        [SerializeField] private List<BoxCollider> roomBounds = new();

        [Header("Wave Progression Settings")]
        [SerializeField] private int baseGhostCount = 3;
        [SerializeField] private int ghostsAddedPerWave = 2;
        [SerializeField] private float timeBetweenSpawns = 0.2f;
        [SerializeField] private float timeBetweenWaves = 3f;
        [SerializeField] private float initialDelay = 3f;
        [SerializeField] private bool autoStart = false;

        [Header("Object Pooling")]
        [SerializeField] private int initialPoolSize = 10;
        [SerializeField] private int maxPoolSize = 60;
        [SerializeField] private bool prewarmPool = true;
        [SerializeField] private Transform poolParent;

        private readonly List<GhostController> activeGhosts = new();
        private IObjectPool<GhostController> ghostPool;
        private int currentWaveIndex = 0;
        private int currentAliveGhosts = 0;
        private int totalGhostsInCurrentWave = 0;
        private int totalGhostsKilled = 0;
        private bool isSpawning = false;
        private bool isWaveActive = false;
        private CancellationTokenSource waveCancellationTokenSource;

        public event Action<int> OnWaveStarted;
        public event Action<int> OnWaveCompleted;
        public event Action<int, int> OnGhostCountChanged;
        public event Action<int> OnGhostKilled;
        public event Action<int, int> OnWaveCountdownTick;
        public event Action OnWaveCountdownFinished;

        public int CurrentWaveIndex => currentWaveIndex;
        public int CurrentAliveGhosts => currentAliveGhosts;
        public int TotalGhostsInCurrentWave => totalGhostsInCurrentWave;
        public int TotalGhostsKilled => totalGhostsKilled;
        public bool IsSpawning => isSpawning;
        public bool IsWaveActive => isWaveActive;
        public IReadOnlyList<SpawnWindow> Windows => windows;
        public IReadOnlyList<BoxCollider> RoomBounds => roomBounds;
        public Transform PlayerTarget => playerTarget;

        private void Awake()
        {
            waveCancellationTokenSource = new CancellationTokenSource();
            InitializePool();
        }

        private void Start()
        {
            if (autoStart)
            {
                StartWaveSequenceAsync(initialDelay).Forget();
            }
        }

        private void OnDestroy()
        {
            CancelWaveOperations();
            CleanupActiveGhosts();
            ghostPool?.Clear();
        }

        public void StartGame()
        {
            if (isWaveActive || isSpawning)
            {
                return;
            }

            float countdownDuration = initialDelay > 0f ? initialDelay : (timeBetweenWaves > 0f ? timeBetweenWaves : 3f);
            StartWaveSequenceAsync(countdownDuration).Forget();
        }

        public void StartNextWave()
        {
            if (isSpawning)
            {
                return;
            }

            StartWaveSequenceAsync(0f).Forget();
        }

        public void StopWaves()
        {
            CancelWaveOperations();
            isWaveActive = false;
            isSpawning = false;
        }

        public void RegisterWindow(SpawnWindow window)
        {
            if (window != null && !windows.Contains(window))
            {
                windows.Add(window);
            }
        }

        public void UnregisterWindow(SpawnWindow window)
        {
            if (window != null)
            {
                windows.Remove(window);
            }
        }

        public void RegisterRoomBound(BoxCollider bound)
        {
            if (bound != null && !roomBounds.Contains(bound))
            {
                roomBounds.Add(bound);
            }
        }

        public void UnregisterRoomBound(BoxCollider bound)
        {
            if (bound != null)
            {
                roomBounds.Remove(bound);
            }
        }

        public void SetPlayerTarget(Transform target)
        {
            playerTarget = target;
        }

        private void InitializePool()
        {
            if (poolParent == null)
            {
                GameObject poolObject = new GameObject("_GhostPool");
                poolObject.transform.SetParent(transform);
                poolParent = poolObject.transform;
            }

            ghostPool = new ObjectPool<GhostController>(
                createFunc: CreateGhost,
                actionOnGet: OnGetGhost,
                actionOnRelease: OnReleaseGhost,
                actionOnDestroy: OnDestroyGhost,
                collectionCheck: false,
                defaultCapacity: initialPoolSize,
                maxSize: maxPoolSize
            );

            if (prewarmPool && ghostPrefab != null)
            {
                PrewarmPool(initialPoolSize);
            }
        }

        private GhostController CreateGhost()
        {
            GhostController ghost = Instantiate(ghostPrefab, poolParent);
            ghost.gameObject.SetActive(false);
            return ghost;
        }

        private void OnGetGhost(GhostController ghost)
        {
            ghost.gameObject.SetActive(true);
        }

        private void OnReleaseGhost(GhostController ghost)
        {
            ghost.ResetForPool();
            ghost.gameObject.SetActive(false);
        }

        private void OnDestroyGhost(GhostController ghost)
        {
            if (ghost != null)
            {
                Destroy(ghost.gameObject);
            }
        }

        private void PrewarmPool(int count)
        {
            List<GhostController> prewarmed = new List<GhostController>(count);

            for (int i = 0; i < count; i++)
            {
                prewarmed.Add(ghostPool.Get());
            }

            for (int i = 0; i < count; i++)
            {
                ghostPool.Release(prewarmed[i]);
            }
        }

        private async UniTaskVoid StartWaveSequenceAsync(float delay)
        {
            CancellationToken linkedToken = GetLinkedCancellationToken();

            if (delay > 0f)
            {
                bool isCancelled = await RunWaveCountdownAsync(delay, currentWaveIndex + 1, linkedToken);
                if (isCancelled)
                {
                    return;
                }
            }

            currentWaveIndex++;
            totalGhostsInCurrentWave = CalculateGhostCountForWave(currentWaveIndex);
            currentAliveGhosts = 0;
            isWaveActive = true;

            OnWaveStarted?.Invoke(currentWaveIndex);
            OnGhostCountChanged?.Invoke(currentAliveGhosts, totalGhostsInCurrentWave);

            await SpawnWaveGhostsAsync(totalGhostsInCurrentWave, linkedToken);
        }

        private async UniTask SpawnWaveGhostsAsync(int ghostCount, CancellationToken cancellationToken)
        {
            if (ghostPrefab == null)
            {
                Debug.LogError("[WaveManager] Ghost prefab is not assigned in the inspector!", this);
                return;
            }

            if (windows.Count == 0)
            {
                Debug.LogWarning("[WaveManager] No spawn windows registered. Ghosts will spawn at manager position.", this);
            }

            isSpawning = true;

            for (int i = 0; i < ghostCount; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    isSpawning = false;
                    return;
                }

                SpawnSingleGhost();

                if (i < ghostCount - 1)
                {
                    bool isCancelled = await UniTask.Delay(TimeSpan.FromSeconds(timeBetweenSpawns), cancellationToken: cancellationToken)
                        .SuppressCancellationThrow();

                    if (isCancelled)
                    {
                        isSpawning = false;
                        return;
                    }
                }
            }

            isSpawning = false;
        }

        private void SpawnSingleGhost()
        {
            SpawnWindow selectedWindow = GetRandomWindow();
            Vector3 spawnPosition = selectedWindow != null ? selectedWindow.SpawnPosition : transform.position;
            Quaternion spawnRotation = selectedWindow != null ? selectedWindow.SpawnRotation : transform.rotation;

            if (selectedWindow != null)
            {
                selectedWindow.PlaySpawnFeedback();
            }

            Material selectedMaterial = GetRandomGhostMaterial();
            GhostController ghost = ghostPool.Get();
            ghost.Spawn(spawnPosition, spawnRotation, roomBounds, selectedMaterial, ReturnGhostToPool, playerTarget);

            activeGhosts.Add(ghost);
            currentAliveGhosts++;

            ghost.OnGhostDied += HandleGhostDied;

            OnGhostCountChanged?.Invoke(currentAliveGhosts, totalGhostsInCurrentWave);
        }

        private void ReturnGhostToPool(GhostController ghost)
        {
            if (ghost == null)
            {
                return;
            }

            ghostPool.Release(ghost);
        }

        private void HandleGhostDied(GhostController ghost)
        {
            if (ghost != null)
            {
                ghost.OnGhostDied -= HandleGhostDied;
                activeGhosts.Remove(ghost);
            }

            totalGhostsKilled++;
            OnGhostKilled?.Invoke(totalGhostsKilled);

            currentAliveGhosts = Mathf.Max(0, currentAliveGhosts - 1);
            OnGhostCountChanged?.Invoke(currentAliveGhosts, totalGhostsInCurrentWave);

            CheckWaveProgression();
        }

        private void CheckWaveProgression()
        {
            if (currentAliveGhosts == 0 && !isSpawning && isWaveActive)
            {
                isWaveActive = false;
                OnWaveCompleted?.Invoke(currentWaveIndex);

                CancellationToken linkedToken = GetLinkedCancellationToken();
                WaitAndStartNextWaveAsync(linkedToken).Forget();
            }
        }

        private async UniTaskVoid WaitAndStartNextWaveAsync(CancellationToken cancellationToken)
        {
            bool isCancelled = await RunWaveCountdownAsync(timeBetweenWaves, currentWaveIndex + 1, cancellationToken);
            if (isCancelled)
            {
                return;
            }

            StartWaveSequenceAsync(0f).Forget();
        }

        private async UniTask<bool> RunWaveCountdownAsync(float duration, int nextWave, CancellationToken cancellationToken)
        {
            if (duration <= 0f)
            {
                return false;
            }

            int totalSeconds = Mathf.CeilToInt(duration);
            for (int remaining = totalSeconds; remaining > 0; remaining--)
            {
                OnWaveCountdownTick?.Invoke(remaining, nextWave);

                bool isCancelled = await UniTask.Delay(TimeSpan.FromSeconds(1f), cancellationToken: cancellationToken)
                    .SuppressCancellationThrow();

                if (isCancelled)
                {
                    return true;
                }
            }

            OnWaveCountdownFinished?.Invoke();
            return false;
        }

        private SpawnWindow GetRandomWindow()
        {
            if (windows.Count == 0)
            {
                return null;
            }

            List<SpawnWindow> validWindows = windows.FindAll(w => w != null);
            if (validWindows.Count == 0)
            {
                return null;
            }

            int randomIndex = UnityEngine.Random.Range(0, validWindows.Count);
            return validWindows[randomIndex];
        }

        private Material GetRandomGhostMaterial()
        {
            if (ghostMaterials == null || ghostMaterials.Length == 0)
            {
                return null;
            }

            int randomIndex = UnityEngine.Random.Range(0, ghostMaterials.Length);
            return ghostMaterials[randomIndex];
        }

        private int CalculateGhostCountForWave(int waveNumber)
        {
            return baseGhostCount + (waveNumber - 1) * ghostsAddedPerWave;
        }

        private void CleanupActiveGhosts()
        {
            for (int i = activeGhosts.Count - 1; i >= 0; i--)
            {
                GhostController ghost = activeGhosts[i];
                if (ghost != null)
                {
                    ghost.OnGhostDied -= HandleGhostDied;
                    ghostPool.Release(ghost);
                }
            }

            activeGhosts.Clear();
        }

        private void CancelWaveOperations()
        {
            if (waveCancellationTokenSource != null && !waveCancellationTokenSource.IsCancellationRequested)
            {
                waveCancellationTokenSource.Cancel();
                waveCancellationTokenSource.Dispose();
                waveCancellationTokenSource = new CancellationTokenSource();
            }
        }

        private CancellationToken GetLinkedCancellationToken()
        {
            return CancellationTokenSource.CreateLinkedTokenSource(
                destroyCancellationToken,
                waveCancellationTokenSource.Token
            ).Token;
        }
    }
}
