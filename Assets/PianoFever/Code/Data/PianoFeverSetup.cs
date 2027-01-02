using UnityEngine;

[CreateAssetMenu(fileName = "PianoFeverSetup", menuName = "Piano Fever/Setup")]
public class PianoFeverSetup : ScriptableObject
{
    [field: SerializeField] public PianoFeverConfig Config { get; private set; }
    [field: SerializeField] public PianoFeverMap Map { get; private set; }
    [field: SerializeField] public PianoFeverMainUI UIPrefab { get; private set; }

    public void Play()
    {
        var spawnedUI = Instantiate(UIPrefab);
        spawnedUI.PlayMap(Config, Map);
    }
}
