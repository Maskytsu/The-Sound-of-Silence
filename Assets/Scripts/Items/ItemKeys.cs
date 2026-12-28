using FMODUnity;

public class ItemKeys : Item
{
    public override ItemType ItemType => ItemType.KEYS;

    private PlayerInteractor _playerInteractor;

    private void Start()
    {
        _playerInteractor = PlayerObjects.Instance.PlayerInteractor;
    }

    public override void UseItem()
    {
        if (_playerInteractor.PointedUnlockable != null)
        {
            RuntimeManager.PlayOneShot(FmodEvents.Instance.KeysUnlock);
            _playerInteractor.PointedUnlockable.OnInteract?.Invoke();
        }
        else if (_playerInteractor.PointedInteractable != null)
        {
            RuntimeManager.PlayOneShot(FmodEvents.Instance.KeysRumble);
            _playerInteractor.PointedInteractable.OnKeys?.Invoke();
        }
        else
        {
            RuntimeManager.PlayOneShot(FmodEvents.Instance.KeysRumble);
        }
    }
}