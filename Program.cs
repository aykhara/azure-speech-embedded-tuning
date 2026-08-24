using DotNetEnv;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;

// ============================================================
// Azure Embedded Speech STT Demo
// Phrase List ON/OFF supported
// ============================================================

// ------------------------------------------------------------
// Load .env
// ------------------------------------------------------------

Env.Load();

var license =
    Environment.GetEnvironmentVariable("EMBEDDED_SPEECH_MODEL_LICENSE");

if (string.IsNullOrWhiteSpace(license))
{
    Console.WriteLine(
        "ERROR: EMBEDDED_SPEECH_MODEL_LICENSE is not set in .env.");

    return;
}

var usePhraseList =
    bool.TryParse(
        Environment.GetEnvironmentVariable("USE_PHRASE_LIST"),
        out var phraseListEnabled)
    && phraseListEnabled;

var useCustomCorrection =
    bool.TryParse(
        Environment.GetEnvironmentVariable("USE_CUSTOM_CORRECTION"),
        out var customCorrectionEnabled)
    && customCorrectionEnabled;

var showWordLevelDetails =
    bool.TryParse(
        Environment.GetEnvironmentVariable("SHOW_WORD_LEVEL_DETAILS"),
        out var wordLevelDetailsEnabled)
    && wordLevelDetailsEnabled;

var showNBest =
    bool.TryParse(
        Environment.GetEnvironmentVariable("SHOW_NBEST"),
        out var nbestEnabled)
    && nbestEnabled;

var showJsonResult =
    bool.TryParse(
        Environment.GetEnvironmentVariable("SHOW_JSON_RESULT"),
        out var jsonResultEnabled)
    && jsonResultEnabled;

var useSemanticSegmentation =
    bool.TryParse(
        Environment.GetEnvironmentVariable("USE_SEMANTIC_SEGMENTATION"),
        out var semanticSegmentationEnabled)
    && semanticSegmentationEnabled;

var phraseListWeight =
    double.TryParse(
        Environment.GetEnvironmentVariable("PHRASE_LIST_WEIGHT"),
        out var parsedWeight)
    ? parsedWeight
    : 1.0;

// Optional pre-selection of the recognition model locale (e.g. "ja-JP").
// When empty and multiple models exist, the user is prompted at startup.
var preferredLocale =
    Environment.GetEnvironmentVariable("SPEECH_MODEL_LOCALE")?.Trim();

// Silence (ms) after speech before a phrase is finalized. Null keeps SDK default.
int? segmentationSilenceTimeoutMs =
    int.TryParse(
        Environment.GetEnvironmentVariable("SEGMENTATION_SILENCE_TIMEOUT_MS"),
        out var parsedSilenceTimeout)
    ? parsedSilenceTimeout
    : null;

if (segmentationSilenceTimeoutMs is < 0)
{
    Console.WriteLine(
        $"WARNING: SEGMENTATION_SILENCE_TIMEOUT_MS={segmentationSilenceTimeoutMs} is invalid.");

    Console.WriteLine(
        "Ignoring and using the SDK default.");

    segmentationSilenceTimeoutMs = null;
}

if (phraseListWeight < 0.0 || phraseListWeight > 2.0)
{
    Console.WriteLine(
        $"WARNING: PHRASE_LIST_WEIGHT={phraseListWeight} is out of range.");

    Console.WriteLine(
        "Using default weight 1.0.");

    phraseListWeight = 1.0;
}


// ============================================================
// Resolve paths
// ============================================================

var projectRoot =
    Directory.GetCurrentDirectory();

var modelsRoot =
    Path.Combine(projectRoot, "models");

var phrasesPath =
    Path.Combine(projectRoot, "phrases.txt");

var correctionsPath =
    Path.Combine(projectRoot, "corrections.json");


// ============================================================
// Validate models directory
// ============================================================

if (!Directory.Exists(modelsRoot))
{
    Console.WriteLine(
        "ERROR: models folder was not found:");

    Console.WriteLine(modelsRoot);

    return;
}


// ============================================================
// Find Embedded Speech models
// ============================================================

var modelDirectories =
    Directory.GetDirectories(
        modelsRoot,
        "speechmodel.*",
        SearchOption.TopDirectoryOnly
    );

