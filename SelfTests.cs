using System.Text;

namespace MicroPresets;

internal static class SelfTests
{
    public static void Run()
    {
        int passed = 0;
        var health = new MappingHealth();
        Check("repeat alerts suppressed until recovery", () =>
            health.Set("H", "issue") && !health.Set("H", "issue") &&
            health.Set("I", "other") && !health.Set("H", null) &&
            health.Active.Single() == "other" && health.Set("H", "issue"));
        Check("focus errors do not suggest an incompatible update", () =>
            MappingHealth.Diagnose("Focus Codex and try again.", "refresh") == null);
        Check("control changes suggest checking for updates", () =>
            MappingHealth.Diagnose("Codex did not expose the expected model control. Stage: picker", "selection")!.Contains("updates"));
        Check("changed keypad layout triggers a warning", () =>
            MappingHealth.Diagnose("The keypad preview does not have the expected K/L/M row.", "save") != null);
        Check("restoration failure takes priority over control errors", () =>
            MappingHealth.Diagnose("Some Codex keys could not be restored. Missing expected model control.", "save")!.Contains("restored"));
        Check("only active missing models trigger alerts", () => {
            Preset[] keys = [new("H", "1", "Astra", "Low", 1), new("I", "2", "Sol", "High", 3, false)];
            return MappingHealth.Missing(keys, ["ASTRA"]) == null &&
                MappingHealth.Missing(keys, ["Luna"])!.Contains("Astra");
        });
        void Check(string name, Func<bool> test)
        {
            if (!test()) throw new InvalidOperationException("FAIL: " + name);
            Console.WriteLine("PASS: " + name);
            passed++;
        }
        Check("missing native action never falls back to keycap default", () =>
            MicroBindings.FindActionIndex(["Use keycap default", "Archive chat Archive the current chat"], "Focus main chat") == -1);
        Check("search result matches action with description", () =>
            MicroBindings.FindActionIndex(["Use keycap default", "Focus main chat Focus the main chat window"], "Focus main chat") == 1);
        Check("ambiguous native actions are rejected", () =>
            MicroBindings.FindActionIndex(["Focus main chat First", "Focus main chat Second"], "Focus main chat") == -1);
        Check("legacy fork backup restores the renamed Branch chat action", () =>
            MicroBindings.FindActionIndex(["Branch chat Branch the current chat"], "Fork chat") == 0 &&
            MicroBindings.SameAction("Branch chat", "Fork chat") && !MicroBindings.SameAction("Focus main chat", "Fork chat"));
        Check("keycap default is selected only for an unassigned backup", () =>
            MicroBindings.FindActionIndex(["Use keycap default", "Focus main chat Focus chat"], "Unassigned") == 0);
        Check("keycap built-ins restore explicitly without substituting other actions", () =>
            MicroBindings.ActionChoice("MIC1", "Push to talk") == "Use keycap default" &&
            MicroBindings.ActionChoice("CODEX", "Send message") == "Use keycap default" &&
            MicroBindings.ActionChoice("MIC1", "Focus main chat") == "Focus main chat" &&
            MicroBindings.ActionChoice("BRANCH", "Push to talk") == "Push to talk");
        Check("Codex composer accepts spaced reasoning aliases only for the requested preset", () => {
            var preset = Presets.Defaults()[3] with { Model = "GPT-6.3 Astra" };
            return ModelSelector.MatchesComposer("GPT-6.3 Astra \u00a0 Light", preset)
                && !ModelSelector.MatchesComposer("GPT-6.3 Astra High", preset)
                && !ModelSelector.MatchesComposer("GPT-6 Astra Light", preset);
        });
        Check("partial model refresh cannot replace the full catalog", () => {
            var catalog = new ModelCatalog(Presets.KnownModels, null, true);
            try { catalog.WithRefresh(["GPT-6.1 Sol"]); return false; }
            catch (InvalidOperationException) { return catalog.Models.SequenceEqual(Presets.KnownModels); }
        });
        Check("complete model refresh preserves Codex order", () => {
            var models = Presets.KnownModels.Reverse().ToArray();
            return new ModelCatalog(Presets.KnownModels, null, true).WithRefresh(models).Models.SequenceEqual(models);
        });
        Check("editor drafts do not change saved assignments", () => {
            var draft = new EditorDraft(); draft.Load(new(true, Assignments: Presets.Defaults()));
            draft.Assignments[0] = draft.Assignments[0] with { Enabled = true };
            return draft.IsDirty && !draft.Original[0].Enabled && draft.SaveRequest().Assignments![0].Enabled;
        });
        Check("editor save resets dirty state and keeps refresh preference", () => {
            var draft = new EditorDraft(); draft.RefreshOnOpen = true;
            draft.Load(new(true, Assignments: Presets.Defaults(), RefreshOnOpen: true));
            return !draft.IsDirty && draft.RefreshOnOpen;
        });
        Check("cancel discards assignments and refresh preference", () => {
            var draft = new EditorDraft(); draft.Load(new(true, Assignments: Presets.Defaults(), RefreshOnOpen: true));
            draft.Assignments[0] = draft.Assignments[0] with { Enabled = true }; draft.RefreshOnOpen = false; draft.Discard();
            return !draft.IsDirty && !draft.Assignments[0].Enabled && draft.RefreshOnOpen;
        });
        Check("editor rejects incomplete assignment payload", () => {
            try { new EditorDraft().Load(new(true, Assignments: [])); return false; }
            catch (System.IO.InvalidDataException) { return true; }
        });
        Check("private pipe roundtrip and error propagation", () => {
            string name = "CreatorMicro.Test." + Guid.NewGuid().ToString("N");
            using var server = new EditorServer(request => Task.FromResult(request.Operation == "load"
                ? new EditorReply(true, Assignments: Presets.Defaults()) : new EditorReply(false, "Test rejection")), name);
            if (EditorProtocol.Request(new("load"), name).GetAwaiter().GetResult().Assignments?.Length != 7) return false;
            try { EditorProtocol.Request(new("invalid"), name).GetAwaiter().GetResult(); return false; }
            catch (InvalidOperationException e) { return e.Message == "Test rejection"; }
        });
        string Notify(string key, int act) => "{\"m\":\"v.oai.hid\",\"p\":{\"k\":\"" + key + "\",\"act\":" + act + "}}\n";
        Check("physical H selects Luna Extra High", () => new ReportDecoder().Feed(1, Packet(Notify("ACT07", 1))).SingleOrDefault()?.Model == "GPT-6 Luna");
        Check("physical I selects Sol High", () => new ReportDecoder().Feed(1, Packet(Notify("ACT08", 1))).SingleOrDefault()?.Effort == "High");
        Check("physical J selects Astra Low", () => new ReportDecoder().Feed(1, Packet(Notify("ACT09", 1))).SingleOrDefault()?.Effort == "Low");
        Check("preserve all other physical keys", () => new[] { "AG00", "AG01", "AG02", "AG03", "AG04", "AG05", "ACT06", "ACT10", "ACT11", "ACT12", "ENC_CW" }
            .All(key => new ReportDecoder().Feed(1, Packet(Notify(key, 1))).Count == 0));
        Check("ignore release and held-key repeats", () => new[] { 0, 2 }.All(act => new ReportDecoder().Feed(1, Packet(Notify("ACT07", act))).Count == 0));
        Check("ignore RPC responses and other notifications", () => new ReportDecoder().Feed(1, Packet("{\"i\":5,\"m\":\"v.oai.hid\",\"p\":{\"k\":\"ACT07\",\"act\":1}}\n")).Count == 0
            && new ReportDecoder().Feed(1, Packet("{\"m\":\"v.oai.rad\",\"p\":{\"k\":\"ACT07\",\"act\":1}}\n")).Count == 0);
        Check("reassemble split HID frames", () => {
            var decoder = new ReportDecoder();
            string json = Notify("ACT07", 1);
            return decoder.Feed(1, Packet(json[..25])).Count == 0 && decoder.Feed(1, Packet(json[25..])).SingleOrDefault()?.Position == "H";
        });
        Check("device fragments remain separate", () => {
            var decoder = new ReportDecoder();
            string json = Notify("ACT07", 1);
            decoder.Feed(1, Packet(json[..25]));
            return decoder.Feed(2, Packet(json[25..])).Count == 0 && decoder.Feed(1, Packet(json[25..])).Count == 1;
        });
        Check("handle multiple notifications in one report", () => new ReportDecoder().Feed(1, Packet(Notify("ACT07", 1) + Notify("ACT08", 1))).Count == 2);
        Check("reject malformed reports and recover", () => {
            var decoder = new ReportDecoder();
            return decoder.Feed(1, [6, 2, 60, 1]).Count == 0 && decoder.Feed(1, Packet("invalid\n")).Count == 0
                && decoder.Feed(1, Packet(Notify("ACT09", 1))).Count == 1;
        });
        Check("ignore non-RPC channels", () => new ReportDecoder().Feed(1, Packet(Notify("ACT07", 1), 1)).Count == 0);
        Check("ignore ordinary typed H I J", () => new[] { "H", "I", "J" }.All(key => new ReportDecoder().Feed(1, Packet(Notify(key, 1))).Count == 0));
        Check("read semantic reasoning position from accessible status", () => ModelSelector.ParsePower("GPT-6.1 Sol Extended, 3 of 6.", "GPT-6.1 Sol")?.Position == 3);
        Check("reject status from another model", () => ModelSelector.ParsePower("GPT-6 Sol Extended, 3 of 6.", "GPT-6.1 Sol") == null);
        Check("reject invalid reasoning positions", () => ModelSelector.ParsePower("GPT-6 Luna Extra High, 8 of 5.", "GPT-6 Luna") == null);
        Check("read extra-high label and model exactly", () => ModelSelector.ParsePower("GPT-6 Luna Extra High, 4 of 5.", "GPT-6 Luna")?.Label == "Extra High");
        Check("recognize Low and High display aliases", () => ModelSelector.EffortMatches("Low", "Light") && ModelSelector.EffortMatches("High", "Extended"));
        Check("reject unexpected reasoning labels", () => !ModelSelector.EffortMatches("High", "Medium") && !ModelSelector.EffortMatches("Extra High", "Max"));
        Check("migrate existing H I J assignments without enabling other keys", () => {
            var legacy = Presets.Defaults().Where(p => p.Enabled).ToArray();
            var migrated = Presets.MigrateLegacy(legacy);
            return migrated.Length == 7 && migrated.Count(p => p.Enabled) == 3 && migrated.Single(p => p.Position == "H") == legacy[0];
        });
        Check("each of the seven lower keys can override independently", () => {
            try {
                foreach (var target in Presets.Defaults()) {
                    Presets.SetAll(Presets.Defaults().Select(p => p with { Enabled = p.Position == target.Position }));
                    foreach (var key in Presets.All)
                        if (new ReportDecoder().Feed(1, Packet(Notify(key.HardwareKey, 1))).Count != (key.Position == target.Position ? 1 : 0)) return false;
                }
                return true;
            } finally { Presets.SetAll(Presets.Defaults()); }
        });
        Check("default mode passes all lower keys through", () => {
            try {
                Presets.SetAll(Presets.Defaults().Select(p => p with { Enabled = false }));
                return Presets.All.All(p => new ReportDecoder().Feed(1, Packet(Notify(p.HardwareKey, 1))).Count == 0);
            } finally { Presets.SetAll(Presets.Defaults()); }
        });
        Check("reject duplicate or remapped hardware keys", () => {
            try { Presets.WithAssignments(Presets.Defaults().Select(p => p.Position == "G" ? p with { HardwareKey = "AG00" } : p)); return false; }
            catch (System.IO.InvalidDataException) { return true; }
        });
        Console.WriteLine($"{passed} tests passed.");
    }

    internal static byte[] Packet(string payload, byte channel = 2)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(payload);
        if (bytes.Length > 255) throw new ArgumentException("Fixture too large");
        return [6, channel, (byte)bytes.Length, ..bytes];
    }
}
