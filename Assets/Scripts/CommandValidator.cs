using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class CommandValidator
{
    // The only actions the system will ever run.
    static readonly string[] Actions =
        { "filter", "remap_height", "highlight_outliers", "reset", "inspect", "clarify", "unsupported" };
    static readonly string[] Continents = { "Africa", "Americas", "Asia", "Europe", "Oceania" };

    // Returns true if the command is safe to run. Also tidies it in place
    // (aliases become real names, country names get their exact spelling).
    // On failure, error explains why.
    public static bool Validate(ActionCommand cmd, IEnumerable<string> countryNames, out string error)
    {
        error = null;
        if (cmd == null || string.IsNullOrEmpty(cmd.action)) { error = "Empty command"; return false; }
        if (!Actions.Contains(cmd.action)) { error = "Unknown action: " + cmd.action; return false; }

        switch (cmd.action)
        {
            case "filter":
                // Continent filter: the value must be a real continent.
                if (cmd.column == "continent")
                {
                    string cont = Continents.FirstOrDefault(c =>
                        string.Equals(c, cmd.value, System.StringComparison.OrdinalIgnoreCase));
                    if (cont == null) { error = "Unknown continent: " + cmd.value; return false; }
                    cmd.value = cont; // exact spelling
                    cmd.op = "eq";
                    return true;
                }
                // Numeric filter: column must be a known variable, operator valid, value a number.
                string col = Aliases.ToVariable(cmd.column);
                if (col == null) { error = "Unknown column: " + cmd.column; return false; }
                cmd.column = col;
                if (cmd.op != "gt" && cmd.op != "lt" && cmd.op != "eq") { error = "Unknown operator: " + cmd.op; return false; }
                if (!float.TryParse(cmd.value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                { error = "Not a number: " + cmd.value; return false; }
                return true;

            case "remap_height":
                // Variable must be a known variable (aliases allowed).
                string v = Aliases.ToVariable(cmd.variable);
                if (v == null) { error = "Unknown variable: " + cmd.variable; return false; }
                cmd.variable = v;
                return true;

            case "highlight_outliers":
                // Variable is optional; if given it must be valid.
                if (!string.IsNullOrEmpty(cmd.variable))
                {
                    string ov = Aliases.ToVariable(cmd.variable);
                    if (ov == null) { error = "Unknown variable: " + cmd.variable; return false; }
                    cmd.variable = ov;
                }
                return true;

            case "inspect":
                // Country must exist in the dataset.
                string name = countryNames.FirstOrDefault(n =>
                    string.Equals(n, cmd.country, System.StringComparison.OrdinalIgnoreCase));
                if (name == null) { error = "Unknown country: " + cmd.country; return false; }
                cmd.country = name;
                return true;

            case "clarify":
            case "unsupported":
                // These only carry a message for the user.
                if (string.IsNullOrWhiteSpace(cmd.message)) { error = "Missing message"; return false; }
                return true;

            default: return true; // reset needs no fields
        }
    }
}