if (modelDirectories.Length == 0)
{
    Console.WriteLine(
        "ERROR: No Embedded Speech model was found.");

    Console.WriteLine(
        $"Expected under: {modelsRoot}");

    return;
}


// ============================================================
// Print configuration
// ============================================================

Console.WriteLine();
Console.WriteLine("========================================");
Console.WriteLine(" Azure Embedded Speech STT Demo");
Console.WriteLine("========================================");
Console.WriteLine();

Console.WriteLine($"Models root:");
Console.WriteLine(modelsRoot);
Console.WriteLine();

Console.WriteLine(
    $"Phrase List: {(usePhraseList ? "ON" : "OFF")}");

if (usePhraseList)
{
    Console.WriteLine(
        $"Phrase List Weight: {phraseListWeight}");
}

Console.WriteLine(
    $"Custom Correction: {(useCustomCorrection ? "ON" : "OFF")}");

Console.WriteLine();


// ============================================================
// Create Embedded Speech configuration
// ============================================================

EmbeddedSpeechConfig embeddedConfig;

try
{
    embeddedConfig =
        EmbeddedSpeechConfig.FromPath(modelsRoot);
}
catch (Exception ex)
{
    Console.WriteLine(
        "ERROR: Failed to load Embedded Speech configuration.");

    Console.WriteLine(ex.Message);

    return;
}

if (useSemanticSegmentation)
{
    embeddedConfig.SetProperty(
        PropertyId.Speech_SegmentationStrategy,
        "Semantic");

    Console.WriteLine(
        "Semantic segmentation: ON");

    Console.WriteLine();
}

if (segmentationSilenceTimeoutMs is int silenceMs)
{
    embeddedConfig.SetProperty(
        PropertyId.Speech_SegmentationSilenceTimeoutMs,
        silenceMs.ToString());

    Console.WriteLine(
        $"Segmentation silence timeout: {silenceMs} ms");

    Console.WriteLine();
}

if (showWordLevelDetails)
{
    embeddedConfig.SetProperty(
        PropertyId.SpeechServiceResponse_RequestDetailedResultTrueFalse,
        "true");

    embeddedConfig.SetProperty(
        PropertyId.SpeechServiceResponse_RequestWordLevelTimestamps,
        "true");

    Console.WriteLine(
        "Word Level Details: ON");

    Console.WriteLine();
}

if (showNBest)
{
    embeddedConfig.SetProperty(
        PropertyId.SpeechServiceResponse_RequestDetailedResultTrueFalse,
        "true");

    Console.WriteLine(
        "N-best: ON");

    Console.WriteLine();
}

if (showJsonResult)
{
    embeddedConfig.SetProperty(
        PropertyId.SpeechServiceResponse_RequestDetailedResultTrueFalse,
        "true");

    Console.WriteLine(
        "JSON result: ON");

    Console.WriteLine();
}


// ============================================================
// Detect available Speech Recognition models
// ============================================================

var recognitionModels =
    embeddedConfig.GetSpeechRecognitionModels();

if (recognitionModels.Count == 0)
{
    Console.WriteLine(
        "ERROR: No speech recognition model was detected.");

    return;
}

Console.WriteLine(
    "Detected speech recognition models:");

Console.WriteLine();

for (var i = 0; i < recognitionModels.Count; i++)
{
    var model =
        recognitionModels[i];

    Console.WriteLine($"[{i}]");
    Console.WriteLine($"  Name:    {model.Name}");
    Console.WriteLine($"  Version: {model.Version}");
    Console.WriteLine(
        $"  Locales: {string.Join(", ", model.Locales)}");

    Console.WriteLine();
}


// ============================================================
// Select recognition model
// ============================================================

var recognitionModel =
    SelectRecognitionModel(
        recognitionModels,
        preferredLocale);

if (recognitionModel is null)
{
    Console.WriteLine(
        "ERROR: No recognition model was selected.");

    return;
}

Console.WriteLine("Using model:");

Console.WriteLine(
    recognitionModel.Name);

Console.WriteLine(
    $"Locales: {string.Join(", ", recognitionModel.Locales)}");

Console.WriteLine();


