using System.Collections.Generic;
using LitMotion;
using UnityEngine;

namespace WitchGame.GhostAI
{
    [RequireComponent(typeof(Collider))]
    public class GhostController : MonoBehaviour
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
        [SerializeField] private BoxCollider roomBounds;
        [SerializeField] private float waypointWaitDuration = 1.5f;
        [SerializeField] private float attackCheckInterval = 2f;
        [SerializeField] [Range(0f, 100f)] private float attackChancePercentage = 30f;
        [SerializeField] private float attackCooldownDuration = 5f;

        [Header("Attack")]
        [SerializeField] private float attackReachDistance = 1.2f;
        [SerializeField] private float maxAttackDuration = 6f;
        [SerializeField] private string playerTag = "Player";

        [Header("Visual Wobble")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private float wobbleFrequency = 1f;
        [SerializeField] private float wobbleAmplitude = 0.25f;
        [SerializeField] private float tiltAngle = 8f;

        [Header("Death")]
        [SerializeField] private float deathAnimationDuration = 0.45f;

        private readonly Dictionary<GhostStateType, IGhostState> states = new();
        private IGhostState currentState;
        private GhostStateType currentStateType;
        private Collider ghostCollider;
        private Transform playerTransform;
        private float attackCooldownTimer;
        private MotionHandle bobMotionHandle;
        private MotionHandle tiltMotionHandle;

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
        public float DeathAnimationDuration => deathAnimationDuration;
        public Transform PlayerTransform => playerTransform;
        public GhostStateType CurrentStateType => currentStateType;
        public bool IsAttackOnCooldown => attackCooldownTimer > 0f;

        private void Awake()
        {
            ghostCollider = GetComponent<Collider>();
            InitializeStates();
        }

        private void Start()
        {
            LocatePlayer();
            StartVisualWobble();
            ChangeState(GhostStateType.Spawn);
        }

        private void Update()
        {
            UpdateCooldowns();
            currentState?.Update();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(playerTag) && currentStateType == GhostStateType.Attack)
            {
                TriggerAttackCooldown();
                ChangeState(GhostStateType.Roam);
                return;
            }

            // Hook for throwable objects: if hit by an active thrown throwable rigidbody, trigger death.
            // if (other.TryGetComponent<ThrowableObject>(out var throwable) && throwable.IsActive)
            // {
            //     Die();
            // }
        }

        private void OnDestroy()
        {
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
            if (roomBounds == null)
            {
                return transform.position;
            }

            Bounds bounds = roomBounds.bounds;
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

        public void DisableCollisions()
        {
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

            StopVisualWobble();
            ChangeState(GhostStateType.Death);
        }

        private void InitializeStates()
        {
            states[GhostStateType.Spawn] = new GhostSpawnState(this);
            states[GhostStateType.Roam] = new GhostRoamState(this);
            states[GhostStateType.Attack] = new GhostAttackState(this);
            states[GhostStateType.Death] = new GhostDeathState(this);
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
    }
}
