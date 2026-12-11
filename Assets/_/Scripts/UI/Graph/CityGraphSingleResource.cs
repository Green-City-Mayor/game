using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using XCharts.Runtime;

public class CityGraphSingleResource : ResourceChart
{
    [SerializeField] private LineChart chart;
    [SerializeField] private string resourceKey;
    [SerializeField] private string serieKey;
    [SerializeField] private Color serieColor;
    [SerializeField] private string formater;

    private CityDataCollector dataCollector;

    private void Awake()
    {
        dataCollector = FindAnyObjectByType<CityDataCollector>();
        dataCollector.OnCityDataInit += Init;
        dataCollector.OnCityDataUpdated += UpdateChart;
    }


    public override void Show()
    {
        chart.RefreshChart();
        chart.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        chart.gameObject.SetActive(false);
    }

    public override void Init()
    {
        chart.RemoveData();
        chart.RemoveAllSerie();
        List<float> data = dataCollector.GetCityResourceData(resourceKey);
        if (data == null) { return; }
        chart.AddXAxisData($"{data.Count - 1}");

        var serie = chart.AddSerie<Line>(serieKey, true, true);
        serie.lineStyle.color = serieColor;
        serie.itemStyle.color = serieColor;
        if (formater != null) { serie.itemStyle.numericFormatter = formater; }
        serie.AnimationEnable(false);
        serie.AddData(0, Round2DP(data.Last()));
    }
    public override void UpdateChart()
    {
        List<float> data = dataCollector.GetCityData.GetValueOrDefault(resourceKey, null);
        if (data == null || data.Count == 0) { return; }
        chart.AddXAxisData($"{data.Count - 1}");
        var serie = chart.GetSerie(serieKey);
        if (serie == null) { return; }
        serie.AddData(data.Count - 1, Round2DP(data.Last()));
    }
}
