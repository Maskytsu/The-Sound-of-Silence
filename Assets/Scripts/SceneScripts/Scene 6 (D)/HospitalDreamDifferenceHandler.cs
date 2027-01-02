using UnityEngine;

public class HospitalDreamDifferenceHandler : MonoBehaviour
{
    [SerializeField] private GameObject[] _tookPillsObjects;
    [SerializeField] private GameObject[] _noPillsObjects;

    private void Start()
    {
        var tookPills = GameState.Instance.TookPills;
        foreach (var pillsObject in _tookPillsObjects)
        {
            pillsObject.SetActive(tookPills);
        }
        foreach (var pillsObject in _noPillsObjects)
        {
            pillsObject.SetActive(!tookPills);
        }
    }
}
