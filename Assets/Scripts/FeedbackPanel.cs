using TMPro;
using UnityEngine;

public class FeedbackPanel : MonoBehaviour
{
    [SerializeField] TMP_Text text;                    // the text shown on the panel
    [SerializeField] float distance = 1.8f;            // how far in front of the user
    [SerializeField] float heightBelowEyes = 0.35f;    // sits slightly below eye level
    [SerializeField] float followSpeed = 2f;           // lower means it follows you slower
    [SerializeField] float sideOffset = 0.6f;          // metres to the right of centre

    string last;   // last text shown so the text is only rewritten when it changes
    bool placed;   // false until the panel has been placed once

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // follow only the direction the user faces left/right but ignores up/down
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return; // looking straight up or down
        fwd.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, fwd);   // right hand direction on the floor plane
        Vector3 target = cam.transform.position + fwd * distance + right * sideOffset + Vector3.down * heightBelowEyes;
        target.y = Mathf.Max(target.y, 0.9f); // never let the panel sink below knee height

        // move smoothly rather than locking to the head to reduce discomfort
        transform.position = placed ? Vector3.Lerp(transform.position, target, Time.deltaTime * followSpeed) : target;
        placed = true;

        // turn the panel to face the user
        Vector3 look = transform.position - cam.transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(look);

        // show the speech status and the latest pipeline feedback
        string feedback = CommandPipeline.Instance != null ? CommandPipeline.Instance.LastFeedback : "";
        string now = VoiceInput.Status + "\n" + feedback;
        if (now != last) { text.text = now; last = now; }
    }
}
