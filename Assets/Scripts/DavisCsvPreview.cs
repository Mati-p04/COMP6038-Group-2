using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class DavisCsvPreview : MonoBehaviour
{
    [SerializeField] private TextAsset csvFile;

    private static readonly string[] ExpectedColumns =
        { "", "country", "year", "population", "continent", "life_exp", "gdp_cap" };

    private static readonly Regex CsvField =
        new Regex(@"\G(?:""(?<quoted>(?:[^""]|"""")*)""|(?<plain>[^,""]*))(?:(?<comma>,)|\z)");

    private readonly List<CountryRecord> countries = new List<CountryRecord>();
    public IReadOnlyList<CountryRecord> Countries => countries;

    private void Awake()
    {
        countries.Clear();

        if (csvFile == null)
        {
            Debug.LogError("Assign the Gapminder CSV in the Inspector.");
            return;
        }

        using var reader = new StringReader(csvFile.text);
        var header = ReadFields((reader.ReadLine() ?? "").TrimStart('\uFEFF'));
        if (header == null || !header.SequenceEqual(ExpectedColumns))
        {
            Debug.LogError("The CSV header does not match the Gapminder 2007 file.");
            return;
        }

        int lineNumber = 1;
        int skipped = 0;
        string line;
        var culture = CultureInfo.InvariantCulture;

        while ((line = reader.ReadLine()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = ReadFields(line);
            if (fields == null || fields.Count != ExpectedColumns.Length ||
                string.IsNullOrWhiteSpace(fields[1]) ||
                string.IsNullOrWhiteSpace(fields[4]) ||
                !int.TryParse(fields[2], NumberStyles.Integer, culture, out int year) ||
                !long.TryParse(fields[3], NumberStyles.Integer, culture, out long population) ||
                !double.TryParse(fields[5], NumberStyles.Float, culture, out double lifeExpectancy) ||
                !double.TryParse(fields[6], NumberStyles.Float, culture, out double gdpPerCapita))
            {
                skipped++;
                Debug.LogWarning($"Skipped invalid CSV row at line {lineNumber}.");
                continue;
            }

            countries.Add(new CountryRecord(
                fields[1].Trim(), year, population, fields[4].Trim(), lifeExpectancy, gdpPerCapita));
        }

        Debug.Log($"Parsed {countries.Count} country records. Skipped {skipped} invalid rows.");
        if (countries.Count > 0)
        {
            var first = countries[0];
            Debug.Log($"First country: {first.Country} | {first.Continent} | " +
                      $"{first.Year} | Population: {first.Population} | " +
                      $"Life expectancy: {first.LifeExpectancy} | GDP per capita: {first.GdpPerCapita}");
        }
    }

    private static List<string> ReadFields(string line)
    {
        var fields = new List<string>();
        int position = 0;

        while (true)
        {
            var match = CsvField.Match(line, position);
            if (!match.Success) return null;

            var quoted = match.Groups["quoted"];
            fields.Add(quoted.Success ? quoted.Value.Replace("\"\"", "\"") : match.Groups["plain"].Value);

            if (!match.Groups["comma"].Success) return fields;
            position += match.Length;
        }
    }

    public sealed class CountryRecord
    {
        public string Country { get; }
        public int Year { get; }
        public long Population { get; }
        public string Continent { get; }
        public double LifeExpectancy { get; }
        public double GdpPerCapita { get; }

        public CountryRecord(string country, int year, long population, string continent,
                             double lifeExpectancy, double gdpPerCapita)
        {
            Country = country;
            Year = year;
            Population = population;
            Continent = continent;
            LifeExpectancy = lifeExpectancy;
            GdpPerCapita = gdpPerCapita;
        }
    }
}