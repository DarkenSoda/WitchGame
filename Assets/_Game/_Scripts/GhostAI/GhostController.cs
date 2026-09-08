using System.Collections.Generic;
using LitMotion;
using Managers;
using UnityEngine;

namespace WitchGame.GhostAI
{
    [RequireComponent(typeof(Collider))]
    public class GhostController : MonoBehaviour, IDamageable
    {
        private const float BOUNDS_MARGIN = 0.5f;

        [Header("Movement")]
        [SerializeField] private float roamSpeed = 2.5f;
        [SerializeField] private float attackSpeed = 4.5f;
        [SerializeField] private float rotationSpeed = 5f;
        [SerializeField] private float waypointThreshold = 0.5f;

        [Header("Spawn")]
        [SerializeField] private float spawnMoveDistance = 3f;
        [SerializeField] private float spawnDuration = 1.2f;
        [SerializeField] private float spawnOffsetRadius = 0.75f;

        [Header("Roam & Bounds")]
        [SerializeField] private List<BoxCollider> roomBounds = new();
        [SerializeField] private float waypointWaitDuration = 1.5f;
        [SerializeField] private float attackCheckInterval = 2f;
        [SerializeField][Range(0f, 100f)] private float attackChancePercentage = 30f;
        [SerializeField] private float attackCooldownDuration = 5f;

        [Header("Attack")]
        [SerializeField] private float attackReachDistance = 1.2f;
        [SerializeField] private float maxAttackDuration = 6f;
        [SerializeField] private string playerTag = "Player";

        [Header("Combat & Damage")]
        [SerializeField] private int contactDamage = 10;

