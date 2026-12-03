using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

public class VisualisationController : MonoBehaviour
{
    public static VisualisationController Instance; // reached from CommandPipeline, ActionTester

    ColumnData[] columns;                    // every column in the scene, including hidden ones
    CountryOutlierHighlighter highlighter;   // team component that finds and colours outliers

    public string currentVariable = "lifeExpectancy"; // which variable the height currently shows
    [SerializeField] float minHeight = 0.2f;          // shortest column
    [SerializeField] float maxHeight = 5f;            // tallest column
    [SerializeField] float animationSpeed = 4f;       // how quickly columns move to a new height

    void Awake()
    {
        Instance = this;
        // Use the highlighter on this object, or add one if it is missing.
        highlighter = GetComponent<CountryOutlierHighlighter>();
        if (highlighter == null) highlighter = gameObject.AddComponent<CountryOutlierHighlighter>();
    }

    // Finds all columns once (including inactive ones, so reset can bring them back).
    void EnsureColumns()
    {
        if (columns == null || columns.Length == 0)
            columns = FindObjectsByType<ColumnData>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    // The single entry point. Every action goes through here and returns a
    // message describing what happened (shown in the feedback panel).
    public string Execute(ActionCommand cmd)
    {
        EnsureColumns();
        if (columns.Length == 0) return "No columns found yet.";

        switch (cmd.action)
        {
            case "filter":             return Filter(cmd);
            case "reset":              return ResetAll();
            case "remap_height":       return Remap(cmd);
            case "highlight_outliers": return HighlightOutliers(cmd);
            case "inspect":            return Inspect(cmd);
            default:                   return "Not implemented yet: " + cmd.action;
        }
    }

    // ---------- Filter (FR3) ----------
    string Filter(ActionCommand cmd)
    {
        if (cmd.column != "continent" && !IsNumeric(cmd.column))
            return "Unknown column: " + cmd.column;

        ClearHighlights(); // a highlight for the old view would be wrong now

        int shown = 0;
        foreach (var c in columns)
        {
            bool match = Matches(c.country, cmd);
            c.gameObject.SetActive(match); // hide or show; nothing is destroyed
            if (match) shown++;
        }
        if (InspectPanel.Instance != null) InspectPanel.Instance.Hide();
        return $"Filter: {cmd.column} {cmd.op} {cmd.value} ({shown} countries shown)";
    }

    // ---------- Reset (FR7) ----------
    string ResetAll()
    {
        ClearHighlights();
        foreach (var c in columns) c.gameObject.SetActive(true); // show every country again
        if (InspectPanel.Instance != null) InspectPanel.Instance.Hide();
        SetHeights("lifeExpectancy"); // back to the default height variable
        return "View reset";
    }

    // ---------- Remap height (FR4) ----------
    string Remap(ActionCommand cmd)
    {
        string variable = Aliases.ToVariable(cmd.variable); // "income" -> "gdpPerCapita"
        if (variable == null) return "Unknown variable: " + cmd.variable;

        ClearHighlights();
        SetHeights(variable);
        return "Height now shows: " + variable + (variable == "lifeExpectancy" ? "" : " (log scale)");
    }

    // The value used for height. GDP and population are very skewed, so they use
    // a log10 scale; otherwise a few huge countries would flatten all the others.
    static float HeightValue(Country c, string variable)
    {
        float v = GetValue(c, variable);
        return variable == "lifeExpectancy" ? v : Mathf.Log10(Mathf.Max(1f, v));
    }

    // Sets every column's target height for the chosen variable.
    void SetHeights(string variable)
    {
        currentVariable = variable;

        // The scale uses ALL countries, so hiding some with a filter does not change it.
        float min = columns.Min(c => HeightValue(c.country, variable));
        float max = columns.Max(c => HeightValue(c.country, variable));

        foreach (var c in columns)
        {
            float t = Mathf.InverseLerp(min, max, HeightValue(c.country, variable)); // 0..1
            c.targetHeight = Mathf.Lerp(minHeight, maxHeight, t);                    // Update() animates to it
        }
    }

    // ---------- Outliers (FR6), using the team's CountryOutlierHighlighter ----------
    string HighlightOutliers(ActionCommand cmd)
    {
        // Use the variable the user named, or whatever the height currently shows.
        string variable = Aliases.ToVariable(cmd.variable) ?? currentVariable;

        // Only the countries currently visible take part in the calculation.
        var visible = columns.Where(c => c.gameObject.activeInHierarchy).ToList();
        if (visible.Count < 4)
            return "Need at least four visible countries to find outliers";

        // Give the highlighter one entry per visible country: name, RAW value, renderer.
        highlighter.SetBars(visible.Select(c => new CountryOutlierHighlighter.OutlierBar
        {
            countryName = c.country.name,
            value = GetValue(c.country, variable), // raw values, not the log-scaled heights
            barRenderer = c.GetComponent<Renderer>()
        }));
        List<string> names = highlighter.HighlightOutliers(); // applies the highlight colour

        // Dim every other column so the highlighted ones stand out.
        foreach (var c in columns)
        {
            c.isOutlier = names.Contains(c.country.name);
            c.dimmed = names.Count > 0 && !c.isOutlier; // only dim if something is highlighted
            ApplyColour(c);
        }

        // Log the quartiles and fences: this is the evidence for checking FR6 in a spreadsheet.
        Debug.Log($"Outliers ({variable}, {visible.Count} countries): " +
                  $"Q1={highlighter.LastQ1:F2}, Q3={highlighter.LastQ3:F2}, " +
                  $"fences {highlighter.LastLowerFence:F2} to {highlighter.LastUpperFence:F2}. " +
                  string.Join(", ", names));

        if (names.Count == 0)
            return $"No outliers in {variable} among {visible.Count} countries";
        return $"{names.Count} outliers in {variable}: " + string.Join(", ", names.Take(5));
    }

    // Removes any outlier highlight and restores normal colours.
    void ClearHighlights()
    {
        highlighter.ResetHighlight();
        foreach (var c in columns)
        {
            c.isOutlier = false;
            c.dimmed = false;
            ApplyColour(c);
        }
    }

    // Sets a column's colour from its state: normal continent colour, or greyed out.
    static void ApplyColour(ColumnData c)
    {
        var rend = c.GetComponent<Renderer>();
        rend.material.color = c.dimmed
            ? Color.Lerp(c.baseColour, Color.grey, 0.8f)
            : c.baseColour;
    }

    // ---------- Inspect (FR5, by command) ----------
    string Inspect(ActionCommand cmd)
    {
        foreach (var c in columns)
        {
            if (string.Equals(c.country.name, cmd.country, System.StringComparison.OrdinalIgnoreCase))
            {
                c.gameObject.SetActive(true); // make sure it is visible even if filtered out
                if (InspectPanel.Instance != null)
                    InspectPanel.Instance.Show(c.country, c.GetComponent<Renderer>().bounds.max);
                return "Inspecting " + c.country.name;
            }
        }
        return "Country not found: " + cmd.country;
    }

    // ---------- Helpers ----------

    // True if the name is one of the three numeric variables.
    static bool IsNumeric(string col) =>
        col == "lifeExpectancy" || col == "gdpPerCapita" || col == "population";

    // Reads one numeric variable from a country.
    static float GetValue(Country c, string col)
    {
        switch (col)
        {
            case "lifeExpectancy": return c.lifeExpectancy;
            case "gdpPerCapita":   return c.gdpPerCapita;
            default:               return c.population;
        }
    }

    // Decides whether a country passes the filter in the command.
    static bool Matches(Country c, ActionCommand cmd)
    {
        // Continent filter: case-insensitive name match.
        if (cmd.column == "continent")
            return string.Equals(c.continent, cmd.value, System.StringComparison.OrdinalIgnoreCase);

        // Numeric filter: convert the text value to a number (invariant culture = "." decimals).
        if (!float.TryParse(cmd.value, NumberStyles.Float, CultureInfo.InvariantCulture, out float target))
            return true; // unreadable number: do not hide anything

        float v = GetValue(c, cmd.column);
        switch (cmd.op)
        {
            case "gt": return v > target;
            case "lt": return v < target;
            default:   return Mathf.Approximately(v, target); // "eq"
        }
    }

    // ---------- Height animation ----------
    // Every frame, move each column a little closer to its target height.
    void Update()
    {
        if (columns == null) return;

        foreach (var c in columns)
        {
            Transform t = c.transform;
            // Lerp gives a smooth, decelerating movement; Time.deltaTime makes it frame-rate independent.
            float h = Mathf.Lerp(t.localScale.y, c.targetHeight, Time.deltaTime * animationSpeed);
            t.localScale = new Vector3(t.localScale.x, h, t.localScale.z);
            // Keep the base on the floor: a cube's pivot is its centre, so lift by half the height.
            t.localPosition = new Vector3(t.localPosition.x, h / 2f, t.localPosition.z);
        }
    }
}
