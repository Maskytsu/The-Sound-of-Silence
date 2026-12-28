using UnityEngine;

public class FenceGateLock : Unlockable
{
    [Space]
    [SerializeField] private Transform _lockTransform;

    private float _baseLockPosition;

    protected override void Awake()
    {
        base.Awake();
        _baseLockPosition = _lockTransform.localPosition.x;
    }

    protected override void SetupUnlockedVisuals()
    {
        _lockTransform.localPosition = new Vector3(2.325f, _lockTransform.localPosition.y, _lockTransform.localPosition.z);
    }

    protected override void SetupLockedVisuals()
    {
        _lockTransform.localPosition = new Vector3(_baseLockPosition, _lockTransform.localPosition.y, _lockTransform.localPosition.z);
    }
}