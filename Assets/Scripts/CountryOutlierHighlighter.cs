using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Finds Tukey outliers for the active country metric and highlights their bars.
/// Supply one OutlierBar per country after the chart has been built.
/// </summary>
public sealed class CountryOutlierHighlighter : MonoBehaviour
{
    // One country's data for the calculation: its name, value, and the bar to recolour.
    [Serializable]
    public sealed class OutlierBar
    {
        public string countryName;
        public float value;
        public Renderer barRenderer;
    }

    [SerializeField] private Color outlierColor = new Color(1f, 0.25f, 0.1f, 1f); // highlight colour (set to yellow in the scene)

    // Remembers each recoloured renderer's original property block, so the highlight can be undone.
    private readonly Dictionary<Renderer, MaterialPropertyBlock> originalBlocks =
        new Dictionary<Renderer, MaterialPropertyBlock>();
    private readonly List<string> lastOutlierNames = new List<string>(); // names found by the last run
    private List<OutlierBar> bars = new List<OutlierBar>();              // the current data set

    public IReadOnlyList<string> LastOutlierNames { get { return lastOutlierNames; } }

    // ADDED by [YOUR NAME]: expose the quartiles and fences so FR6 can be checked against a spreadsheet.
    public float LastQ1 { get; private set; }
    public float LastQ3 { get; private set; }
    public float LastLowerFence { get; private set; }
    public float LastUpperFence { get; private set; }

    /// <summary>Replace the country values/renderers, clearing any prior highlight.</summary>
    public void SetBars(IEnumerable<OutlierBar> newBars)
    {
        ResetHighlight();
        bars = newBars == null ? new List<OutlierBar>() : newBars.Where(b => b != null).ToList();
    }

    /// <summary>
    /// Uses Tukey fences from median-of-halves quartiles. Values exactly on a fence
    /// are not outliers; non-finite values are ignored.
    /// </summary>
    public List<string> HighlightOutliers()
    {
        ResetHighlight();

        // Ignore invalid numbers, and need at least four values for quartiles to mean anything.
        List<OutlierBar> valid = bars.Where(b => !float.IsNaN(b.value) && !float.IsInfinity(b.value)).ToList();
        if (valid.Count < 4) return new List<string>();

        // Sort the values, then split into a lower half and an upper half.
        // For an odd count the middle value belongs to neither half.
        List<float> sorted = valid.Select(b => b.value).OrderBy(v => v).ToList();
        int midpoint = sorted.Count / 2;
        int upperStart = sorted.Count % 2 == 0 ? midpoint : midpoint + 1;
        float q1 = Median(sorted, 0, midpoint);                              // median of the lower half
        float q3 = Median(sorted, upperStart, sorted.Count - upperStart);    // median of the upper half
        float iqr = q3 - q1;                                                 // interquartile range
        float lowerFence = q1 - 1.5f * iqr;
        float upperFence = q3 + 1.5f * iqr;
        LastQ1 = q1; LastQ3 = q3; LastLowerFence = lowerFence; LastUpperFence = upperFence; // ADDED by [YOUR NAME]

        // Anything outside the fences is an outlier: record its name and recolour its bar.
        foreach (OutlierBar bar in valid)
        {
            if (bar.value < lowerFence || bar.value > upperFence)
            {
                lastOutlierNames.Add(bar.countryName ?? string.Empty);
                ApplyHighlight(bar.barRenderer);
            }
        }
        return new List<string>(lastOutlierNames);
    }

    // Restores every recoloured bar to its original property block and forgets the results.
    public void ResetHighlight()
    {
        foreach (KeyValuePair<Renderer, MaterialPropertyBlock> entry in originalBlocks)
            if (entry.Key != null) entry.Key.SetPropertyBlock(entry.Value);
        originalBlocks.Clear();
        lastOutlierNames.Clear();
    }

    // Recolours one bar, after saving its original block so it can be restored.
    private void ApplyHighlight(Renderer target)
    {
        if (target == null || originalBlocks.ContainsKey(target) || target.sharedMaterial == null) return;
        int colorProperty = GetColorProperty(target.sharedMaterial);
        if (colorProperty == 0) return; // material has no colour property we know about

        MaterialPropertyBlock original = new MaterialPropertyBlock();
        target.GetPropertyBlock(original);
        originalBlocks.Add(target, original);

        MaterialPropertyBlock highlighted = new MaterialPropertyBlock();
        target.GetPropertyBlock(highlighted);
        highlighted.SetColor(colorProperty, outlierColor);
        target.SetPropertyBlock(highlighted);
    }

    // Finds the right colour property name: URP materials use _BaseColor, built-in ones use _Color.
    private static int GetColorProperty(Material material)
    {
        if (material.HasProperty("_BaseColor")) return Shader.PropertyToID("_BaseColor");
        if (material.HasProperty("_Color")) return Shader.PropertyToID("_Color");
        return 0;
    }

    // Median of 'count' values starting at index 'start' in an already-sorted list.
    private static float Median(IList<float> values, int start, int count)
    {
        int middle = start + count / 2;
        return count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2f;
    }
}
