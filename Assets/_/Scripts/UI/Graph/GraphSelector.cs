using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using XCharts.Runtime;

public class GraphSelector : MonoBehaviour
{
    [SerializeField] List<ResourceChart> charts;

    private void OnEnable()
    {
        ShowChart(0);
    }
    private void OnDisable()
    {
        ShowChart(-1);
    }
    public void ShowChart(int index)
    {
        for (int i = 0; i < charts.Count; i++)
        {
            if (i == index)
            {
                charts[i].Show();
            }
            else
            {
                charts[i].Hide();
            }
        }
    }
}
