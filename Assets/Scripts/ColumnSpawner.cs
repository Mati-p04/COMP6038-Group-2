using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ColumnSpawner : MonoBehaviour
{
    [SerializeField] DataLoader loader;          // source of the country list
    [SerializeField] GameObject columnPrefab;    // the cube prefab to copy for each country
    [SerializeField] float maxHeight = 5f;       // height of the tallest column (Unity units = metres in VR)
    [SerializeField] float minHeight = 0.2f;     // height of the shortest column, so it stays visible
    [SerializeField] float spacing = 0.6f;       // distance between neighbouring columns
    [SerializeField] float groupGap = 4f;        // extra gap between continent clusters
    [SerializeField] int columnsPerRow = 8;      // columns per row inside a cluster

    // One colour per continent. The legend canvas uses the same RGB values.
    static readonly Dictionary<string, Color> ContinentColours = new Dictionary<string, Color>
    {
        {"Africa",   new Color(0.90f, 0.49f, 0.13f)},
        {"Americas", new Color(0.20f, 0.60f, 0.86f)},
        {"Asia",     new Color(0.91f, 0.30f, 0.24f)},
        {"Europe",   new Color(0.18f, 0.80f, 0.44f)},
        {"Oceania",  new Color(0.61f, 0.35f, 0.71f)},
    };

    void Start()
    {
        var countries = loader.Countries;
        if (countries.Count == 0)
        {
            Debug.LogError("ColumnSpawner: no countries loaded.");
            return;
        }

        // The smallest and largest life expectancy, used to scale heights.
        float min = countries.Min(c => c.lifeExpectancy);
        float max = countries.Max(c => c.lifeExpectancy);

        float groupOffset = 0f; // how far along the X axis the current continent cluster starts

        // Process one continent at a time so each forms its own cluster.
        foreach (var group in countries.GroupBy(c => c.continent))
        {
            int i = 0; // position of the country within its cluster
            foreach (var c in group)
            {
                // Convert the value to 0..1, then to a height between min and max.
                // Min-max scaling means height does NOT start from zero (note in report).
                float t = Mathf.InverseLerp(min, max, c.lifeExpectancy);
                float h = Mathf.Lerp(minHeight, maxHeight, t);

                GameObject col = Instantiate(columnPrefab, transform);
                col.name = c.name; // named after the country, so it is easy to find in the Hierarchy
                col.transform.localScale = new Vector3(0.4f, h, 0.4f);

                // A cube's pivot is its centre, so lift it by half its height to sit on the floor.
                // i % columnsPerRow = place along the row, i / columnsPerRow = which row.
                col.transform.localPosition = new Vector3(
                    groupOffset + (i % columnsPerRow) * spacing,
                    h / 2f,
                    (i / columnsPerRow) * spacing);

                // Look up the continent colour; grey if the continent is unrecognised.
                Color colour = ContinentColours.TryGetValue(c.continent, out var known)
                    ? known
                    : Color.grey;

                // Attach the data and visual state used by interaction and actions.
                var cd = col.AddComponent<ColumnData>();
                cd.country = c;
                cd.targetHeight = h;      // so the height animation does not collapse columns at start
                cd.baseColour = colour;
                col.GetComponent<Renderer>().material.color = cd.baseColour;
                i++;
            }
            // Start the next continent after this cluster's width plus the gap.
            groupOffset += columnsPerRow * spacing + groupGap;
        }
    }
}
