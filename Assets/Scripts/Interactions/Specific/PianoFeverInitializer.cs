using Cinemachine;
using System.Collections;
using UnityEngine;
using static UnityEngine.Audio.GeneratorInstance;

public class PianoFeverInitializer : Interactable
{
    [SerializeField] private CinemachineVirtualCamera _sittingCamera;
    [SerializeField] private DialogueSequenceScriptable _dialogue;
    [SerializeField] private PianoFeverSetup _setup;

    protected override void Interact()
    {
        StartCoroutine(SittingAnimation());
    }

    private IEnumerator SittingAnimation()
    {
        InputProvider.Instance.TurnOffGameplayMaps();
        PlayerObjects.Instance.PlayerEquipment.ChangeItem(ItemType.NONE);
        _interactionHitbox.gameObject.SetActive(false);

        _sittingCamera.enabled = true;
        PlayerObjects.Instance.PlayerVirtualCamera.enabled = false;
        yield return null;

        while (CameraManager.Instance.CameraBrain.IsBlending)
        {
            yield return null;
        }
        yield return new WaitForSeconds(0.5f);

        if (_dialogue != null)
        {
            DialogueManager.DisplayDialogue(_dialogue);
            yield return new WaitForSeconds(_dialogue.GetDialogueDuration() + 0.5f);
        }

        HUD.Instance.Blink.PlayCloseEyes(1.0f);
        yield return new WaitForSeconds(1f);

        yield return new WaitForSeconds(0.5f);
        HUD.Instance.MiddlePointer.SetActive(false);
        InputProvider.Instance.UnlockCursor();
        _setup.Play();

        HUD.Instance.Blink.PlayOpenEyes(1.0f);
        yield return new WaitForSeconds(1f);
    }
}
