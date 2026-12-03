using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using Whisper;
using Whisper.Utils;

public class VoiceInput : MonoBehaviour
{
    [SerializeField] WhisperManager whisper;        // runs the speech model
    [SerializeField] MicrophoneRecord microphone;   // records from the microphone

    // Text shown on the feedback panel and typed box.
    public static string Status = "Hold V or the X/A button to talk";

    bool recording; // true while the talk button is held
    bool busy;      // true while Whisper is transcribing
    bool wasDown;   // previous frame's controller button state, to detect press and release

    void Awake()
    {
        // Call OnRecordStop when a recording finishes.
        microphone.OnRecordStop += OnRecordStop;

#if UNITY_ANDROID && !UNITY_EDITOR
        // On the headset the microphone permission must be requested at run time.
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
    }

    void OnDestroy()
    {
        // Tidy up the event subscription.
        if (microphone != null) microphone.OnRecordStop -= OnRecordStop;
    }

    void Update()
    {
        // Keyboard: hold V to talk (ignored while typing in the text box).
        var kb = Keyboard.current;
        if (kb != null && !TypedCommandBox.IsTyping)
        {
            if (kb.vKey.wasPressedThisFrame)  StartTalking();
            if (kb.vKey.wasReleasedThisFrame) StopTalking();
        }

        // Controller: primary button on either hand (X on the left Quest controller, A on the right).
        bool down = Pressed(XRController.leftHand) || Pressed(XRController.rightHand);
        if (down && !wasDown) { Debug.Log("Talk button down"); StartTalking(); }
        if (!down && wasDown) { Debug.Log("Talk button up");   StopTalking(); }
        wasDown = down;
    }

    // Reads the primary button of one controller. Safe if the controller is absent.
    static bool Pressed(InputDevice device)
    {
        if (device == null) return false;
        var button = device.TryGetChildControl<ButtonControl>("primaryButton");
        return button != null && button.isPressed;
    }

    // Start recording (public so other scripts, such as a UI button, can call it).
    public void StartTalking()
    {
        if (recording || busy) return; // ignore if already recording or still processing
        recording = true;
        Status = "Listening...";
        microphone.StartRecord();
    }

    // Stop recording; MicrophoneRecord then calls OnRecordStop with the audio.
    public void StopTalking()
    {
        if (!recording) return;
        recording = false;
        busy = true;
        Status = "Processing...";
        microphone.StopRecord();
    }

    // Runs when recording has finished: transcribe, clean up, send the text on.
    async void OnRecordStop(AudioChunk chunk)
    {
        // Time the transcription: these figures are the on-device speech latency for the report.
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var result = await whisper.GetTextAsync(chunk.Data, chunk.Frequency, chunk.Channels);
        timer.Stop();
        busy = false;

        string text = result?.Result?.Trim() ?? "";
        UnityEngine.Debug.Log($"STT {timer.ElapsedMilliseconds} ms: \"{text}\"");

        // Whisper returns tags like [BLANK_AUDIO] or (silence) when it hears nothing.
        if (text.Length == 0 || text.StartsWith("[") || text.StartsWith("("))
        {
            Status = "Didn't catch that. Try again.";
            return;
        }

        // Whisper adds punctuation ("Show only Europe."); remove it before interpreting.
        text = text.TrimEnd('.', '!', '?', ' ');
        Status = "Heard: " + text;
        CommandPipeline.Instance.Submit(text); // from here it is the same path as typed text
    }
}
