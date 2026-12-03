using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))] // Unity adds one automatically if missing
public class ColumnInteraction : MonoBehaviour
{
    XRSimpleInteractable interactable; // XR Interaction Toolkit component that receives ray events
    Renderer rend;                     // used to change the column colour

    void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        rend = GetComponent<Renderer>();
    }

    void Start()
    {
        // Ray starts pointing at the column: tint it towards white.
        interactable.hoverEntered.AddListener(_ =>
            rend.material.color = Color.Lerp(CurrentColour(), Color.white, 0.5f));

        // Ray leaves: restore the correct colour (normal or dimmed).
        interactable.hoverExited.AddListener(_ =>
            rend.material.color = CurrentColour());

        // Grip button selects; trigger "activates" an already-selected object.
        // Both open the inspect panel.
        interactable.selectEntered.AddListener(_ => ShowInfo());
        interactable.activated.AddListener(_ => ShowInfo());
    }

    // The colour the column should show when not hovered: its continent colour,
    // or a greyed version while the outlier highlight is dimming it.
    Color CurrentColour()
    {
        var d = GetComponent<ColumnData>();
        return d.dimmed ? Color.Lerp(d.baseColour, Color.grey, 0.8f) : d.baseColour;
    }

    // Opens the floating inspect panel above this column.
    void ShowInfo()
    {
        var data = GetComponent<ColumnData>();
        if (data == null) return; // safety: column without data

        Debug.Log($"Selected {data.country.name}");
        if (InspectPanel.Instance != null)
            InspectPanel.Instance.Show(
                data.country,
                transform.position + Vector3.up * transform.lossyScale.y / 2f); // top of the column
    }
}
