using DG.Tweening;
using NaughtyAttributes;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public abstract class Unlockable : MonoBehaviour
{
    [SerializeField] protected InteractionHitbox _unlockableHitbox;
    [SerializeField] protected InteractionHitbox _interactableHitbox;
    [SerializeField] private Interactable _interactable;
    [Space]
    [SerializeField] private Canvas _promptUnlock;
    [Space]
    [SerializeField] private UnityEvent OnUnlockUE = new();

    protected bool _locked = true;
    protected string GizmoIconName => "RedInteractionIcon.png";
    private Tween _promptFadeTween;
    private CanvasGroup _promptUnlockGroup;
    private ILockable _lockable;

    public InteractionHitbox UnlockableHitbox => _unlockableHitbox;
    public InteractionHitbox InteractableHitbox => _interactableHitbox;

    protected virtual void SetupUnlockedVisuals() { }

    protected virtual void SetupLockedVisuals() { }

    // === Unity methods

    protected virtual void Awake()
    {
        _unlockableHitbox.OnPointed += ShowPrompt;
        _unlockableHitbox.OnUnpointed += HidePrompt;
        _unlockableHitbox.OnInteract += SetUnlocked;
        _interactableHitbox.OnKeys += SetLocked;

        _promptUnlock.enabled = true;
        _promptUnlockGroup = _promptUnlock.GetComponent<CanvasGroup>();
        _lockable = _interactable.GetComponent<ILockable>();
    }

    private void Start()
    {
        _interactable.SetupOutline(UIColors.Instance.UnlockableOutline);
    }

    // === Swapping state

    [Button]
    private void SetUnlocked()
    {
        if (!_locked) return;

        OnUnlockUE?.Invoke();
        _interactable.SetupOutline();
        _locked = false;
        HidePrompt();
        SetupUnlockedVisuals();
        StartCoroutine(UpdateInteractableHitboxDelayed());
    }

    [Button]
    private void SetLocked()
    {
        if (_locked || !_lockable.CanBeLocked) return;

        _interactable.SetupOutline(UIColors.Instance.UnlockableOutline);
        _locked = true;
        SetupLockedVisuals();
        StartCoroutine(UpdateInteractableHitboxDelayed());
    }

    protected IEnumerator UpdateInteractableHitboxDelayed()
    {
        yield return new WaitForSeconds(0.25f);
        _interactableHitbox.gameObject.SetActive(!_locked);
        _unlockableHitbox.gameObject.SetActive(_locked);
    }

    // === Prompts

    protected void ShowPrompt()
    {
        if (!_locked) return;

        _interactable.Outline.enabled = true;

        _promptFadeTween?.Kill();
        _promptFadeTween = _promptUnlockGroup.DOFade(1.0f, 0.2f);
    }

    protected void HidePrompt()
    {
        _interactable.Outline.enabled = false;

        _promptFadeTween?.Kill();
        _promptFadeTween = _promptUnlockGroup.DOFade(0.0f, 0.2f);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (SceneViewGizmoSettings.DrawInteractableGizmo && _unlockableHitbox != null)
        {
            if (!SceneViewGizmoSettings.DivideInteractableGizmo)
            {
                Gizmos.DrawIcon(_unlockableHitbox.transform.position, "WhiteInteractionIcon.png", true);
                return;
            }

            if (_unlockableHitbox.gameObject.activeSelf) Gizmos.DrawIcon(_unlockableHitbox.transform.position, GizmoIconName, true);
            else Gizmos.DrawIcon(_unlockableHitbox.transform.position, "TransInteractionIcon.png", true);
        }
    }
#endif
}
