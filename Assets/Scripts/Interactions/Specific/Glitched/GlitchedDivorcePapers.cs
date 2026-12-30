using UnityEngine;

public class GlitchedDivorcePapers : GlitchedNote
{
    [SerializeField] private bool _isOnAttic;

    protected override bool WasAlreadyRead => GameState.Instance.ReadDivorcePapers;

    PlayerEquipment Equipment => PlayerObjects.Instance.PlayerEquipment;

    private void Start()
    {
        if (_isOnAttic)
        {
            var putOnAttic = GameState.Instance.PutDivorcePapersOnAttic;
            gameObject.SetActive(putOnAttic);
        }
        else
        {
            var tookFromBasePlace = GameState.Instance.ReadDivorcePapers;
            gameObject.SetActive(!tookFromBasePlace);
        }
    }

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

        if (!_isOnAttic)
        {
            Destroy(gameObject);
        }
    }
}