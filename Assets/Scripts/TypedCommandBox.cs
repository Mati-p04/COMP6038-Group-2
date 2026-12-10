using UnityEngine;

public class TypedCommandBox : MonoBehaviour
{
    public static bool IsTyping; // other scripts ignore their keys while this is true
    string text = "";            // what is currently typed

    void OnGUI()
    {
        float y = Screen.height - 90; // sits near the bottom of the game view
        GUI.SetNextControlName("cmd"); // name the box so you can tell when it has focus

        // true when enter is pressed while the box has focus
        bool enterPressed = Event.current.type == EventType.KeyDown
            && Event.current.keyCode == KeyCode.Return
            && GUI.GetNameOfFocusedControl() == "cmd";

        text = GUI.TextField(new Rect(10, y, 500, 32), text);
        bool send = GUI.Button(new Rect(515, y, 80, 32), "Send");
        IsTyping = GUI.GetNameOfFocusedControl() == "cmd";

        // send on button click or enter
        if ((send || enterPressed) && CommandPipeline.Instance != null)
        {
            CommandPipeline.Instance.Submit(text);
            text = "";
            if (enterPressed) Event.current.Use(); // stop enter being processed twice
        }

        // show the latest result under the box and speech status
        if (CommandPipeline.Instance != null)
            GUI.Label(new Rect(10, y + 38, 1200, 30), CommandPipeline.Instance.LastFeedback);
        GUI.Label(new Rect(600, y, 600, 30), VoiceInput.Status);
    }
}
