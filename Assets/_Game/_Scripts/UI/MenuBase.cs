using System;
using UnityEngine;
using UnityEngine.UI;

public abstract class MenuBase : MonoBehaviour, IMenu
{
    [Header("Menu Base")]
    [SerializeField] private Button backButton;

    public event Action OnBackPressed;

    public bool IsVisible => gameObject.activeSelf;

    protected virtual void Awake()
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(InvokeBack);
        }
    }

    protected virtual void OnDestroy()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveListener(InvokeBack);
        }
    }

    public virtual void Show()
    {
        gameObject.SetActive(true);
    }

    public virtual void Hide()
    {
        gameObject.SetActive(false);
    }

    protected void InvokeBack()
    {
        OnBackPressed?.Invoke();
    }
}
