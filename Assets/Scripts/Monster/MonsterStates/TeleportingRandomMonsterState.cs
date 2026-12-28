using NaughtyAttributes;
using System;
using System.Collections;
using UnityEngine;

public class TeleportingRandomMonsterState : MonsterState
{
    public event Action OnTpDestinationReached;

    [SerializeField] private Light _lightCone;
    [SerializeField] private MeshRenderer _eyeMesh;
    [SerializeField] private Material _eyeTpMaterial;
    [SerializeField] private Color _teleportingLightColor;
    [HorizontalLine, Header("Next states")]
    [SerializeField] private PatrolingPointMonsterState _patrolingPointState;
    [SerializeField] private WalkingRandomMonsterState _walkingState;
    [SerializeField, Range(0f, 1f)] private float _patrolingChance = 0.7f;

    private OccludedAudioEmitter _castingSound;
    private Material _savedEyeMaterial;
    private Color _savedColor;
    private float _savedIntensity;
    private Vector3 _savedPosition;

    protected virtual bool IsInstant => false;

    //---------------------------------------------------------------------------------------------------
    private Transform MonsterTransform => _stateMachine.MonsterTransform;
    //---------------------------------------------------------------------------------------------------
    #region Implementing abstract methods
    public override void EnterState()
    {
        if (IsInstant) TeleportInstant();
        else StartCoroutine(TeleportAnimated());
    }

    public override void StateUpdate() { }

    public override void ExitState()
    {
        OnTpDestinationReached = null;

        _castingSound?.EndAudio();
        LoadMonsterLook();
        StopAllCoroutines();
    }
    #endregion
    //---------------------------------------------------------------------------------------------------

    private void TeleportInstant()
    {
        MonsterTransform.position = TeleportDestination();
        SaveAndSwapMonsterLook();
        LoadMonsterLook();
        SelectNextState();
        OnTpDestinationReached?.Invoke();
    }

    private IEnumerator TeleportAnimated()
    {
        SaveAndSwapMonsterLook();

        _castingSound = AudioManager.PlayOneShotOccludedRI(FmodEvents.Instance.OCC_MonsterTPCast, MonsterTransform.gameObject, false);
        yield return new WaitForSeconds(2.5f);
        _castingSound.EndAudio();
        MonsterTransform.position = TeleportDestination();
        AudioManager.PlayOneShotOccludedRI(FmodEvents.Instance.OCC_MonsterTPDone, MonsterTransform.gameObject, false);
        yield return null;
        OnTpDestinationReached?.Invoke();
        yield return new WaitForSeconds(1.5f);

        LoadMonsterLook();
        SelectNextState();
    }

    private void SelectNextState()
    {
        if (MathUtils.RandomChance(_patrolingChance))
        {
            _stateMachine.ChangeState(_patrolingPointState);
            return;
        }
        _stateMachine.ChangeState(_walkingState);
    }

    protected virtual Vector3 TeleportDestination()
    {
        Vector3 tpDestination = _stateMachine.RandomDifferentPositionPoint();
        tpDestination.y = MonsterTransform.position.y;

        return tpDestination;
    }

    private void SaveAndSwapMonsterLook()
    {
        _savedEyeMaterial = _eyeMesh.material;
        _savedColor = _lightCone.color;

        _eyeMesh.material = _eyeTpMaterial;
        _lightCone.color = _teleportingLightColor;
    }

    private void LoadMonsterLook()
    {
        _eyeMesh.material = _savedEyeMaterial;
        _lightCone.color = _savedColor;
    }
}
