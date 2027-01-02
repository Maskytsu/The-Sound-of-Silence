using FMODUnity;
using System.Collections;
using UnityEngine;

public class AtticHumpscare : MonoBehaviour
{
    [SerializeField] private Trigger _playerTrigger;
    [SerializeField] private Transform _szafa;
    [SerializeField] private GameObject _soundPoint;
    [SerializeField] private Transform _standingSzafaPos;
    [SerializeField] private Transform _fallenSzafaPos;
    [Header("Animation")]
    [SerializeField, Min(0.01f)] private float _fallDuration = 0.7f;
    [SerializeField] private AnimationCurve _fallCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 2f));
    [SerializeField] private DialogueSequenceScriptable _afterFallAnimation;

    private void Start()
    {
        var gotHumpscared = GameState.Instance.GotHumpscaredOnAttic;
        _playerTrigger.gameObject.SetActive(!gotHumpscared);
        if (gotHumpscared)
        {
            _szafa.position = _fallenSzafaPos.position;
            _szafa.rotation = _fallenSzafaPos.rotation;
        }
        else
        {
            _playerTrigger.OnObjectTriggerEnter += Humpscare;
            _szafa.position = _standingSzafaPos.position;
            _szafa.rotation = _standingSzafaPos.rotation;
        }
    }

    private void Humpscare()
    {
        _playerTrigger.OnObjectTriggerEnter -= Humpscare;
        GameState.Instance.GotHumpscaredOnAttic = true;
        StartCoroutine(FallAnimation());
        RuntimeManager.PlayOneShotAttached(FmodEvents.Instance.SPT_AtticHumpscareCrush, _soundPoint);
    }

    private IEnumerator FallAnimation()
    {
        var elapsed = 0f;
        while (elapsed < _fallDuration)
        {
            elapsed += Time.deltaTime;
            SetSzafaPos(_fallCurve.Evaluate(Mathf.Clamp01(elapsed / _fallDuration)));
            yield return null;
        }
        SetSzafaPos(1f);

        DialogueManager.DisplayDialogue(_afterFallAnimation, 1.25f);
    }

    // 0 = standing, 1 = fallen
    private void SetSzafaPos(float t)
    {
        _szafa.SetPositionAndRotation(
            Vector3.LerpUnclamped(_standingSzafaPos.position, _fallenSzafaPos.position, t), 
            Quaternion.SlerpUnclamped(_standingSzafaPos.rotation, _fallenSzafaPos.rotation, t));
    }
}
