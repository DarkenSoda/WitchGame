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

    [Header("Animation Settings")]
    [SerializeField] private Ease easeType = Ease.OutQuad;
    [SerializeField] private float animationDuration = 0.25f;

    [Header("Highlight Settings")]
    [SerializeField] private Material highlightMaterial;
    [SerializeField] private float highlightIntensity = 1.0f;

    private const string _highlightProperty = "_Scale";

    private Transform _cameraTransform;
    private PickableObject _currentHeldObject;
    private WitchAttackState currentState;
    private PickableObject _currentLookedAtObject;
    private PickableObject _previousLookedAtObject;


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

        currentState = WitchAttackState.Holding;

        if (_currentLookedAtObject == null)
            return;
        _currentHeldObject = _currentLookedAtObject.GetComponent<PickableObject>();
        if (_currentHeldObject == null)
            return;
        _currentHeldObject.Grab(holdpoint, animationDuration, easeType);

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

        // Handle shader highlight transitions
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
