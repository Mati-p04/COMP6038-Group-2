using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public static class MockInterpreter
{
    static readonly string[] Continents = { "Africa", "Americas", "Asia", "Europe", "Oceania" };

    // Phrases that name a variable. The validator later maps them to real names via Aliases.
    static readonly string[] VariableWords =
        { "life expectancy", "lifespan", "income", "gdp", "wealth", "population", "people" };

    // Returns a JSON string, exactly as the real LLM will.
    public static string Interpret(string input, IEnumerable<string> countryNames)
    {
        string t = input.ToLowerInvariant().Trim(); // all matching is done on lower case

        // Rule 1: destructive wording is refused (data cannot be changed).
        if (Has(t, "delete", "remove", "drop", "erase"))
            return Json("unsupported", message: "I can't change the data. Try: show only Europe, make income the height, or find the outliers.");

        // Rule 2: reset words.
        if (Has(t, "reset", "clear", "show all", "start over", "everything"))
            return Json("reset");

        // Rule 3: outliers, optionally for a named variable.
        if (t.Contains("outlier"))
            return Json("highlight_outliers", variable: FindVariable(t) ?? "");

        // Rule 4: inspect a country. Longest name first so "Niger" does not match inside "Nigeria".
        string country = countryNames.OrderByDescending(n => n.Length)
            .FirstOrDefault(n => t.Contains(n.ToLowerInvariant()));
        if (country != null && Has(t, "show me", "inspect", "tell me", "about", "what is", "what's", "info"))
            return Json("inspect", country: country);

        // Rule 5: numeric filter, needs a variable, a number and a direction word.
        string variable = FindVariable(t);
        var number = Regex.Match(t, @"-?\d+(\.\d+)?"); // first number in the sentence
        string op = Has(t, "over", "above", "greater", "more than", "higher than", "bigger than") ? "gt"
                  : Has(t, "under", "below", "less than", "lower than", "smaller than") ? "lt" : null;
        if (variable != null && number.Success && op != null)
            return Json("filter", column: variable, op: op, value: number.Value);

        // Rule 6: change the height variable.
        if (variable != null && Has(t, "height", "make", "switch", "change", "use", "colour by"))
            return Json("remap_height", variable: variable);

        // Rule 7: continent filter ("america" also matches Americas).
        foreach (var c in Continents)
            if (t.Contains(c.ToLowerInvariant()) || (c == "Americas" && t.Contains("america")))
                return Json("filter", column: "continent", op: "eq", value: c);

        // Rule 8: vague words trigger a clarifying question and no scene change.
        if (Has(t, "high", "low", "big", "small", "best", "worst"))
            return Json("clarify", message: "Which variable do you mean: life expectancy, income or population?");

        // Fallback: not understood.
        return Json("unsupported", message: "I didn't understand that. Try: show only Europe, make income the height, or find the outliers.");
    }

    // True if the text contains any of the given words.
    static bool Has(string text, params string[] words) => words.Any(text.Contains);

    // First variable phrase found in the text, or null.
    static string FindVariable(string t) => VariableWords.FirstOrDefault(t.Contains);

    // Builds the JSON string for an ActionCommand (unused fields stay empty).
    static string Json(string action, string column = "", string op = "", string value = "",
                       string variable = "", string country = "", string message = "")
    {
        var cmd = new ActionCommand
        {
            action = action, column = column, op = op, value = value,
            variable = variable, country = country, message = message
        };
        return JsonUtility.ToJson(cmd);
    }
}
