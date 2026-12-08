using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using RadioWebControl.Core.Services.Spectrum;

namespace Yaesu_Web_Control.Services.Sdr
{
    public enum SpurProfileScope
    {
        Sdr,
        Radio,
    }

    public sealed class SpurProfileMatch
    {
        [JsonPropertyName("deviceLabelContains")]
        public string? DeviceLabelContains { get; set; }

        [JsonPropertyName("deviceKeyPrefix")]
        public string? DeviceKeyPrefix { get; set; }

        [JsonPropertyName("radioModels")]
        public List<string>? RadioModels { get; set; }

        [JsonPropertyName("requireIfOutTap")]
        public bool? RequireIfOutTap { get; set; }
    }

    public sealed class SpurRuleCondition
    {
        [JsonPropertyName("hardwareAdcRatesHz")]
        public List<double>? HardwareAdcRatesHz { get; set; }

        [JsonPropertyName("effectiveSampleRatesHz")]
        public List<double>? EffectiveSampleRatesHz { get; set; }

        [JsonPropertyName("ifKHz")]
        public List<int>? IfKHz { get; set; }

        [JsonPropertyName("tuneMinHz")]
        public double? TuneMinHz { get; set; }

        [JsonPropertyName("tuneMaxHz")]
        public double? TuneMaxHz { get; set; }

        [JsonPropertyName("modes")]
        public List<string>? Modes { get; set; }
    }

    public sealed class SpurProfileRule
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>rfFixed | basebandFixed | linearMix | iqImage | radioLo</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>tone | replace</summary>
        [JsonPropertyName("kind")]
        public string Kind { get; set; } = "tone";

        [JsonPropertyName("freqHz")]
        public double? FreqHz { get; set; }

        [JsonPropertyName("offsetHz")]
        public double? OffsetHz { get; set; }

        [JsonPropertyName("sourceRfHz")]
        public double? SourceRfHz { get; set; }

        [JsonPropertyName("a")]
        public double? A { get; set; }

        [JsonPropertyName("bHz")]
        public double? BHz { get; set; }

        /// <summary>dialIfPlusVfo | vfoPlusOffset</summary>
        [JsonPropertyName("loFormula")]
        public string? LoFormula { get; set; }

        [JsonPropertyName("requireKnownMenuOffsets")]
        public bool RequireKnownMenuOffsets { get; set; }

