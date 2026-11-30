// AI-assisted integration of the Talk to Stats chart and team outlier components.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(WeiguoCountryColumns), typeof(CountryOutlierHighlighter))]
public sealed class WeiguoColumnsOutlierBridge : MonoBehaviour
{
    private WeiguoCountryColumns chart;
    private CountryOutlierHighlighter highlighter;

    private void OnEnable()
    {
        chart = GetComponent<WeiguoCountryColumns>();
        highlighter = GetComponent<CountryOutlierHighlighter>();
        chart.ViewChanged += ClearHighlight;
    }

    private void OnDisable()
    {
        chart.ViewChanged -= ClearHighlight;
        ClearHighlight();
    }

    public IReadOnlyList<string> HighlightVisibleOutliers()
    {
        highlighter.SetBars(chart.Bars
            .Where(bar => bar.Renderer.gameObject.activeInHierarchy)
            .Select(bar => new CountryOutlierHighlighter.OutlierBar
            {
                countryName = bar.Record.Country,
                value = (float)chart.MetricValue(bar.Record),
                barRenderer = bar.Renderer
            }));
        return highlighter.HighlightOutliers();
    }

    public void ClearHighlight() => highlighter.ResetHighlight();
}
