public static class Aliases
{
    // Returns the real variable name, or null if the input is not recognised.
    public static string ToVariable(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        // Normalise: lower case, no spaces or underscores, so "Life Expectancy" == "life_expectancy".
        string s = input.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "");

        switch (s)
        {
            // Life expectancy
            case "lifeexpectancy":
            case "lifeexp":
            case "lifespan":
            case "age":
                return "lifeExpectancy";

            // GDP per capita ("income" is the main alias in the design report)
            case "gdppercapita":
            case "gdp":
            case "income":
            case "wealth":
            case "money":
                return "gdpPerCapita";

            // Population
            case "population":
            case "people":
            case "size":
                return "population";
        }
        return null; // unknown word
    }
}
