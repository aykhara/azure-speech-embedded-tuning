# Azure Speech Embedded STT Demo (C#)

This project demonstrates **Azure Embedded Speech** running **completely offline** on a local machine using the Speech SDK.

The application performs Speech-to-Text (STT) from the microphone and supports **Phrase List Grammar** to improve recognition accuracy for domain-specific terminology.

---

## Features

- Offline Speech-to-Text (Embedded Speech)
- Continuous microphone recognition
- Partial & Final recognition results
- Phrase List support with adjustable weight (ON/OFF via `.env`)
- Multiple language models with selection (env or interactive)
- Custom Correction post-processing (`corrections.json`)
- Word-level timing & confidence details
- N-best recognition candidates
- Raw JSON result output
- Configurable segmentation silence timeout
- Semantic segmentation toggle

---

## Project Structure

```
EmbeddedSpeechDemo/
├── .env
├── .gitignore
├── Program.cs
├── phrases.txt
├── EmbeddedSpeechDemo.csproj
└── models/
    └── <your embedded speech models>
```

---

## Prerequisites

- .NET SDK
- Azure Speech SDK
- Azure Embedded Speech model (English and/or Japanese)
- Embedded Speech license

> **Note:** Embedded Speech is a Limited Access feature. You must request access
> and obtain the models and license through the process described here:
> [Limited access to Embedded Speech](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/speech-service/embedded-speech/limited-access-embedded-speech).

---

## Install

Create the project (or use this repository) and install the required packages.

```bash
dotnet add package DotNetEnv
dotnet add package Microsoft.CognitiveServices.Speech
dotnet add package Microsoft.CognitiveServices.Speech.Extension.Embedded.SR
dotnet add package Microsoft.CognitiveServices.Speech.Extension.ONNX.Runtime
```

---

## Configure

Create a `.env` file.

```text
EMBEDDED_SPEECH_MODEL_LICENSE=<your license>

SPEECH_MODEL_LOCALE=en-US

USE_PHRASE_LIST=true

PHRASE_LIST_WEIGHT=1.0

USE_CUSTOM_CORRECTION=true

SHOW_WORD_LEVEL_DETAILS=true

SHOW_NBEST=true

SHOW_JSON_RESULT=true

SEGMENTATION_SILENCE_TIMEOUT_MS=650

USE_SEMANTIC_SEGMENTATION=false
```

### Parameters

| Variable | Description |
|-----------|-------------|
| EMBEDDED_SPEECH_MODEL_LICENSE | Embedded Speech license |
| USE_PHRASE_LIST | Enable/disable Phrase List |
| PHRASE_LIST_WEIGHT | Phrase List weight (0.0 - 2.0) |
| USE_CUSTOM_CORRECTION | Enable/disable Custom Correction (`corrections.json`) |
| SHOW_WORD_LEVEL_DETAILS | Print per-word timing and confidence for each result |
| SHOW_NBEST | Print N-best recognition candidates for each result |
| SHOW_JSON_RESULT | Print the raw JSON result for each result |
| SEGMENTATION_SILENCE_TIMEOUT_MS | Silence (ms) after speech before a phrase is finalized. Optional; uses SDK default when unset. |
| USE_SEMANTIC_SEGMENTATION | Split phrases by meaning. When enabled, `SEGMENTATION_SILENCE_TIMEOUT_MS` is ignored. |
| SPEECH_MODEL_LOCALE | Pre-select a model by locale (e.g. `ja-JP`, `en-US`). Optional. |

---

## Speech Model

Copy one or more downloaded Embedded Speech models into the `models` directory.

Example:

```
models/
├── <embedded speech model folder>
└── <embedded speech model folder>
```

The application detects every Embedded Speech model under the `models` directory.

- If `SPEECH_MODEL_LOCALE` is set (e.g. `ja-JP`), the matching model is used automatically.
- If it is not set and multiple models exist, you are prompted to choose one at startup.
- If only one model exists, it is used automatically.

---

## Phrase List

Create `phrases.txt`.

Each line represents one phrase.

Example:

```text
Microsoft
Azure
Visual Studio Code

Copilot
Cognitive Services
Power Platform
Microsoft Entra ID
Semantic Kernel
```

Blank lines and lines beginning with `#` are ignored.

---

## Custom Correction

Custom Correction forces fixes for words that are still misrecognized even with a
Phrase List. It is applied as a post-processing step to the final result.

Enable it via `.env`:

```text
USE_CUSTOM_CORRECTION=true
```

