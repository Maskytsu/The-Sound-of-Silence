using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PianoFeverMainUI : MonoBehaviour
{
    public Action OnMiss;

    [SerializeField] AudioSource mainAS;
    [SerializeField] TextMeshProUGUI tapCountsText;
    [SerializeField] TextMeshProUGUI countText;
    [SerializeField] Transform pianoLinesLayout;
    [Space]
    [SerializeField] PianoFeverLineUI pianoLinePrefab;

    List<PianoFeverLineUI> _spawnedPianoLines = new();
    Dictionary<string, int> _tapCounts = new();
    PianoFeverConfig _config;
    PianoFeverMap _map;

    public float CurrentTime => mainAS.clip != null ? mainAS.time : 0;

    public void PlayMap(PianoFeverConfig config, PianoFeverMap map)
    {
        _config = config;
        _map = map;

        BuildTapCounts();
        SpawnPianoLines();
        PrepareNodeData();
        StartCoroutine(StartMap());
    }

    public void UpdateTapCounts(PianoFeverTapResultData tapResult)
    {
        _tapCounts[tapResult != null ? tapResult.Name : "X"]++;
        FillTapCountsText();
    }

    void BuildTapCounts()
    {
        foreach (var tapResult in _config.TapResults)
        {
            _tapCounts.Add(tapResult.Name, 0);
        }
        _tapCounts.Add("X", 0);
        FillTapCountsText();
    }

    void SpawnPianoLines()
    {
        //for (int i = 0; i < _map.pianoLinesCount; i++)
        for (int i = 0; i < 1; i++)
        {
            var line = Instantiate(pianoLinePrefab, pianoLinesLayout);
            line.Setup(_config, _map, this);
            _spawnedPianoLines.Add(line);
        }
    }

    void PrepareNodeData()
    {
        foreach(var node in _map.nodes)
        {
            PianoFeverLineUI randomLine = _spawnedPianoLines[Random.Range(0, _spawnedPianoLines.Count)];
            randomLine.AssignNode(node);
        }
    }

    IEnumerator StartMap()
    {
        for (var i = 3; i >= 1; i--)
        {
            countText.SetText(i.ToString());
            yield return new WaitForSeconds(1f);
        }
        countText.gameObject.SetActive(false);

        mainAS.clip = _map.clip;
        mainAS.Play();
    }

    void FillTapCountsText()
    {
        string text = "";
        foreach (var kvp in _tapCounts)
        {
            text += $"{kvp.Key}: {kvp.Value}\n\n";
        }
        tapCountsText.text = text;
    }
}