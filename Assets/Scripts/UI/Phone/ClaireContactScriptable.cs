using NaughtyAttributes;
using UnityEngine;

[CreateAssetMenu(fileName = "ClaireContact", menuName = "ScriptableObjects/ClaireContact")]
public class ClaireContactScriptable : ContactScriptable
{
    [ShowIf(nameof(IsMessageable))] public Message MessageToSendIfTookPills;

    public override string SentMessage => GameState.Instance.TookPills ? MessageToSendIfTookPills.Text : MessageToSend.Text;
}
