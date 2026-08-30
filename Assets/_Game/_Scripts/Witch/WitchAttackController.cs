using UnityEngine;
using UnityEngine.InputSystem;
using LitMotion;
using LitMotion.Extensions;

public enum witchAttackState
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

    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    [Header("Animation Settings")]
    [SerializeField] private Ease easeType = Ease.OutQuad;
    [SerializeField] private float animationDuration = 0.25f;
    private Rigidbody _currentHeldObject;
    private witchAttackState currentState;
    private GameObject _currentLookedAtObject;
    private GameObject _previousLookedAtObject;
    private void Start()
    {
        currentState = witchAttackState.None;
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
        if (currentState != witchAttackState.None)
            return;

        currentState = witchAttackState.Holding;

        if (_currentLookedAtObject == null)
            return;
        _currentHeldObject = _currentLookedAtObject.GetComponent<Rigidbody>();
        _currentHeldObject.transform.SetParent(holdpoint);
        _currentHeldObject.isKinematic = true;

        Vector3 startLocalPos = _currentHeldObject.transform.localPosition;

        LMotion.Create(startLocalPos, Vector3.zero, animationDuration)
            .WithEase(easeType)
            .BindToLocalPosition(_currentHeldObject.transform);

        Debug.Log("Grabbed Object: " + _currentHeldObject.name);
    }
    private void ReleaseObject(InputAction.CallbackContext context)
    {
        if (currentState != witchAttackState.Holding)
            return;

        currentState = witchAttackState.None;

        if (_currentHeldObject == null)
            return;

        _currentHeldObject = _currentHeldObject.GetComponent<Rigidbody>();
        _currentHeldObject.isKinematic = false;
        _currentHeldObject.transform.SetParent(null);
        _currentHeldObject = null;

    }
    private void ThrowObject(InputAction.CallbackContext context)
    {
        if (currentState != witchAttackState.Holding)
            return;

        if (_currentHeldObject == null)
            return;

        Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, grabDistance);
        if (hit.collider == null)
            return;

        var throwDirection = (hit.point - _currentHeldObject.transform.position).normalized;

        _currentHeldObject.isKinematic = false;
        _currentHeldObject.transform.SetParent(null);
        _currentHeldObject.AddForce(throwDirection * throwForce, ForceMode.Impulse);
        _currentHeldObject = null;
        currentState = witchAttackState.None;
    }

    private void FixedUpdate()
    {
        LookAtObjects();
    }
    private void LookAtObjects()
    {
        Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, grabDistance, pickupLayer);

        if (_previousLookedAtObject != null && (_previousLookedAtObject != _currentLookedAtObject || hit.collider == null))
        {
            _previousLookedAtObject.GetComponent<Renderer>().material.color = Color.white;
        }

        if (hit.collider != null)
        {
            _currentLookedAtObject = hit.collider.gameObject;
            _previousLookedAtObject = _currentLookedAtObject;
            _currentLookedAtObject.GetComponent<Renderer>().material.color = Color.red;
        }
        else
        {
            _currentLookedAtObject = null;
        }

    }

}
