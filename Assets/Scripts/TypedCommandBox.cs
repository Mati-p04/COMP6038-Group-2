using UnityEngine;

public class TypedCommandBox : MonoBehaviour
{
    public static bool IsTyping; // other scripts ignore their keys while this is true
    string text = "";            // what is currently typed

    void OnGUI()
    {
        float y = Screen.height - 90; // sits near the bottom of the Game view
        GUI.SetNextControlName("cmd"); // name the box so we can tell when it has focus

        // True when Enter is pressed while the box has focus.
        bool enterPressed = Event.current.type == EventType.KeyDown
            && Event.current.keyCode == KeyCode.Return
            && GUI.GetNameOfFocusedControl() == "cmd";

        text = GUI.TextField(new Rect(10, y, 500, 32), text);
        bool send = GUI.Button(new Rect(515, y, 80, 32), "Send");
        IsTyping = GUI.GetNameOfFocusedControl() == "cmd";

        // Send on button click or Enter.
        if ((send || enterPressed) && CommandPipeline.Instance != null)
        {
            CommandPipeline.Instance.Submit(text);
            text = "";
            if (enterPressed) Event.current.Use(); // stop Enter being processed twice
        }

        // Show the latest result under the box, and the speech status beside it.
        if (CommandPipeline.Instance != null)
            GUI.Label(new Rect(10, y + 38, 1200, 30), CommandPipeline.Instance.LastFeedback);
        GUI.Label(new Rect(600, y, 600, 30), VoiceInput.Status);
    }
}
