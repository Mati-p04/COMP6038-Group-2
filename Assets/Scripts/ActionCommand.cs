[System.Serializable]
public class ActionCommand
{
    public string action;    // filter, remap_height, highlight_outliers, reset, inspect, clarify, unsupported
    public string column;    // filter only: continent, lifeExpectancy, gdpPerCapita or population
    public string op;        // filter only: eq, gt or lt
    public string value;     // filter only: the value to compare with which is always text and converts later
    public string variable;  // remap_height / highlight_outliers: lifeExpectancy, gdpPerCapita or population
    public string country;   // inspect only the country name
    public string message;   // clarify / unsupported: text shown to the user
}
