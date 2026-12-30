using NaughtyAttributes;
using System;
using UnityEngine;

public class GameState : SingletonMonobehaviour<GameState>
{
    public Action OnDivorcePapersRead;

    public bool MechanicChecked = false;
    public string MechanicMessaged = null;
    [Space]
    public string ClaireMessaged = null;
    public bool ClaireCalled = false;
    [Space]
    public bool PoliceChecked = false;
    public bool PoliceCalled = false;
    [Space]
    public bool TookPills = false;
    public bool TookKeys = false;
    [Space]
    public bool IsFewDaysLater = false;
    public bool LeapUnlocked = false;
    public bool GotHumpscaredOnAttic = false;
    public bool PutDivorcePapersOnAttic = false;
    [Space]
    public bool ReadConcertTicket = false;
    public bool ReadDivorcePapers = false;
    public bool ReadNewspaper = false;

    [Space]
    [SerializeField] private ContactScriptable _mechanicContact;
    [SerializeField] private ContactScriptable _claireInteractableContact;
    [SerializeField] private ContactScriptable _policeContact;
    [SerializeField] private ContactScriptable _policeInteractableContact;

    bool CalledForHelp => PoliceCalled || (ClaireCalled && ClaireMessaged != null);
    public bool HasRequirementsForGoodEnding => CalledForHelp && TookPills && ReadConcertTicket && ReadDivorcePapers && ReadNewspaper;

    public void CheckContactState(ContactScriptable contact, out bool? contactChecked, out string contactMessaged, out bool? contactCalled)
    {
        contactChecked = null;
        contactMessaged = null;
        contactCalled = null;

        if(contact == _mechanicContact)
        {
            contactChecked = MechanicChecked;
            contactMessaged = MechanicMessaged;
        }
        else if(contact == _claireInteractableContact)
        {
            contactMessaged = ClaireMessaged;
            contactCalled = ClaireCalled;
        }
        else if(contact == _policeContact || contact == _policeInteractableContact)
        {
            contactChecked = PoliceChecked;
            contactCalled = PoliceCalled;
        }
    }

    [Button]
    private void SetupGoodEnding() 
    {
        ClaireMessaged = "value";
        TookPills = true;
        ReadNewspaper = true;
    }

    [Button]
    private void SetupBadEnding()
    {
        ClaireMessaged = null;
        ClaireCalled = false;
        PoliceCalled = false;
        TookPills = false;
        ReadNewspaper = false;
    }
}
