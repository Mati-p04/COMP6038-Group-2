using System.Collections.Generic;
using UnityEngine;

public class DataLoader : MonoBehaviour
{
    // the parser component that reads the CSV
    [SerializeField] DavisCsvPreview parser;

    // the converted list which is filled the first time countries is read
    List<Country> countries = new List<Country>();

    // Gapminder names containing commas or awkward wording mapped to the short names used everywhere else
    static readonly Dictionary<string, string> NameFixes = new Dictionary<string, string>
    {
        { "Congo, Dem. Rep.", "DR Congo" },
        { "Congo, Rep.", "Republic of the Congo" },
        { "Korea, Dem. Rep.", "North Korea" },
        { "Korea, Rep.", "South Korea" },
        { "Hong Kong, China", "Hong Kong" },
        { "Yemen, Rep.", "Yemen" },
    };

    // other scripts read this. the list is built on first use by which
    // point the parsers Awake() has already run and filled its own list
    public List<Country> Countries
    {
        get
        {
            if (countries.Count == 0) Build();
            return countries;
        }
    }

    // converts every parsed CountryRecord into a Country
    void Build()
    {
        // fall back to a parser on the same object if none was assigned
        if (parser == null) parser = GetComponent<DavisCsvPreview>();
        if (parser == null) { Debug.LogError("DataLoader: no DavisCsvPreview found."); return; }

        foreach (var r in parser.Countries)
        {
            if (r.Year != 2007) continue; // safety check that only 2007 rows are used

            countries.Add(new Country
            {
                // use the cleaned name if one exists, otherwise keep the original
                name = NameFixes.TryGetValue(r.Country, out var cleaned) ? cleaned : r.Country,
                continent = r.Continent,
                population = r.Population,
                lifeExpectancy = (float)r.LifeExpectancy, // parser stores doubles, Country stores floats
                gdpPerCapita = (float)r.GdpPerCapita
            });
        }
        Debug.Log($"Loaded {countries.Count} countries"); // expected: 142
    }
}
