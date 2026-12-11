using System.Linq;
using UnityEngine;
using XCharts.Runtime;
using Tooltip = XCharts.Runtime.Tooltip;
public class CityGraphAllData : ResourceChart
{
    private const string moneyKey = "Money ($100,000)";
    private const string populationKey = "Population (10,000)";
    [SerializeField] private LineChart chart;
    private CityDataCollector dataCollector;

    private void Awake()
    {
        dataCollector = FindAnyObjectByType<CityDataCollector>();
        dataCollector.OnCityDataInit += Init;
        dataCollector.OnCityDataUpdated += UpdateChart;
    }
    public override void Show()
    {
        if (chart.gameObject.activeSelf) { return; }
        chart.RefreshChart();
        chart.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        if (!chart.gameObject.activeSelf) { return; }
        chart.gameObject.SetActive(false);
    }
    public override void Init()
    {
        var data = dataCollector.GetCityData;
        //Debug.Log("Init: " + string.Join(", ", data.Keys.ToArray()));
        var title = chart.EnsureChartComponent<Title>();
        var tooltip = chart.EnsureChartComponent<Tooltip>();
        tooltip.numericFormatter = "F2";
        title.text = "City Data";
        chart.RemoveData();        
        chart.RemoveAllSerie();
        chart.AddXAxisData($"{data.First().Value.Count - 1}");
        foreach (var item in data.Reverse())
        {
            string serieName = item.Key;
            if (item.Key == "Money")
            {
                serieName = moneyKey;
                var serie = chart.AddSerie<Line>(serieName, true, true);
                serie.AnimationEnable(false);
                serie.AddData(0, Round2DP(item.Value.Last() / 100000));
            }
            else if (item.Key == "Population")
            {
                serieName = populationKey;
                var serie = chart.AddSerie<Line>(serieName, true, true);
                serie.AnimationEnable(false);
                serie.AddData(0, Round2DP(item.Value.Last() / 10000));
            }
            else
            {
                var serie = chart.AddSerie<Line>(serieName, true, true);
                serie.AnimationEnable(false);
                serie.AddData(0, item.Value[0]);
            }
        }
    }
    public override void UpdateChart()
    {        
        var data = dataCollector.GetCityData;
        chart.AddXAxisData($"Turn {data.First().Value.Count - 1}");
        foreach ((var key, var value) in data)
        {
            if (key == "Money")
            {
                float newDataPoint = Round2DP(value[value.Count - 1] / 100000);
                var serie = chart.series.Find(s => s.serieName == moneyKey);
                if (serie != null)
                {
                    serie.AddData(value.Count - 1, newDataPoint);
                }
            }
            else if (key == "Population")
            {
                float newDataPoint = Round2DP(value[value.Count - 1] / 10000);
                var serie = chart.series.Find(s => s.serieName == populationKey);
                if (serie != null)
                {
                    serie.AddData(value.Count - 1, newDataPoint);
                }
            }
            else
            {
                float newDataPoint = Round2DP(value[value.Count - 1]);                    
                var serie = chart.series.Find(s => s.serieName == key);
                if (serie != null)
                {
                    serie.AddData(value.Count - 1, newDataPoint);
                }
            }

        }

    }    
}