// ============================================================
// Configure model + license
// ============================================================

try
{
    embeddedConfig.SetSpeechRecognitionModel(
        recognitionModel.Name,
        license
    );
}
catch (Exception ex)
{
    Console.WriteLine(
        "ERROR: Failed to configure speech recognition model.");

    Console.WriteLine(ex.Message);

    return;
}

Console.WriteLine(
    $"Configured model: {embeddedConfig.SpeechRecognitionModelName}");

Console.WriteLine();


// ============================================================
// Create microphone input
// ============================================================

using var audioConfig =
    AudioConfig.FromDefaultMicrophoneInput();


// ============================================================
// Create recognizer
// ============================================================

using var recognizer =
    new SpeechRecognizer(
        embeddedConfig,
        audioConfig
    );


// ============================================================
// Configure Phrase List
// ============================================================

if (usePhraseList)
{
    if (!File.Exists(phrasesPath))
    {
        Console.WriteLine(
            "WARNING: USE_PHRASE_LIST=true but phrases.txt was not found.");

        Console.WriteLine(
            $"Expected path: {phrasesPath}");

        Console.WriteLine(
            "Continuing without Phrase List.");

        Console.WriteLine();
    }
    else
    {
        try
        {
            var phrases =
                File.ReadAllLines(phrasesPath)
                    .Select(line => line.Trim())
                    .Where(line =>
                        !string.IsNullOrWhiteSpace(line)
                        && !line.StartsWith("#"))
                    .Distinct()
                    .ToList();

            if (phrases.Count == 0)
            {
                Console.WriteLine(
                    "WARNING: phrases.txt contains no valid phrases.");

                Console.WriteLine();
            }
            else
            {
                var phraseList =
                    PhraseListGrammar.FromRecognizer(
                        recognizer);

                foreach (var phrase in phrases)
                {
                    phraseList.AddPhrase(
                        phrase);
                }

                phraseList.SetWeight(
                    phraseListWeight);

                Console.WriteLine(
                    $"Loaded {phrases.Count} phrases.");

                Console.WriteLine(
                    $"Phrase List weight = {phraseListWeight}");

                Console.WriteLine();

                Console.WriteLine(
                    "Phrase List:");

                foreach (var phrase in phrases)
                {
                    Console.WriteLine(
                        $"  - {phrase}");
                }

                Console.WriteLine();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                "ERROR: Failed to configure Phrase List.");

            Console.WriteLine(
                ex.Message);

            return;
        }
    }
}
else
{
    Console.WriteLine(
        "Phrase List is disabled.");

    Console.WriteLine();
}


// ============================================================
// Configure Custom Correction
// ============================================================

// Misrecognition pattern (lowercase) -> correct spelling.
var corrections = new List<(string Pattern, string Correct)>();

if (useCustomCorrection)
{
    if (!File.Exists(correctionsPath))
    {
        Console.WriteLine(
            "WARNING: USE_CUSTOM_CORRECTION=true but corrections.json was not found.");

        Console.WriteLine(
            $"Expected path: {correctionsPath}");

        Console.WriteLine(
            "Continuing without Custom Correction.");

        Console.WriteLine();
    }
    else
    {
        try
        {
            var json =
                File.ReadAllText(correctionsPath);

            var rules =
                System.Text.Json.JsonSerializer
                    .Deserialize<Dictionary<string, List<string>>>(json)
                    ?? new Dictionary<string, List<string>>();

            // Longer patterns first so they win over shorter substrings.
            corrections =
                rules
                    .SelectMany(rule =>
                        rule.Value.Select(pattern =>
                            (Pattern: pattern.Trim().ToLowerInvariant(),
                             Correct: rule.Key)))
                    .Where(entry => !string.IsNullOrWhiteSpace(entry.Pattern))
                    .OrderByDescending(entry => entry.Pattern.Length)
                    .ToList();

            if (corrections.Count == 0)
            {
                Console.WriteLine(
                    "WARNING: corrections.json contains no valid rules.");

                Console.WriteLine();
            }
            else
            {
                Console.WriteLine(
                    $"Loaded {corrections.Count} correction patterns.");

                Console.WriteLine(
                    "Custom Correction:");

                foreach (var rule in rules)
                {
                    Console.WriteLine(
                        $"  - {rule.Key} <= {string.Join(", ", rule.Value)}");
                }

                Console.WriteLine();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                "ERROR: Failed to configure Custom Correction.");

            Console.WriteLine(
                ex.Message);

            return;
        }
    }
}
else
{
    Console.WriteLine(
        "Custom Correction is disabled.");

    Console.WriteLine();
}


