using FMODUnity;
using System.Collections;
using UnityEngine;

public class Trapdoor : Interactable
{
    [SerializeField] private bool _toAttic;
    [SerializeField] private PlayerTargetTransform _teleportPTT;
    [SerializeField] private Blackout _blackoutPrefab;

    private void Start()
    {
        UpdateInteractionHitbox();
        GameState.Instance.OnDivorcePapersRead += UpdateInteractionHitbox;
    }

    protected override void Interact()
    {
        PlayerObjects.Instance.PlayerMovement.SetDashLocked(_toAttic);
        StartCoroutine(TeleportPlayer());
    }

    private void UpdateInteractionHitbox()
    {
        _interactionHitbox.gameObject.SetActive(GameState.Instance.ReadDivorcePapers);
    }

    private IEnumerator TeleportPlayer()
    {
        Blackout blackoutBackground = Instantiate(_blackoutPrefab);
        blackoutBackground.SetAlphaToZero();

        InputProvider.Instance.TurnOffPlayerMaps();
        AudioManager.Instance.PauseGameplaySounds(true, true);
        RuntimeManager.PlayOneShot(FmodEvents.Instance.UITrapdoorSound);
        yield return StartCoroutine(blackoutBackground.FadeToAlpha(1f, 1f));
        yield return new WaitForSeconds(0.35f);
        _teleportPTT.TeleportPlayerToThis();
        yield return new WaitForSeconds(0.35f);
        AudioManager.Instance.UnpauseGameplaySounds(true, true);
        yield return StartCoroutine(blackoutBackground.FadeToAlpha(0f, 1f, true));
        InputProvider.Instance.TurnOnPlayerMaps();
    }
}
