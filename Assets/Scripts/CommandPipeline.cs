using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CommandPipeline : MonoBehaviour
{
    public static CommandPipeline Instance;

    [SerializeField] DataLoader loader; // source of country names for validation

    public string LastTranscript { get; private set; } = "";
    public string LastFeedback { get; private set; } = "Type, press a button, or hold V to talk"; // shown on the feedback panel

    void Awake() { Instance = this; }

    // Entry point for typed text, button presses and speech.
    public void Submit(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        text = text.Trim();
        LastTranscript = text;
        var names = loader.Countries.Select(c => c.name).ToList(); // valid country names

        // 1. Interpret the sentence (keyword rules). Returns JSON text.
        string json = MockInterpreter.Interpret(text, names);
        Debug.Log($"[rules] \"{text}\" -> {json}"); // logged for the accuracy evaluation

        // 2. Parse and validate. Nothing unsafe reaches the scene.
        ActionCommand cmd;
        string error;
        if (!TryParse(json, names, out cmd, out error))
        {
            LastFeedback = "Rejected: " + error;
            Debug.LogWarning("VALIDATION FAILED: " + error);
            return;
        }

        // 3. Questions and refusals never touch the visualisation.
        if (cmd.action == "clarify")     { LastFeedback = "Question: " + cmd.message; return; }
        if (cmd.action == "unsupported") { LastFeedback = "Not supported: " + cmd.message; return; }

        // 4. Execute and show the interpreted action.
        string result = VisualisationController.Instance.Execute(cmd);
        LastFeedback = $"\"{text}\"  →  {result}";
    }

    // Parses JSON into an ActionCommand and validates it.
    static bool TryParse(string json, List<string> names, out ActionCommand cmd, out string error)
    {
        cmd = null;
        error = null;
        try { cmd = JsonUtility.FromJson<ActionCommand>(json); }
        catch { error = "not valid JSON"; return false; }
        return CommandValidator.Validate(cmd, names, out error);
    }
}
