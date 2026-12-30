using UnityEngine;

public class GlitchedDivorcePapers : GlitchedNote
{
    protected override bool WasAlreadyRead => GameState.Instance.ReadDivorcePapers;

    PlayerEquipment Equipment => PlayerObjects.Instance.PlayerEquipment;

    protected override void SetGameStateValue()
    {
        if (GameState.Instance.ReadDivorcePapers)
        {
            return;
        }

        GameState.Instance.ReadDivorcePapers = true;
        GameState.Instance.OnDivorcePapersRead?.Invoke();

        if (Equipment.SpawnedItemInHand?.ItemType == ItemType.PHONE)
        {
            Equipment.ChangeItem(ItemType.NONE);
        }
    }
}