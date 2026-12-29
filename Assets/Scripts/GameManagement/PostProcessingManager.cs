using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PostProcessingManager : SingletonMonobehaviour<PostProcessingManager>
{
    [SerializeField] private Volume _gameplayVolume;
    [SerializeField] private SceneSetup _sceneSetup;
    [SerializeField] private float _minChromaticAberration = 0.25f;

    Tween _filmGrainTween;
    Tween _chromaticTween;

    private void Start()
    {
        if (_sceneSetup.IsDream || !GameState.Instance.TookPills) return;

        if (!_gameplayVolume.profile.TryGet(out FilmGrain filmGrain) || !_gameplayVolume.profile.TryGet(out ChromaticAberration chromaticAberration)) return;
        filmGrain.intensity.value = 0f;
        chromaticAberration.intensity.value = _minChromaticAberration;
    }

    private void OnDestroy()
    {
        _filmGrainTween?.Kill();
        _chromaticTween?.Kill();
    }

    public void TweenDownFilmGrain()
    {
        var duration = 4f;
        var delay = 1.5f;

        if (!_gameplayVolume.profile.TryGet(out FilmGrain filmGrain) || !_gameplayVolume.profile.TryGet(out ChromaticAberration chromaticAberration)) return;
        _filmGrainTween = DOTween.To(
            () => filmGrain.intensity.value, 
            x => filmGrain.intensity.value = x, 
            0f,
            duration).SetDelay(delay);
        _chromaticTween = DOTween.To(
            () => chromaticAberration.intensity.value,
            x => chromaticAberration.intensity.value = x,
            _minChromaticAberration,
            duration).SetDelay(delay);
    }
}