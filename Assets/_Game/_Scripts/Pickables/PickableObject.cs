using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

public enum PickableState
{
    Idle,
    Grabbed,
    Thrown
}

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Renderer))]
public class PickableObject : MonoBehaviour
{
    [Header("Highlight Settings")]
    [SerializeField] private int highlightMaterialIndex = 1;
    [SerializeField] private Material highlightMaterial;
    private const string highlightProperty = "_Scale";

    private Rigidbody _rb;
    private Renderer _renderer;
    private MotionHandle _tweenHandle;

    public PickableState CurrentState { get; private set; } = PickableState.Idle;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _renderer = GetComponent<Renderer>();

        if(_renderer != null)
        {
             _renderer.materials = new Material[] { _renderer.material, highlightMaterial};
             _renderer.materials[highlightMaterialIndex].SetFloat(highlightProperty, 0f);
        }
    }

    public void Grab(Transform holdPoint, float duration, Ease easeType)
    {
        CancelActiveTween();

        CurrentState = PickableState.Grabbed;
        transform.SetParent(holdPoint);
        _rb.isKinematic = true;

        _tweenHandle = LMotion.Create(transform.localPosition, Vector3.zero, duration)
            .WithEase(easeType)
            .BindToLocalPosition(transform);
    }

    public void Release()
    {
        CancelActiveTween();

        CurrentState = PickableState.Idle;
        transform.SetParent(null);
        _rb.isKinematic = false;
    }

    public void Throw(Vector3 force)
    {
        CancelActiveTween();

        CurrentState = PickableState.Thrown;
        transform.SetParent(null);
        _rb.isKinematic = false;
        _rb.AddForce(force, ForceMode.Impulse);
    }

    public void SetHighlight(bool enable, float intensity = 1.0f)
    {
        if (_renderer != null && _renderer.materials.Length > highlightMaterialIndex)
        {
            _renderer.materials[highlightMaterialIndex].SetFloat(highlightProperty, enable ? intensity : 0f);
        }
    }

    private void CancelActiveTween()
    {
        if (_tweenHandle.IsActive())
        {
            _tweenHandle.Cancel();
        }
    }

    private void OnDestroy()
    {
        CancelActiveTween();
    }

    private void OnCollisionStay(Collision collision)
    {
        if (CurrentState == PickableState.Thrown)
        {
            if (_rb.linearVelocity.sqrMagnitude < 0.01f)
            {
                CurrentState = PickableState.Idle;
                _rb.isKinematic = true;
            }
        }
    }
}
