using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ControlPanel : MonoBehaviour
{
    [SerializeField] Button template;     // the hidden example button that is copied for each item
    [SerializeField] Transform container; // the panel that holds the buttons (has the Grid Layout Group)

    // Each row: the label on the button, then the phrase sent to the pipeline.
    static readonly string[,] Items =
    {
        { "Europe",          "show only Europe" },
        { "Africa",          "show only Africa" },
        { "Asia",            "show only Asia" },
        { "Americas",        "show only Americas" },
        { "Oceania",         "show only Oceania" },
        { "Life expectancy", "make life expectancy the height" },
        { "Income",          "make income the height" },
        { "Population",      "make population the height" },
        { "Outliers",        "find the outliers" },
        { "Reset",           "reset" },
    };

    void Start()
    {
        for (int i = 0; i < Items.GetLength(0); i++)
        {
            // Copy into locals, so each button's click handler keeps its own values.
            string label = Items[i, 0];
            string phrase = Items[i, 1];

            Button b = Instantiate(template, container);
            b.gameObject.SetActive(true);
            b.GetComponentInChildren<TMP_Text>().text = label;
            b.onClick.AddListener(() => CommandPipeline.Instance.Submit(phrase));
        }
        template.gameObject.SetActive(false); // hide the original template
    }
}