        [Header("Visuals & Wobble")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private Renderer ghostRenderer;
        [SerializeField] private float wobbleFrequency = 1f;
        [SerializeField] private float wobbleAmplitude = 0.25f;
        [SerializeField] private float tiltAngle = 8f;

        [Header("Death")]
        [SerializeField] private float deathAnimationDuration = 0.45f;

        [Header("Hit Feedback")]
        [SerializeField] private AudioClip hitAudioClip;
        [SerializeField] private AudioClip[] hitAudioClips;
        [SerializeField] private GameObject[] hitVfxPrefabs;

        private readonly Dictionary<GhostStateType, IGhostState> states = new();
        private IGhostState currentState;
        private GhostStateType currentStateType;
        private Collider ghostCollider;
        private Transform playerTransform;
        private float attackCooldownTimer;
        private Vector3 initialScale = Vector3.one;
        private System.Action<GhostController> onDespawnCallback;
        private bool hasNotifiedDeath;
        private MotionHandle bobMotionHandle;
        private MotionHandle tiltMotionHandle;

        public event System.Action<GhostController> OnGhostDied;

        public float RoamSpeed => roamSpeed;
        public float AttackSpeed => attackSpeed;
        public float RotationSpeed => rotationSpeed;
        public float WaypointThreshold => waypointThreshold;
        public float SpawnMoveDistance => spawnMoveDistance;
        public float SpawnDuration => spawnDuration;
        public float SpawnOffsetRadius => spawnOffsetRadius;
        public float WaypointWaitDuration => waypointWaitDuration;
        public float AttackCheckInterval => attackCheckInterval;
        public float AttackChancePercentage => attackChancePercentage;
        public float AttackReachDistance => attackReachDistance;
        public float MaxAttackDuration => maxAttackDuration;
        public int ContactDamage => contactDamage;
        public float DeathAnimationDuration => deathAnimationDuration;
        public Transform PlayerTransform => playerTransform;
        public GhostStateType CurrentStateType => currentStateType;
        public bool IsAttackOnCooldown => attackCooldownTimer > 0f;
        public IReadOnlyList<BoxCollider> RoomBounds => roomBounds;
        public AudioClip HitAudioClip => hitAudioClip;
        public IReadOnlyList<AudioClip> HitAudioClips => hitAudioClips;
        public IReadOnlyList<GameObject> HitVfxPrefabs => hitVfxPrefabs;

        private void Awake()
        {
            ghostCollider = GetComponent<Collider>();
            initialScale = transform.localScale;

            if (ghostRenderer == null)
            {
                ghostRenderer = GetComponentInChildren<Renderer>();
            }

            InitializeStates();
        }

        private void Start()
        {
            if (currentState == null)
            {
                if (playerTransform == null)
                {
                    LocatePlayer();
                }

                StartVisualWobble();
                ChangeState(GhostStateType.Spawn);
            }
        }

        private void Update()
        {
            UpdateCooldowns();
            currentState?.Update();
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleTriggerInteraction(other);
        }

        private void OnTriggerStay(Collider other)
        {
            HandleTriggerInteraction(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollisionInteraction(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            HandleCollisionInteraction(collision);
        }

        private void OnDestroy()
        {
            NotifyGhostDied();
            StopVisualWobble();
            currentState?.Exit();
        }

        public void ChangeState(GhostStateType nextState)
        {
            if (!states.TryGetValue(nextState, out IGhostState nextStateInstance))
            {
                return;
            }

            currentState?.Exit();
            currentStateType = nextState;
            currentState = nextStateInstance;
            currentState.Enter();
        }

        public void MoveTowards(Vector3 targetPosition, float speed)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
        }

        public void RotateTowards(Vector3 targetPosition)
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        public Vector3 GetRandomPointInBounds()
        {
            if (roomBounds == null || roomBounds.Count == 0)
            {
                return transform.position;
            }

            int validCount = 0;
            for (int i = 0; i < roomBounds.Count; i++)
            {
                if (roomBounds[i] != null)
                {
                    validCount++;
                }
            }

            if (validCount == 0)
            {
                return transform.position;
            }

            int targetIndex = Random.Range(0, validCount);
            BoxCollider selectedCollider = null;
            int currentValidIndex = 0;

            for (int i = 0; i < roomBounds.Count; i++)
            {
                if (roomBounds[i] != null)
                {
                    if (currentValidIndex == targetIndex)
                    {
                        selectedCollider = roomBounds[i];
                        break;
                    }
                    currentValidIndex++;
                }
            }

            if (selectedCollider == null)
            {
                return transform.position;
            }

            Bounds bounds = selectedCollider.bounds;
            float randomX = Random.Range(bounds.min.x + BOUNDS_MARGIN, bounds.max.x - BOUNDS_MARGIN);
            float randomY = Random.Range(bounds.min.y + BOUNDS_MARGIN, bounds.max.y - BOUNDS_MARGIN);
            float randomZ = Random.Range(bounds.min.z + BOUNDS_MARGIN, bounds.max.z - BOUNDS_MARGIN);

            return new Vector3(randomX, randomY, randomZ);
        }

        public bool HasValidPlayerTarget()
        {
            if (playerTransform == null)
            {
                LocatePlayer();
            }

            return playerTransform != null;
        }

        public void TriggerAttackCooldown()
        {
            attackCooldownTimer = attackCooldownDuration;
        }

        public void TryDealDamageToPlayer()
        {
            if (playerTransform != null)
            {
                TryDamageTarget(playerTransform.gameObject);
            }
        }

        public void DisableCollisions()
        {
            if (ghostCollider != null)
            {
                ghostCollider.enabled = false;
            }
        }

        public void SetRoomBounds(List<BoxCollider> bounds)
        {
            roomBounds = bounds != null ? new List<BoxCollider>(bounds) : new List<BoxCollider>();
        }

        public void SetRoomBounds(BoxCollider bounds)
        {
            roomBounds = bounds != null ? new List<BoxCollider> { bounds } : new List<BoxCollider>();
        }

        public void SetMaterial(Material material)
        {
            if (ghostRenderer != null && material != null)
            {
                ghostRenderer.sharedMaterial = material;
            }
        }

        public void SetPlayerTarget(Transform target)
        {
            playerTransform = target;

            if (playerTransform == null)
            {
                LocatePlayer();
            }
        }

        public void Spawn(Vector3 position, Quaternion rotation, List<BoxCollider> bounds, Material material, System.Action<GhostController> onDespawn, Transform target = null)
        {
            transform.position = position;
            transform.rotation = rotation;
            transform.localScale = initialScale;

            roomBounds = bounds != null ? bounds : new List<BoxCollider>();
            onDespawnCallback = onDespawn;
            hasNotifiedDeath = false;
            attackCooldownTimer = 0f;

            if (material != null)
            {
                SetMaterial(material);
            }

            if (ghostCollider != null)
            {
                ghostCollider.enabled = true;
            }

            if (target != null)
            {
                playerTransform = target;
            }
            else
            {
                LocatePlayer();
            }

            StartVisualWobble();
            ChangeState(GhostStateType.Spawn);
        }

        public void Spawn(Vector3 position, Quaternion rotation, List<BoxCollider> bounds, System.Action<GhostController> onDespawn, Transform target = null)
        {
            Spawn(position, rotation, bounds, null, onDespawn, target);
        }

        public void Spawn(Vector3 position, Quaternion rotation, BoxCollider bounds, Material material, System.Action<GhostController> onDespawn, Transform target = null)
        {
            Spawn(position, rotation, bounds != null ? new List<BoxCollider> { bounds } : null, material, onDespawn, target);
        }

        public void Spawn(Vector3 position, Quaternion rotation, BoxCollider bounds, System.Action<GhostController> onDespawn, Transform target = null)
        {
            Spawn(position, rotation, bounds != null ? new List<BoxCollider> { bounds } : null, null, onDespawn, target);
        }

        public void Despawn()
        {
            onDespawnCallback?.Invoke(this);
        }

        public void ResetForPool()
        {
            StopVisualWobble();
            currentState?.Exit();
            currentState = null;
            playerTransform = null;

            if (ghostCollider != null)
            {
                ghostCollider.enabled = false;
            }
        }

        public void Die()
        {
            if (currentStateType == GhostStateType.Death)
            {
                return;
            }

            PlayHitFeedback();
            NotifyGhostDied();
            StopVisualWobble();
            ChangeState(GhostStateType.Death);
        }

        public void TakeDamage(int damageAmount)
        {
            Die();
        }

        private void InitializeStates()
        {
            states[GhostStateType.Spawn] = new GhostSpawnState(this);
            states[GhostStateType.Roam] = new GhostRoamState(this);
            states[GhostStateType.Attack] = new GhostAttackState(this);
            states[GhostStateType.Death] = new GhostDeathState(this);
        }

        private void NotifyGhostDied()
        {
            if (hasNotifiedDeath)
            {
                return;
            }

            hasNotifiedDeath = true;
            OnGhostDied?.Invoke(this);
        }

        private void StartVisualWobble()
        {
            if (visualTransform == null)
            {
                return;
            }

            bobMotionHandle = LMotion.Create(-wobbleAmplitude, wobbleAmplitude, wobbleFrequency)
                .WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo)
                .Bind(yOffset => visualTransform.localPosition = new Vector3(0f, yOffset, 0f));

            tiltMotionHandle = LMotion.Create(-tiltAngle, tiltAngle, wobbleFrequency * 1.3f)
                .WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo)
                .Bind(zAngle => visualTransform.localRotation = Quaternion.Euler(0f, 0f, zAngle));
        }

