// AI-assisted initial implementation for the Talk to Stats Columns demo.
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(WeiguoCountryColumns), typeof(WeiguoColumnsOutlierBridge))]
public sealed class WeiguoColumnsDemo : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;

    private WeiguoCountryColumns chart;
    private WeiguoCountryColumns.CountryBar selectedBar;
    private Rect panel;
    private WeiguoColumnsOutlierBridge outliers;
    private string outlierStatus;

    private void Awake()
    {
        chart = GetComponent<WeiguoCountryColumns>();
        outliers = GetComponent<WeiguoColumnsOutlierBridge>();
        chart.ViewChanged += ClearStatus;
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null) return;

        viewCamera.transform.position = new Vector3(0, 22, -27);
        viewCamera.transform.LookAt(new Vector3(0, 2, 5));
        viewCamera.orthographic = true;
        viewCamera.clearFlags = CameraClearFlags.SolidColor;
        viewCamera.backgroundColor = new Color32(30, 37, 51, 255);
    }

    private void Update()
    {
        if (viewCamera == null) return;
        viewCamera.orthographicSize = Mathf.Max(12.8f, 22.5f / viewCamera.aspect);
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        Vector2 point = mouse.position.ReadValue();
        if (panel.Contains(new Vector2(point.x, Screen.height - point.y))) return;
        if (Physics.Raycast(viewCamera.ScreenPointToRay(point), out RaycastHit hit)
            && chart.TryGetBar(hit.collider, out var bar))
            selectedBar = bar;
        else
            selectedBar = null;
    }

    private void OnGUI()
    {
        panel = new Rect(12, 12, Mathf.Max(260, Mathf.Min(520, Screen.width - 24)), 215);
        GUILayout.BeginArea(panel, GUI.skin.box);
        GUILayout.Label("Talk to Stats  |  Columns demo  |  2007");
        GUILayout.Label($"{chart.VisibleCount} of {chart.Bars.Count} records  |  {chart.ActiveContinent ?? "All continents"}");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Life expectancy")) chart.SetMetric(WeiguoCountryColumns.Metric.LifeExpectancy);
        if (GUILayout.Button("GDP per capita")) chart.SetMetric(WeiguoCountryColumns.Metric.GdpPerCapita);
        if (GUILayout.Button("Population")) chart.SetMetric(WeiguoCountryColumns.Metric.Population);
        if (GUILayout.Button("Reset")) { chart.ResetView(); selectedBar = null; }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        for (int i = 0; i < WeiguoCountryColumns.ContinentCount; i++)
        {
            Color original = GUI.backgroundColor;
            GUI.backgroundColor = WeiguoCountryColumns.ContinentColor(i);
            string name = WeiguoCountryColumns.ContinentName(i);
            if (GUILayout.Button(name)) { chart.TryFilterContinent(name); selectedBar = null; }
            GUI.backgroundColor = original;
        }
        GUILayout.EndHorizontal();

        string metric = chart.CurrentMetric == WeiguoCountryColumns.Metric.GdpPerCapita ? "GDP per capita"
            : chart.CurrentMetric == WeiguoCountryColumns.Metric.Population ? "Population" : "Life expectancy (years)";
        GUILayout.Label($"Height: {metric}  |  Scale uses the full dataset");
        if (selectedBar != null && selectedBar.Renderer.gameObject.activeInHierarchy)
            GUILayout.Label($"{selectedBar.Record.Country}  |  {selectedBar.Record.Continent}  |  " +
                chart.MetricValue(selectedBar.Record).ToString("#,##0.###", CultureInfo.InvariantCulture));
        else
            GUILayout.Label("Click a column to inspect its value.");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Highlight outliers"))
        {
            var names = outliers.HighlightVisibleOutliers();
            outlierStatus = chart.VisibleCount < 4 ? "At least four visible records are required."
                : $"Outliers in the visible records: {names.Count} of {chart.VisibleCount}";
            if (names.Count > 0) Debug.Log("Columns outliers: " + string.Join(", ", names));
        }
        if (GUILayout.Button("Clear highlight"))
        {
            outliers.ClearHighlight();
            ClearStatus();
        }
        GUILayout.EndHorizontal();
        GUILayout.Label(outlierStatus ?? "1.5 × IQR on the selected metric and visible records.");
        GUILayout.EndArea();
    }

    private void ClearStatus() => outlierStatus = null;

    private void OnDestroy()
    {
        if (chart != null) chart.ViewChanged -= ClearStatus;
    }
}