        [JsonPropertyName("when")]
        public SpurRuleCondition? When { get; set; }
    }

    public sealed class SpurProfileDefinition
    {
        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; } = 1;

        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>sdr | radio</summary>
        [JsonPropertyName("scope")]
        public string Scope { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("match")]
        public SpurProfileMatch? Match { get; set; }

        [JsonPropertyName("rules")]
        public List<SpurProfileRule> Rules { get; set; } = new();

        [JsonIgnore]
        public bool IsBuiltIn { get; set; }

        [JsonIgnore]
        public string RawJson { get; set; } = string.Empty;

        [JsonIgnore]
        public SpurProfileScope ParsedScope =>
            string.Equals(Scope, "radio", StringComparison.OrdinalIgnoreCase)
                ? SpurProfileScope.Radio
                : SpurProfileScope.Sdr;
    }

    public sealed record InvalidSpurProfile(string FileName, string Error);

    public sealed record SpurSdrContext(
        string DeviceLabel,
        string DeviceKey,
        double TuneHz,
        double EffectiveSampleRateHz,
        double HardwareAdcRateHz,
        int ActiveIfKHz);

    public sealed record SpurRadioContext(
        string? RadioModel,
        string Vfo,
        bool IfOutTapInUse,
        long VfoHz,
        string? Mode,
        int IfShiftHz,
        int RttyShiftHz,
        int DataOffsetHz,
        bool DataOffsetKnown,
        bool RttyShiftKnown,
        Func<long?>? DialIfHzResolver = null);

    public static partial class SpurProfileValidator
    {
        public const int SupportedSchemaVersion = 1;
        public const int MaxFileBytes = 64 * 1024;
        public const int MaxCustomProfiles = 64;
        public const int MaxRulesPerProfile = 64;
        public const int MaxActiveRulesPerVfo = 128;
        public const double MaxReasonableFreqHz = 1e11; // 100 GHz upper sanity bound

        // \z, not $: "$" also matches before a trailing newline, so "abc\n" would pass as an id.
        [GeneratedRegex(@"^[a-z0-9][a-z0-9\-_]{0,63}\z", RegexOptions.CultureInvariant)]
        private static partial Regex IdPattern();

        public static bool IsValidId(string? id) => !string.IsNullOrEmpty(id) && IdPattern().IsMatch(id);

        public static bool TryParseAndValidate(
            string json,
            bool isBuiltIn,
            out SpurProfileDefinition? profile,
            out string? error)
        {
            profile = null;
            error = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Profile JSON is empty.";
                return false;
            }
            if (System.Text.Encoding.UTF8.GetByteCount(json) > MaxFileBytes)
            {
                error = $"Profile JSON exceeds {MaxFileBytes / 1024} KB limit.";
                return false;
            }

            SpurProfileDefinition? parsed;
            try
            {
                parsed = JsonSerializer.Deserialize<SpurProfileDefinition>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    // A misspelt member ("basebandHz" for "basebandOffsetHz") must be an error, not a silently ignored rule field.
                    UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true,
                });
            }
            catch (Exception ex)
            {
                error = $"Invalid JSON: {ex.Message}";
                return false;
            }

            if (parsed is null)
            {
                error = "Profile JSON deserialized to null.";
                return false;
            }

            if (parsed.SchemaVersion != SupportedSchemaVersion)
            {
                error = $"Unsupported schemaVersion {parsed.SchemaVersion} (expected {SupportedSchemaVersion}).";
                return false;
            }

            if (!IsValidId(parsed.Id))
            {
                error = $"Invalid profile id '{parsed.Id}'. Use lowercase letters, digits, '-' or '_' (1-64 chars).";
                return false;
            }

            if (string.IsNullOrWhiteSpace(parsed.Name) || parsed.Name.Length > 120)
            {
                error = "Profile name must be 1-120 characters.";
                return false;
            }

            if (!string.Equals(parsed.Scope, "sdr", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(parsed.Scope, "radio", StringComparison.OrdinalIgnoreCase))
            {
                error = $"Invalid scope '{parsed.Scope}' (expected 'sdr' or 'radio').";
                return false;
            }

            if (parsed.Rules is null || parsed.Rules.Count == 0)
            {
                error = "Profile must define at least one rule.";
                return false;
            }

            if (parsed.Rules.Count > MaxRulesPerProfile)
            {
                error = $"Profile defines {parsed.Rules.Count} rules (max {MaxRulesPerProfile}).";
                return false;
            }

            var seenRuleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < parsed.Rules.Count; i++)
            {
                var r = parsed.Rules[i];
                if (r is null) { error = $"Rule[{i}] is null."; return false; }
                if (!string.IsNullOrEmpty(r.Id) && !seenRuleIds.Add(r.Id))
                {
                    error = $"Duplicate rule id '{r.Id}'.";
                    return false;
                }
                if (!TryValidateRule(r, i, out error)) return false;
            }

            parsed.IsBuiltIn = isBuiltIn;
            parsed.RawJson = json;
            profile = parsed;
            return true;
        }

        private static bool TryValidateRule(SpurProfileRule r, int index, out string? error)
        {
            error = null;
            if (!string.Equals(r.Kind, "tone", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(r.Kind, "replace", StringComparison.OrdinalIgnoreCase))
            {
                error = $"Rule[{index}] has invalid kind '{r.Kind}' (expected 'tone' or 'replace').";
                return false;
            }

            switch (r.Type?.ToLowerInvariant())
            {
                case "rffixed":
                    if (!IsValidPositiveFreq(r.FreqHz))
                    { error = $"Rule[{index}] rfFixed requires finite freqHz in (0, {MaxReasonableFreqHz:E0})."; return false; }
                    break;
                case "basebandfixed":
                    if (r.OffsetHz is not double bb || !double.IsFinite(bb) || Math.Abs(bb) >= MaxReasonableFreqHz)
                    { error = $"Rule[{index}] basebandFixed requires finite offsetHz."; return false; }
                    break;
                case "iqimage":
                    if (!IsValidPositiveFreq(r.SourceRfHz))
                    { error = $"Rule[{index}] iqImage requires finite sourceRfHz in (0, {MaxReasonableFreqHz:E0})."; return false; }
                    break;
                case "linearmix":
                    if (r.A is not double a || !double.IsFinite(a) || Math.Abs(a) > 64.0)
                    { error = $"Rule[{index}] linearMix requires finite 'a' with |a| <= 64."; return false; }
                    if (r.BHz is not double b || !double.IsFinite(b) || Math.Abs(b) > MaxReasonableFreqHz * 64.0)
                    { error = $"Rule[{index}] linearMix requires finite bHz."; return false; }
                    break;
                case "radiolo":
                    string formula = (r.LoFormula ?? "").ToLowerInvariant();
                    if (formula is not ("dialifplusvfo" or "vfoplusoffset"))
                    { error = $"Rule[{index}] radioLo requires loFormula 'dialIfPlusVfo' or 'vfoPlusOffset'."; return false; }
                    if (formula == "vfoplusoffset" && (r.OffsetHz is not double off || !double.IsFinite(off) || Math.Abs(off) >= MaxReasonableFreqHz))
                    { error = $"Rule[{index}] radioLo vfoPlusOffset requires finite offsetHz."; return false; }
                    break;
                default:
                    error = $"Rule[{index}] has unknown type '{r.Type}'.";
                    return false;
            }

            if (r.When is { } w)
            {
                if (w.TuneMinHz is double tmin && (!double.IsFinite(tmin) || tmin < 0))
                { error = $"Rule[{index}] has invalid tuneMinHz."; return false; }
                if (w.TuneMaxHz is double tmax && (!double.IsFinite(tmax) || tmax < 0))
                { error = $"Rule[{index}] has invalid tuneMaxHz."; return false; }
                if (w.TuneMinHz is double lo && w.TuneMaxHz is double hi && lo > hi)
                { error = $"Rule[{index}] tuneMinHz ({lo}) > tuneMaxHz ({hi})."; return false; }
                if (w.HardwareAdcRatesHz is { } hr && hr.Any(v => !double.IsFinite(v) || v <= 0))
                { error = $"Rule[{index}] hardwareAdcRatesHz must be finite and > 0."; return false; }
                if (w.EffectiveSampleRatesHz is { } er && er.Any(v => !double.IsFinite(v) || v <= 0))
                { error = $"Rule[{index}] effectiveSampleRatesHz must be finite and > 0."; return false; }
            }

            return true;
        }

        private static bool IsValidPositiveFreq(double? hz) =>
            hz is double v && double.IsFinite(v) && v > 0 && v < MaxReasonableFreqHz;
    }

    /// <summary>
    /// Loads built-in spur profiles from embedded JSON resources and user custom profiles from
    /// <c>%APPDATA%\MM5AGM\Yaesu Web Control\spur-profiles\*.json</c> using the exact same parser
    /// and validator.
    /// </summary>
    public sealed class SpurProfileStore
    {
        private readonly string _customDir;
        private readonly object _lock = new();
        // Serialises disk access (Reload / import / delete) so a reader never sees a half-finished change
        // and two imports cannot both pass the profile-count check.
        private readonly object _ioLock = new();
        private Dictionary<string, SpurProfileDefinition> _profiles = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _paths = new(StringComparer.OrdinalIgnoreCase);   // custom profile id -> file
        private string _stamp = "";
        private List<InvalidSpurProfile> _invalid = new();
        private readonly IReadOnlyList<SpurProfileDefinition> _builtIns;

        public SpurProfileStore(string? customDirectory = null)
        {
            _customDir = customDirectory ?? DefaultCustomDirectory();
            _builtIns = LoadBuiltIns();
            Reload();
        }

        public static string DefaultCustomDirectory() =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MM5AGM", "Yaesu Web Control", "spur-profiles");

        public string CustomDirectory => _customDir;

        public IReadOnlyList<SpurProfileDefinition> GetAll()
        {
            lock (_lock) return _profiles.Values.OrderBy(p => !p.IsBuiltIn).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public IReadOnlyList<InvalidSpurProfile> GetInvalid()
        {
            lock (_lock) return _invalid.ToList();
        }

        public SpurProfileDefinition? TryGet(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            lock (_lock) return _profiles.TryGetValue(id, out var p) ? p : null;
        }

        /// <summary>Name, size and time of every custom profile file: changes when one is added, edited or removed.</summary>
        private string DirectoryStamp()
        {
            if (!Directory.Exists(_customDir)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var f in Directory.EnumerateFiles(_customDir, "*.json", SearchOption.TopDirectoryOnly)
                         .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var fi = new FileInfo(f);
                sb.Append(fi.Name).Append('|').Append(fi.Length).Append('|').Append(fi.LastWriteTimeUtc.Ticks).Append(';');
            }
            return sb.ToString();
        }

        /// <summary>Reloads only when a custom profile file was added, edited or removed; returns whether it did.</summary>
        public bool ReloadIfChanged()
        {
            lock (_ioLock)
            {
                string stamp;
                try { stamp = DirectoryStamp(); } catch (IOException) { return false; }
                if (stamp == _stamp) return false;
                Reload();
                return true;
            }
        }

        public void Reload()
        {
          lock (_ioLock)
          {
            string stamp;
            try { stamp = DirectoryStamp(); } catch (IOException) { stamp = ""; }
            var next = new Dictionary<string, SpurProfileDefinition>(StringComparer.OrdinalIgnoreCase);
            var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var invalid = new List<InvalidSpurProfile>();

            foreach (var b in _builtIns)
                next[b.Id] = b;

            if (Directory.Exists(_customDir))
            {
                var files = Directory.EnumerateFiles(_customDir, "*.json", SearchOption.TopDirectoryOnly)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                int loadedCustom = 0;
                foreach (var file in files)
                {
                    string fileName = Path.GetFileName(file);
                    if (loadedCustom >= SpurProfileValidator.MaxCustomProfiles)
                    {
                        invalid.Add(new InvalidSpurProfile(fileName, $"Exceeded maximum of {SpurProfileValidator.MaxCustomProfiles} custom profiles."));
                        continue;
                    }
                    try
                    {
                        var fi = new FileInfo(file);
                        if (fi.Length > SpurProfileValidator.MaxFileBytes)
                        {
                            invalid.Add(new InvalidSpurProfile(fileName, $"File exceeds {SpurProfileValidator.MaxFileBytes / 1024} KB limit."));
                            continue;
                        }
                        string json = File.ReadAllText(file);
                        if (!SpurProfileValidator.TryParseAndValidate(json, isBuiltIn: false, out var def, out var err) || def is null)
                        {
                            invalid.Add(new InvalidSpurProfile(fileName, err ?? "Invalid profile."));
                            continue;
                        }
                        if (next.ContainsKey(def.Id))
                        {
                            invalid.Add(new InvalidSpurProfile(fileName, $"Duplicate profile id '{def.Id}' (collides with built-in or another profile)."));
                            continue;
                        }
                        next[def.Id] = def;
                        paths[def.Id] = file;
                        loadedCustom++;
                    }
                    catch (Exception ex)
                    {
                        invalid.Add(new InvalidSpurProfile(fileName, ex.Message));
                    }
                }
            }

            lock (_lock)
            {
                _profiles = next;
                _paths = paths;
                _invalid = invalid;
                _stamp = stamp;
            }
          }
        }

        public bool TryImportCustom(string json, out SpurProfileDefinition? imported, out string? error)
        {
            imported = null;
            if (!SpurProfileValidator.TryParseAndValidate(json, isBuiltIn: false, out var def, out error) || def is null)
                return false;

            if (_builtIns.Any(b => string.Equals(b.Id, def.Id, StringComparison.OrdinalIgnoreCase)))
            {
                error = $"Profile id '{def.Id}' is reserved by a built-in profile.";
                return false;
            }

            lock (_ioLock)
            {
                try
                {
                    Directory.CreateDirectory(_customDir);
                    string fullDir = Path.GetFullPath(_customDir);
                    // Replace the file that already holds this id (it may not be named <id>.json).
                    string targetPath = _paths.TryGetValue(def.Id, out var existing)
                        ? Path.GetFullPath(existing)
                        : Path.GetFullPath(Path.Combine(fullDir, def.Id + ".json"));
                    if (!targetPath.StartsWith(fullDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Invalid profile path.";
                        return false;
                    }

                    // Enforce total custom profile count cap when creating a new file
                    if (!File.Exists(targetPath))
                    {
                        int existingCustom = Directory.EnumerateFiles(fullDir, "*.json", SearchOption.TopDirectoryOnly).Count();
                        if (existingCustom >= SpurProfileValidator.MaxCustomProfiles)
                        {
                            error = $"Maximum of {SpurProfileValidator.MaxCustomProfiles} custom profiles reached.";
                            return false;
                        }
                    }

                    // Write beside, then move over: a crash or a concurrent reader never sees a half-written profile.
                    string tmp = targetPath + ".tmp";
                    try
                    {
                        File.WriteAllText(tmp, json);
                        File.Move(tmp, targetPath, overwrite: true);
                    }
                    finally
                    {
                        try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    error = $"Could not write the profile: {ex.Message}";
                    return false;
                }

                Reload();
                imported = TryGet(def.Id);
                return imported is not null;
            }
        }

        public bool TryDeleteCustom(string id, out string? error)
        {
            error = null;
            if (!SpurProfileValidator.IsValidId(id))
            {
                error = "Invalid profile id.";
                return false;
            }
            if (_builtIns.Any(b => string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Built-in profiles cannot be deleted.";
                return false;
            }

            lock (_ioLock)
            {
                string fullDir = Path.GetFullPath(_customDir);
                // The file that holds the id, wherever it is named (a profile dropped in by hand need not be <id>.json).
                string? mapped;
                lock (_lock) _paths.TryGetValue(id, out mapped);
                if (mapped is null)
                {
                    error = "Custom profile not found.";
                    return false;
                }
                string targetPath = Path.GetFullPath(mapped);
                if (!targetPath.StartsWith(fullDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Invalid profile path.";
                    return false;
                }

                try { File.Delete(targetPath); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    error = $"Could not delete the profile: {ex.Message}";
                    return false;
                }
                Reload();
                return true;
            }
        }

        private static IReadOnlyList<SpurProfileDefinition> LoadBuiltIns()
        {
            var asm = Assembly.GetExecutingAssembly();
            var list = new List<SpurProfileDefinition>();
            foreach (string resName in asm.GetManifestResourceNames()
                .Where(n => n.Contains("SpurProfiles", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
            {
                using var s = asm.GetManifestResourceStream(resName);
                if (s is null) continue;
                using var sr = new StreamReader(s);
                string json = sr.ReadToEnd();
                if (SpurProfileValidator.TryParseAndValidate(json, isBuiltIn: true, out var def, out var err) && def is not null)
                    list.Add(def);
                else
                    throw new InvalidOperationException($"Built-in spur profile resource '{resName}' failed validation: {err}");
            }
            return list;
        }
    }

    public static class SpurProfileEvaluator
    {
        public static IReadOnlyList<SpurLine> EvaluateSdrProfiles(
            IEnumerable<SpurProfileDefinition> profiles,
            SpurSdrContext ctx)
        {
            var result = new List<SpurLine>();
            foreach (var p in profiles)
            {
                if (p.ParsedScope != SpurProfileScope.Sdr) continue;
                if (!MatchesSdr(p.Match, ctx)) continue;

                foreach (var rule in p.Rules)
                {
                    if (result.Count >= SpurProfileValidator.MaxActiveRulesPerVfo) return result;
                    if (!MatchesSdrCondition(rule.When, ctx)) continue;

                    var kind = ParseKind(rule.Kind);
                    double? bbHz = ComputeSdrBasebandHz(rule, ctx.TuneHz);
                    if (bbHz is double f && double.IsFinite(f))
                        result.Add(new SpurLine(f, kind));
                }
            }
            return result;
        }

        public static IReadOnlyList<SpurModel.RfLine> EvaluateRadioProfiles(
            IEnumerable<SpurProfileDefinition> profiles,
            SpurRadioContext ctx)
        {
            var result = new List<SpurModel.RfLine>();
            foreach (var p in profiles)
            {
                if (p.ParsedScope != SpurProfileScope.Radio) continue;
                if (!MatchesRadio(p.Match, ctx)) continue;

                foreach (var rule in p.Rules)
                {
                    if (result.Count >= SpurProfileValidator.MaxActiveRulesPerVfo) return result;
                    if (!MatchesRadioCondition(rule.When, ctx)) continue;

                    var kind = ParseKind(rule.Kind);
                    long? rfHz = ComputeRadioRfHz(rule, ctx);
                    if (rfHz is long f && f > 0 && f < SpurProfileValidator.MaxReasonableFreqHz)
                        result.Add(new SpurModel.RfLine(f, kind));
                }
            }
            return result;
        }

        public static bool HasRadioLoRules(IEnumerable<SpurProfileDefinition> profiles) =>
            profiles.Any(p => p.ParsedScope == SpurProfileScope.Radio
                && p.Rules.Any(r => string.Equals(r.Type, "radioLo", StringComparison.OrdinalIgnoreCase)));

        private static bool MatchesSdr(SpurProfileMatch? m, SpurSdrContext ctx)
        {
            if (m is null) return true;
            if (!string.IsNullOrWhiteSpace(m.DeviceLabelContains)
                && !ctx.DeviceLabel.Contains(m.DeviceLabelContains, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.IsNullOrWhiteSpace(m.DeviceKeyPrefix)
                && !ctx.DeviceKey.StartsWith(m.DeviceKeyPrefix, StringComparison.OrdinalIgnoreCase))
                return false;
            return true;
        }

        private static bool MatchesRadio(SpurProfileMatch? m, SpurRadioContext ctx)
        {
            if (m is null) return true;
            if (m.RadioModels is { Count: > 0 } models
                && !models.Any(rm => string.Equals(rm, ctx.RadioModel, StringComparison.OrdinalIgnoreCase)))
                return false;
            if (m.RequireIfOutTap == true && !ctx.IfOutTapInUse)
                return false;
            return true;
        }

        private static bool MatchesSdrCondition(SpurRuleCondition? w, SpurSdrContext ctx)
        {
            if (w is null) return true;
            if (w.EffectiveSampleRatesHz is { Count: > 0 } er && !er.Any(r => Math.Abs(r - ctx.EffectiveSampleRateHz) < 1.0))
                return false;
            if (w.HardwareAdcRatesHz is { Count: > 0 } hr && !hr.Any(r => Math.Abs(r - ctx.HardwareAdcRateHz) < 1.0))
                return false;
            if (w.IfKHz is { Count: > 0 } ifs && !ifs.Contains(ctx.ActiveIfKHz))
                return false;
            if (w.TuneMinHz is double tmin && ctx.TuneHz < tmin)
                return false;
            if (w.TuneMaxHz is double tmax && ctx.TuneHz > tmax)
                return false;
            return true;
        }

        private static bool MatchesRadioCondition(SpurRuleCondition? w, SpurRadioContext ctx)
        {
            if (w is null) return true;
            if (w.Modes is { Count: > 0 } modes)
            {
                string mode = (ctx.Mode ?? "").ToUpperInvariant();
                if (!modes.Any(m => string.Equals(m, mode, StringComparison.OrdinalIgnoreCase)))
                    return false;
            }
            return true;
        }

        private static double? ComputeSdrBasebandHz(SpurProfileRule rule, double tuneHz)
        {
            switch (rule.Type.ToLowerInvariant())
            {
                case "rffixed":
                    return rule.FreqHz is double rf ? rf - tuneHz : null;
                case "basebandfixed":
                    return rule.OffsetHz;
                case "iqimage":
                    return rule.SourceRfHz is double src ? Math.Round(2.0 * tuneHz - src) - tuneHz : null;
                case "linearmix":
                    if (rule.A is not double a || rule.BHz is not double b) return null;
                    double targetRf = Math.Round(a * tuneHz + b);
                    if (!double.IsFinite(targetRf) || targetRf <= 0 || targetRf >= SpurProfileValidator.MaxReasonableFreqHz)
                        return null;
                    return targetRf - tuneHz;
                default:
                    return null;
            }
        }

        private static long? ComputeRadioRfHz(SpurProfileRule rule, SpurRadioContext ctx)
        {
            switch (rule.Type.ToLowerInvariant())
            {
                case "rffixed":
                    return rule.FreqHz is double rf ? (long)Math.Round(rf) : null;
                case "radiolo":
                    if (ctx.VfoHz <= 0) return null;
                    string mode = (ctx.Mode ?? "").ToUpperInvariant();
                    if (rule.RequireKnownMenuOffsets)
                    {
                        if (mode is "DATA-U" or "DATA-L" && !ctx.DataOffsetKnown) return null;
                        if (mode is "RTTY-L" or "RTTY-U" && !ctx.RttyShiftKnown) return null;
                    }
                    if (string.Equals(rule.LoFormula, "dialIfPlusVfo", StringComparison.OrdinalIgnoreCase))
                    {
                        long? dialIf = ctx.DialIfHzResolver?.Invoke();
                        return dialIf is long d ? ctx.VfoHz + d : null;
                    }
                    if (string.Equals(rule.LoFormula, "vfoPlusOffset", StringComparison.OrdinalIgnoreCase)
                        && rule.OffsetHz is double off)
                    {
                        return ctx.VfoHz + (long)Math.Round(off);
                    }
                    return null;
                default:
                    return null;
            }
        }

        private static SpurKind ParseKind(string kind) =>
            string.Equals(kind, "replace", StringComparison.OrdinalIgnoreCase)
                ? SpurKind.Replace
                : SpurKind.Tone;
    }
}
