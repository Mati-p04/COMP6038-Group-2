// this holds the values for a single country
[System.Serializable] // lets the Unity serialiser handle the class
public class Country
{
    public string name;           // display name which is also what voice commands such as "show me Japan" are matched against
    public string continent;      // one of these: Africa, Americas, Asia, Europe, Oceania (used for colour and grouping)
    public float population;      // number of people in 2007
    public float lifeExpectancy;  // life expectancy at birth in years
    public float gdpPerCapita;    // GDP per person in US dollars
}