// ============================================================
// Recognition events
// ============================================================

recognizer.SessionStarted += (_, _) =>
{
    Console.WriteLine();
    Console.WriteLine(
        "Recognition started.");

    Console.WriteLine();
};


recognizer.Recognizing += (_, e) =>
{
    if (!string.IsNullOrWhiteSpace(
        e.Result.Text))
    {
        Console.WriteLine(
            $"RECOGNIZING: {e.Result.Text}");
    }
};


recognizer.Recognized += (_, e) =>
{
    switch (e.Result.Reason)
    {
        case ResultReason.RecognizedSpeech:

            if (!string.IsNullOrWhiteSpace(
                e.Result.Text))
            {
                var text =
                    ApplyCorrections(e.Result.Text, corrections);

                Console.WriteLine();
                Console.WriteLine(
                    $"RECOGNIZED:  {text}");

                Console.WriteLine();

                if (showJsonResult)
                {
                    Console.WriteLine(
                        "JSON result:");

                    Console.WriteLine(
                        e.Result.Properties.GetProperty(
                            PropertyId.SpeechServiceResponse_JsonResult));

                    Console.WriteLine();
                }

                if (showNBest)
                {
                    PrintNBest(e.Result);
                }

                if (showWordLevelDetails)
                {
                    PrintWordLevelDetails(e.Result);
                }
            }

            break;


        case ResultReason.NoMatch:

            Console.WriteLine(
                "NOMATCH: Speech could not be recognized.");

            break;
    }
};


recognizer.Canceled += (_, e) =>
{
    Console.WriteLine();
    Console.WriteLine(
        $"[Canceled] Reason: {e.Reason}");

    if (e.Reason ==
        CancellationReason.Error)
    {
        Console.WriteLine(
            $"ErrorCode: {e.ErrorCode}");

        Console.WriteLine(
            $"ErrorDetails: {e.ErrorDetails}");
    }

    Console.WriteLine();
};


recognizer.SessionStopped += (_, _) =>
{
    Console.WriteLine();
    Console.WriteLine(
        "Recognition stopped.");

    Console.WriteLine();
};


// ============================================================
// Start continuous recognition
// ============================================================

Console.WriteLine(
    "----------------------------------------");

Console.WriteLine(
    "Listening...");

Console.WriteLine(
    $"Speak in: {string.Join(", ", recognitionModel.Locales)}");

Console.WriteLine();

Console.WriteLine(
    "Press ENTER to stop.");

Console.WriteLine(
    "----------------------------------------");

Console.WriteLine();

try
{
    await recognizer
        .StartContinuousRecognitionAsync();

    Console.ReadLine();

    await recognizer
        .StopContinuousRecognitionAsync();
}
catch (Exception ex)
{
    Console.WriteLine();

    Console.WriteLine(
        "ERROR while running recognition:");

    Console.WriteLine(
        ex.Message);
}

Console.WriteLine();

Console.WriteLine(
    "Done.");


// ============================================================
// Helpers
// ============================================================

// Prints all N-best recognition candidates from the detailed JSON result.
static void PrintNBest(SpeechRecognitionResult result)
{
    var json =
        result.Properties.GetProperty(
            PropertyId.SpeechServiceResponse_JsonResult);

    if (string.IsNullOrWhiteSpace(json))
    {
        return;
    }

    try
    {
        using var document =
            System.Text.Json.JsonDocument.Parse(json);

        if (!document.RootElement.TryGetProperty("NBest", out var nbest)
            || nbest.GetArrayLength() == 0)
        {
            return;
        }

        Console.WriteLine("N-best candidates:");

        var index = 1;

        foreach (var candidate in nbest.EnumerateArray())
        {
            var display =
                candidate.TryGetProperty("Display", out var d)
                    ? d.GetString()
                    : candidate.TryGetProperty("Lexical", out var l)
                        ? l.GetString()
                        : string.Empty;

            var confidence =
                candidate.TryGetProperty("Confidence", out var c)
                    ? c.GetDouble()
                    : double.NaN;

            Console.WriteLine(
                $"  [{index}] {display}  (confidence: {confidence:F3})");

            index++;
        }

        Console.WriteLine();
    }
    catch (Exception ex)
    {
        Console.WriteLine(
            $"WARNING: Failed to parse N-best results: {ex.Message}");

        Console.WriteLine();
    }
}

