using UnityEngine;
using UnityEngine.InputSystem;
using LitMotion;
using LitMotion.Extensions;

public enum WitchAttackState
{
    None,
    Holding
}

public class WitchAttackController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference grabInput;
    [SerializeField] private InputActionReference throwInput;

    [Header("Attack Settings")]
    [SerializeField] private LayerMask pickupLayer;
    [SerializeField] private float throwForce;
    [SerializeField] private Transform holdpoint;
    [SerializeField] private float grabDistance;
    [SerializeField] private float throwDistance;

    [Header("Object Animation Settings")]
    [SerializeField] private Ease easeType = Ease.OutQuad;
    [SerializeField] private float animationDuration = 0.25f;

    [Header("Wand Animation Settings")]
    [SerializeField] private Transform wandTransform;
    [SerializeField] private float wandAnimDuration = 0.3f;
    [SerializeField] private Vector3 grabWandRotationPunch = new Vector3(-20f, 0f, 0f); 
    [SerializeField] private Vector3 throwWandRotationPunch = new Vector3(30f, 0f, 0f);

    [Header("Highlight Settings")]
    [SerializeField] private Material highlightMaterial;
    [SerializeField] private float highlightIntensity = 1.0f;

    private Transform _cameraTransform;
    private PickableObject _currentHeldObject;
    private WitchAttackState currentState;
    private PickableObject _currentLookedAtObject;
    private PickableObject _previousLookedAtObject;

    private MotionHandle _wandMotionHandle;

    private void Awake()
    {
        _cameraTransform = Camera.main.transform;
    }

    private void Start()
    {
        currentState = WitchAttackState.None;
        grabInput.action.performed += GrabObject;
        grabInput.action.canceled += ReleaseObject;
        throwInput.action.performed += ThrowObject;
    }

    private void OnDestroy()
    {
        grabInput.action.performed -= GrabObject;
        grabInput.action.canceled -= ReleaseObject;
        throwInput.action.performed -= ThrowObject;
    }

    private void GrabObject(InputAction.CallbackContext context)
    {
        if (currentState != WitchAttackState.None)
            return;

        if (_currentLookedAtObject == null)
            return;

        _currentHeldObject = _currentLookedAtObject.GetComponent<PickableObject>();
        if (_currentHeldObject == null)
            return;

        currentState = WitchAttackState.Holding;
        _currentHeldObject.Grab(holdpoint, animationDuration, easeType);

        AnimateWand(grabWandRotationPunch, Ease.OutQuad);

        Debug.Log("Grabbed Object: " + _currentHeldObject.name);
    }

    private void ReleaseObject(InputAction.CallbackContext context)
    {
        if (currentState != WitchAttackState.Holding)
            return;

        currentState = WitchAttackState.None;

        if (_currentHeldObject == null)
            return;

        _currentHeldObject.Release();
        _currentHeldObject = null;
    }

    private void ThrowObject(InputAction.CallbackContext context)
    {
        if (currentState != WitchAttackState.Holding)
            return;

        if (_currentHeldObject == null)
            return;

        Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, throwDistance);
        var hitPoint = hit.point;
        if (hit.collider == null)
        {
            hitPoint = _cameraTransform.position + _cameraTransform.forward * throwDistance;
        }

        var throwDirection = (hitPoint - _currentHeldObject.transform.position).normalized;

        _currentHeldObject.Throw(throwDirection * throwForce);
        _currentHeldObject = null;
        currentState = WitchAttackState.None;

        AnimateWand(throwWandRotationPunch, Ease.OutBack);
    }

    private void AnimateWand(Vector3 punchEulerRotation, Ease returnEase)
    {
        if (wandTransform == null) return;

        if (_wandMotionHandle.IsActive())
        {
            _wandMotionHandle.Cancel();
        }

        Quaternion targetPunch = Quaternion.Euler(punchEulerRotation);
        wandTransform.localRotation = targetPunch;

        _wandMotionHandle = LMotion.Create(targetPunch, Quaternion.identity, wandAnimDuration)
            .WithEase(returnEase)
            .BindToLocalRotation(wandTransform);
    }

    private void FixedUpdate()
    {
        LookAtObjects();
    }

    private void LookAtObjects()
    {
        if (currentState == WitchAttackState.Holding)
        {
            ClearLookedAtTarget();
            return;
        }

        if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, grabDistance, pickupLayer))
        {
            hit.collider.TryGetComponent<PickableObject>(out _currentLookedAtObject);
        }
        else
        {
            _currentLookedAtObject = null;
        }

        if (_previousLookedAtObject != null && _previousLookedAtObject != _currentLookedAtObject)
        {
            _previousLookedAtObject.SetHighlight(false);
        }

        if (_currentLookedAtObject != null)
        {
            _currentLookedAtObject.SetHighlight(true, highlightIntensity);
            _previousLookedAtObject = _currentLookedAtObject;
        }
        else
        {
            _previousLookedAtObject = null;
        }
    }

    private void ClearLookedAtTarget()
    {
        if (_previousLookedAtObject != null)
        {
            _previousLookedAtObject.SetHighlight(false);
            _previousLookedAtObject = null;
        }
        _currentLookedAtObject = null;
    }
}