Create `corrections.json`. Each key is the correct spelling, and its value is the
list of misrecognized patterns to replace.

```json
{
  "Copilot": ["co pilot", "co-pilot", "copilots"],
  "Azure": ["asure", "as you're"]
}
```

Patterns are matched case-insensitively. Longer patterns are applied first.

---

## Recognition Details

You can print extra diagnostic information for each final result. These are useful
for debugging and for comparing recognition candidates.

### Word-Level Details

Enable per-word timing and confidence.

```text
SHOW_WORD_LEVEL_DETAILS=true
```

For each recognized phrase, every word is printed with its confidence and its
offset/duration (in milliseconds):

```text
WORD DETAILS:
  Azure   (confidence:0.950, offset:120 ms, duration:480 ms)
  Copilot (confidence:0.980, offset:600 ms, duration:120 ms)
```

### N-best Candidates

Enable alternative recognition hypotheses.

```text
SHOW_NBEST=true
```

The recognizer can return multiple candidates ranked by confidence. The top
candidate is the one used as the final result:

```text
NBEST:
  [0] Deploy to Azure with Copilot (confidence:0.910)
  [1] Deploy to Asure with co pilot (confidence:0.420)
```

### JSON Result

Enable the raw JSON payload returned by the recognizer.

```text
SHOW_JSON_RESULT=true
```

This prints the full detailed result (including N-best, word-level timing, and
confidence) as returned by the Speech SDK, which is convenient for logging or
further processing.

---

## Segmentation

Segmentation controls how the recognizer decides where one phrase ends and the
next begins.

### Silence Timeout

Set how long a pause (in milliseconds) is allowed before the current phrase is
finalized.

```text
SEGMENTATION_SILENCE_TIMEOUT_MS=650
```

- A **smaller** value finalizes phrases faster but may cut off natural pauses.
- A **larger** value waits longer, keeping related words together.
- If unset, the SDK default is used.

### Semantic Segmentation

Split phrases based on meaning rather than silence alone.

```text
USE_SEMANTIC_SEGMENTATION=true
```

When enabled, the recognizer uses a semantic model to determine phrase
boundaries, and `SEGMENTATION_SILENCE_TIMEOUT_MS` is ignored.

---

## Run

```bash
dotnet run
```

Example output:

```text
Azure Embedded Speech STT Demo

Listening...

RECOGNIZING: Deploy to
RECOGNIZING: Deploy to Azure

RECOGNIZED:  Deploy to Azure with Copilot
```

---

# Accuracy Evaluation

This sample makes it easy to compare recognition accuracy.

## Baseline

Disable Phrase List.

```text
USE_PHRASE_LIST=false
```

Run the application and record recognition results.

---

## Phrase List Enabled

Enable Phrase List.

```text
USE_PHRASE_LIST=true
PHRASE_LIST_WEIGHT=1.0
```

Run the same speech again and compare the results.

If necessary, experiment with different weights:

- 1.0 (default)
- 1.5
- 2.0

---

## Notes

Phrase List **does not force recognition**.

Instead, it biases the decoder toward specified words and phrases, which can improve recognition of:

- Product names
- Company names
- Medical terminology
- Proper nouns
- Frequently used commands

Adding too many generic words or using an excessively high weight may reduce overall recognition accuracy.

---

## References

- [Azure AI Speech SDK](https://learn.microsoft.com/azure/ai-services/speech-service/speech-sdk)
- [Embedded Speech (offline STT/TTS)](https://learn.microsoft.com/azure/ai-services/speech-service/embedded-speech)
- [Limited access to Embedded Speech](https://learn.microsoft.com/en-us/azure/foundry/responsible-ai/speech-service/embedded-speech/limited-access-embedded-speech)
- [Improve recognition accuracy with phrase list](https://learn.microsoft.com/azure/ai-services/speech-service/improve-accuracy-phrase-list)
- [How to recognize speech](https://learn.microsoft.com/azure/ai-services/speech-service/how-to-recognize-speech)
- [Get speech recognition results (N-best, word-level, JSON)](https://learn.microsoft.com/azure/ai-services/speech-service/get-speech-recognition-results)
- [How to use semantic segmentation](https://learn.microsoft.com/azure/ai-services/speech-service/how-to-recognize-speech#change-how-silence-is-handled)
- [Language and voice support for Speech](https://learn.microsoft.com/azure/ai-services/speech-service/language-support?tabs=stt)
- [Tuning and Optimization of Speech-to-Text (ISE Dev Blog)](https://devblogs.microsoft.com/ise/azure-speech-to-text-optimization/)