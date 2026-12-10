using TMPro;
using UnityEngine;

public class InspectPanel : MonoBehaviour
{
    public static InspectPanel Instance; // other scripts reach the panel through this
    [SerializeField] TMP_Text text;      // the TextMeshPro object inside the panel

    // awake runs while the panel is still active so instance is always set
    void Awake() { Instance = this; }

    // hidden at the start the panel only appears when a column is chosen
    void Start() { gameObject.SetActive(false); }

    // this fills in the text and moves the card above the column and shows it
    public void Show(Country c, Vector3 columnTop)
    {
        text.text = $"<b>{c.name}</b> ({c.continent})\n" +
                    $"Life expectancy: {c.lifeExpectancy:F1} years\n" +
                    $"GDP per capita: ${c.gdpPerCapita:N0}\n" +
                    $"Population: {c.population / 1e6f:F1} million";
        transform.position = columnTop + Vector3.up * 1.2f; // float above the column
        gameObject.SetActive(true);
    }

    public void Hide() { gameObject.SetActive(false); }

    // every frame it rotates so the text faces the users camera
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null)
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
    }
}
