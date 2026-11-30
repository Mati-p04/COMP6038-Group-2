// AI-assisted initial implementation for the Talk to Stats Columns module.
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WeiguoCountryColumns : MonoBehaviour
{
    public enum Metric { LifeExpectancy, GdpPerCapita, Population }

    public sealed class CountryBar
    {
        public DavisCsvPreview.CountryRecord Record { get; }
        public Renderer Renderer { get; }

        internal CountryBar(DavisCsvPreview.CountryRecord record, Renderer renderer)
        {
            Record = record;
            Renderer = renderer;
        }
    }

    [SerializeField] private DavisCsvPreview dataSource;
    [SerializeField] private Material columnMaterial;

    private static readonly string[] Continents = { "Africa", "Americas", "Asia", "Europe", "Oceania" };
    private static readonly Color[] Palette =
    {
        new Color32(233, 159, 68, 255), new Color32(230, 110, 104, 255),
        new Color32(65, 180, 158, 255), new Color32(100, 152, 235, 255),
        new Color32(186, 137, 231, 255)
    };

    private readonly List<CountryBar> bars = new List<CountryBar>();
    private readonly List<Material> materials = new List<Material>();
    private readonly Dictionary<Collider, CountryBar> barsByCollider = new Dictionary<Collider, CountryBar>();
    private const float RowSpacing = 1.2f;
    private const int ColumnsPerRegion = 5;
    private const float RegionWidth = 7.7f;
    private const float ChartHeight = 5.5f;

    public event Action ViewChanged;
    public IReadOnlyList<CountryBar> Bars => bars;
    public int VisibleCount { get; private set; }
    public Metric CurrentMetric { get; private set; } = Metric.LifeExpectancy;
    public string ActiveContinent { get; private set; }

    private void Start()
    {
        if (dataSource == null || dataSource.Countries.Count == 0)
        {
            Debug.LogError("Columns needs records from the Gapminder CSV reader.", this);
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (columnMaterial == null && shader == null)
        {
            Debug.LogError("Assign a lit material to the Columns component.", this);
            return;
        }

        for (int i = 0; i < Continents.Length; i++)
        {
            var material = columnMaterial != null ? new Material(columnMaterial) : new Material(shader);
            material.color = Palette[i];
            materials.Add(material);
        }

        var rowsPerRegion = new int[Continents.Length];
        foreach (var record in dataSource.Countries)
        {
            int region = Array.IndexOf(Continents, record.Continent);
            if (region < 0)
            {
                Debug.LogWarning($"Unrecognised continent for {record.Country}: {record.Continent}", this);
                continue;
            }

            int slot = rowsPerRegion[region]++;
            float x = (region - (Continents.Length - 1) * 0.5f) * RegionWidth;
            x += (slot % ColumnsPerRegion - (ColumnsPerRegion - 1) * 0.5f) * RowSpacing;
            float z = (slot / ColumnsPerRegion) * RowSpacing;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = record.Country;
            cube.transform.SetParent(transform, false);
            cube.transform.localPosition = new Vector3(x, 0, z);
            var renderer = cube.GetComponent<Renderer>();
            renderer.sharedMaterial = materials[region];
            var bar = new CountryBar(record, renderer);
            bars.Add(bar);
            barsByCollider.Add(cube.GetComponent<Collider>(), bar);
        }

        SetMetric(CurrentMetric);
        TryFilterContinent(ActiveContinent);
    }

    public void SetMetric(Metric metric)
    {
        CurrentMetric = metric;
        double maxValue = 0;
        foreach (var bar in bars)
            maxValue = Math.Max(maxValue, MetricValue(bar.Record));

        foreach (var bar in bars)
        {
            float height = maxValue > 0 ? (float)(MetricValue(bar.Record) / maxValue) * ChartHeight : 0;
            height = Mathf.Max(0.015f, height);
            var t = bar.Renderer.transform;
            t.localScale = new Vector3(0.82f, height, 0.82f);
            var position = t.localPosition;
            position.y = height * 0.5f;
            t.localPosition = position;
        }
        ViewChanged?.Invoke();
    }

    public double MetricValue(DavisCsvPreview.CountryRecord record)
    {
        switch (CurrentMetric)
        {
            case Metric.GdpPerCapita: return record.GdpPerCapita;
            case Metric.Population: return record.Population;
            default: return record.LifeExpectancy;
        }
    }

    public bool TryFilterContinent(string continent)
    {
        string match = null;
        if (!string.IsNullOrWhiteSpace(continent))
        {
            match = Array.Find(Continents, name => string.Equals(name, continent.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == null) return false;
        }

        ActiveContinent = match;
        VisibleCount = 0;
        foreach (var bar in bars)
        {
            bool visible = match == null || bar.Record.Continent == match;
            bar.Renderer.gameObject.SetActive(visible);
            if (visible) VisibleCount++;
        }
        ViewChanged?.Invoke();
        return true;
    }

    public void ResetView()
    {
        SetMetric(Metric.LifeExpectancy);
        TryFilterContinent(null);
    }

    public bool TryGetBar(Collider hit, out CountryBar bar) => barsByCollider.TryGetValue(hit, out bar);

    public static Color ContinentColor(int index) => Palette[index];
    public static string ContinentName(int index) => Continents[index];
    public static int ContinentCount => Continents.Length;

    private void OnDestroy()
    {
        foreach (var material in materials)
            if (material != null) Destroy(material);
    }
}
