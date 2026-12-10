public static class Aliases
{
    // returns the real variable name or null if the input isnt recognised
    public static string ToVariable(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        // Normalises to lower case and no spaces or underscores
        string s = input.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "");

        switch (s)
        {
            // life expectancy
            case "lifeexpectancy":
            case "lifeexp":
            case "lifespan":
            case "age":
                return "lifeExpectancy";

            // GDP per capita
            case "gdppercapita":
            case "gdp":
            case "income":
            case "wealth":
            case "money":
                return "gdpPerCapita";

            // population
            case "population":
            case "people":
            case "size":
                return "population";
        }
        return null; // unknown word
    }
}
