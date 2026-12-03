using UnityEngine;

public class ColumnData : MonoBehaviour
{
    public Country country; // the data this column represents

    // Height the column is animating towards. VisualisationController sets this
    // when the height variable changes, and moves the column smoothly to it.
    [HideInInspector] public float targetHeight = 1f;

    // The column's normal colour (its continent colour). Hover, dimming and
    // reset all return to this value.
    [HideInInspector] public Color baseColour;

    [HideInInspector] public bool isOutlier; // true while highlighted as an outlier
    [HideInInspector] public bool dimmed;    // true while greyed out so outliers stand out
}
