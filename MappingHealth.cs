namespace MicroPresets;

internal sealed class MappingHealth
{
    private readonly Dictionary<string, string> warnings = new();
    internal IEnumerable<string> Active => warnings.Values;

    internal bool Set(string operation, string? message)
    {
        if (message is null) { warnings.Remove(operation); return false; }
        if (warnings.GetValueOrDefault(operation) == message) return false;
        warnings[operation] = message;
        return true;
    }

    internal static string? Missing(IEnumerable<Preset> assignments, string[] models)
    {
        var missing = assignments.Where(p => p.Enabled)
            .Select(p => p.Model).Except(models, StringComparer.OrdinalIgnoreCase).ToArray();
        return missing.Length == 0 ? null :
            $"Codex no longer lists {string.Join(", ", missing)}. Refresh Models or choose a different model.";
    }

    internal static string? Diagnose(string error, string task)
    {
        if (error.Contains("could not be restored", StringComparison.OrdinalIgnoreCase))
            return "Some keys could not be restored. Check Creator Micro settings in Codex before using those keys.";
        if (error.Contains("fewer models", StringComparison.OrdinalIgnoreCase))
            return "Codex returned fewer models. Refresh Models again to confirm which models are available.";
        if (error.Contains("does not offer", StringComparison.OrdinalIgnoreCase) ||
            error.Contains("does not match", StringComparison.OrdinalIgnoreCase))
            return $"Check the reasoning level for {task}. Codex may offer different choices now.";
        string[] signals = ["Codex did not expose", "reasoning verification failed",
            "keypad preview does not have", "profile menu is unavailable",
            "reasoning slider has no", "activation action", "no action picker",
            "no Save action", "action search is not editable", "changed unexpectedly",
            "Preset selection timed out", "model list did not finish loading"];
        return signals.Any(s => error.Contains(s, StringComparison.OrdinalIgnoreCase))
            ? $"Codex controls may have changed. Retry {task}. If it fails again, open Settings and check for updates."
            : null;
    }
}
