using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ContactButton : MonoBehaviour
{
    [HideInInspector] public ContactScriptable Contact;
    [HideInInspector] public PhoneScreen PhoneScreen;
    [HideInInspector] public bool IsGlitched;

    [SerializeField] private TextMeshProUGUI _nameTMP;
    [SerializeField] private RawImage _pictureImage;
    [SerializeField] private GameObject _glitchOverlay;
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private GameObject _newOverlay;

    private void Start()
    {
        _nameTMP.text = Contact.Name;
        _pictureImage.texture = Contact.Picture;
        _glitchOverlay.SetActive(IsGlitched);
        _newOverlay.SetActive(Contact.IsNew && !CheckIfContactWasChecked());
    }

    public void CheckContact()
    {
        if (Contact.IsNew && !CheckIfContactWasChecked()) Contact.CheckNew();
        RuntimeManager.PlayOneShot(FmodEvents.Instance.PhoneContactButton);
        PhoneScreen.DisplayMessagesMenu(Contact);
    }

    private bool CheckIfContactWasChecked()
    {
        GameState.Instance.CheckContactState(Contact, out bool? contactChecked, out string contactMessaged, out bool? contactCalled);

        if (contactChecked != null)
        {
            if (!contactChecked.Value)
            {
                return false;
            }
            else
            {
                return true;
            }
        }
        else
        {
            Debug.LogError("Contact is new but it's state isn't handled. Returned as if it was checked.");
            return true;
        }
    }
}