        private void StopVisualWobble()
        {
            if (bobMotionHandle.IsActive())
            {
                bobMotionHandle.Cancel();
            }

            if (tiltMotionHandle.IsActive())
            {
                tiltMotionHandle.Cancel();
            }
        }

        private void UpdateCooldowns()
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }
        }

        private void LocatePlayer()
        {
            GameObject playerObject = GameObject.FindWithTag(playerTag);
            if (playerObject != null)
            {
                playerTransform = playerObject.transform;
            }
        }

        private void PlayHitFeedback()
        {
            PlayHitAudio();
            PlayHitVfx();
        }

        private void PlayHitAudio()
        {
            AudioClip clipToPlay = null;

            if (hitAudioClips != null && hitAudioClips.Length > 0)
            {
                int randomIndex = Random.Range(0, hitAudioClips.Length);
                clipToPlay = hitAudioClips[randomIndex];
            }

            if (clipToPlay == null)
            {
                clipToPlay = hitAudioClip;
            }

            if (clipToPlay == null)
            {
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFXClip(clipToPlay, transform);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clipToPlay, transform.position);
            }
        }

        private void PlayHitVfx()
        {
            if (hitVfxPrefabs == null || hitVfxPrefabs.Length == 0)
            {
                return;
            }

            int randomIndex = Random.Range(0, hitVfxPrefabs.Length);
            GameObject vfxPrefab = hitVfxPrefabs[randomIndex];
            if (vfxPrefab == null)
            {
                return;
            }

            GameObject vfxInstance = Instantiate(vfxPrefab, transform.position, Quaternion.identity);

            if (vfxInstance.TryGetComponent<ParticleSystem>(out var ps))
            {
                float duration = ps.main.duration + ps.main.startLifetime.constantMax;
                Destroy(vfxInstance, Mathf.Max(duration, 1f));
            }
            else
            {
                ParticleSystem[] childPs = vfxInstance.GetComponentsInChildren<ParticleSystem>();
                if (childPs.Length > 0)
                {
                    float maxDuration = 1f;
                    for (int i = 0; i < childPs.Length; i++)
                    {
                        float d = childPs[i].main.duration + childPs[i].main.startLifetime.constantMax;
                        if (d > maxDuration)
                        {
                            maxDuration = d;
                        }
                    }
                    Destroy(vfxInstance, maxDuration);
                }
                else
                {
                    Destroy(vfxInstance, 3f);
                }
            }
        }

        private void HandleTriggerInteraction(Collider other)
        {
            if (other.TryGetComponent<PickableObject>(out var throwable) && throwable.CurrentState == PickableState.Thrown)
            {
                Die();
                return;
            }

            TryDamageTarget(other.gameObject);
        }

        private void HandleCollisionInteraction(Collision collision)
        {
            if (collision.gameObject.TryGetComponent<PickableObject>(out var throwable) && throwable.CurrentState == PickableState.Thrown)
            {
                Die();
                return;
            }

            TryDamageTarget(collision.gameObject);
        }

        private void TryDamageTarget(GameObject target)
        {
            if (currentStateType == GhostStateType.Death || currentStateType == GhostStateType.Spawn)
            {
                return;
            }

            if (!target.CompareTag(playerTag) && target.transform != playerTransform && (playerTransform == null || !target.transform.IsChildOf(playerTransform)))
            {
                return;
            }

            if (target.TryGetComponent<IDamageable>(out var damageable) ||
                target.GetComponentInParent<IDamageable>() is { } parentDamageable && (damageable = parentDamageable) != null)
            {
                damageable.TakeDamage(contactDamage);
            }

            if (currentStateType == GhostStateType.Attack)
            {
                TriggerAttackCooldown();
                ChangeState(GhostStateType.Roam);
            }
        }
    }
}
