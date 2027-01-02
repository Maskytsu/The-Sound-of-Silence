using UnityEngine;

public class AtticDivorcePapersPlace : Interactable
{
    [SerializeField] private GlitchedDivorcePapers _atticDivorcePapers;
    [SerializeField] private DialogueSequenceScriptable _onPutDialogue;

    private void Start()
    {
        if (GameState.Instance.PutDivorcePapersOnAttic)
        {
            _interactionHitbox.gameObject.SetActive(false);
        }
    }

    protected override void Interact()
    {
        _interactionHitbox.gameObject.SetActive(false);
        _atticDivorcePapers.gameObject.SetActive(true);
        GameState.Instance.PutDivorcePapersOnAttic = true;
        DialogueManager.DisplayDialogue(_onPutDialogue);
    }
}