// Prints per-word timing/confidence from the detailed JSON result.
static void PrintWordLevelDetails(SpeechRecognitionResult result)
{
    var json =
        result.Properties.GetProperty(
            PropertyId.SpeechServiceResponse_JsonResult);

    if (string.IsNullOrWhiteSpace(json))
    {
        return;
    }

    try
    {
        using var document =
            System.Text.Json.JsonDocument.Parse(json);

        if (!document.RootElement.TryGetProperty("NBest", out var nbest)
            || nbest.GetArrayLength() == 0)
        {
            return;
        }

        var best = nbest[0];

        if (!best.TryGetProperty("Words", out var words)
            || words.GetArrayLength() == 0)
        {
            return;
        }

        Console.WriteLine("Word Level Details:");

        foreach (var word in words.EnumerateArray())
        {
            var text =
                word.TryGetProperty("Word", out var w)
                    ? w.GetString()
                    : string.Empty;

            var confidence =
                word.TryGetProperty("Confidence", out var c)
                    ? c.GetDouble()
                    : double.NaN;

            // Offset/Duration are in 100-nanosecond ticks.
            var offsetMs =
                word.TryGetProperty("Offset", out var o)
                    ? o.GetInt64() / 10000.0
                    : 0.0;

            var durationMs =
                word.TryGetProperty("Duration", out var d)
                    ? d.GetInt64() / 10000.0
                    : 0.0;

            Console.WriteLine(
                $"  - {text}  (confidence: {confidence:F3}, "
                + $"offset: {offsetMs:F0} ms, duration: {durationMs:F0} ms)");
        }

        Console.WriteLine();
    }
    catch (Exception ex)
    {
        Console.WriteLine(
            $"WARNING: Failed to parse word-level details: {ex.Message}");

        Console.WriteLine();
    }
}

// Replaces known misrecognitions with the correct spelling (case-insensitive).
static string ApplyCorrections(
    string text,
    IReadOnlyList<(string Pattern, string Correct)> corrections)
{
    if (string.IsNullOrWhiteSpace(text) || corrections.Count == 0)
    {
        return text;
    }

    var result = text;

    foreach (var (pattern, correct) in corrections)
    {
        result =
            System.Text.RegularExpressions.Regex.Replace(
                result,
                System.Text.RegularExpressions.Regex.Escape(pattern),
                correct.Replace("$", "$$"),
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    return result;
}

static SpeechRecognitionModel? SelectRecognitionModel(
    IReadOnlyList<SpeechRecognitionModel> models,
    string? preferredLocale)
{
    // 1) Non-interactive selection via SPEECH_MODEL_LOCALE.
    if (!string.IsNullOrWhiteSpace(preferredLocale))
    {
        var match =
            models.FirstOrDefault(m =>
                m.Locales.Any(locale =>
                    string.Equals(
                        locale,
                        preferredLocale,
                        StringComparison.OrdinalIgnoreCase)));

        if (match is not null)
        {
            return match;
        }

        Console.WriteLine(
            $"WARNING: No model matched SPEECH_MODEL_LOCALE={preferredLocale}.");

        Console.WriteLine();
    }

    // 2) Only one model available.
    if (models.Count == 1)
    {
        return models[0];
    }

    // 3) Prompt the user to choose.
    while (true)
    {
        Console.Write(
            $"Select a model [0-{models.Count - 1}] (default 0): ");

        var input =
            Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(input))
        {
            return models[0];
        }

        if (int.TryParse(input, out var index)
            && index >= 0
            && index < models.Count)
        {
            return models[index];
        }

        Console.WriteLine(
            "Invalid selection. Please try again.");
    }
}