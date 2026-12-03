using System.Globalization;
using Whisper.net.Ggml;

namespace Shiny.Speech.Whisper;

/// <summary>
/// One downloadable ggml Whisper model, as listed by <see cref="WhisperModels.All"/> — everything an
/// app needs to show a model picker, download the file with its own downloader, and validate it.
/// </summary>
/// <param name="Type">The Whisper model.</param>
/// <param name="Quantization">The quantization of the file (<see cref="QuantizationType.NoQuantization"/> for the full-precision model).</param>
/// <param name="DisplayName">A short human name, e.g. <c>"Base (English)"</c>.</param>
/// <param name="FileName">The cache file name, e.g. <c>ggml-base.en.bin</c> or <c>ggml-base.en-q5_1.bin</c>.</param>
/// <param name="DownloadUri">Direct download URL of the ggml file (a Hugging Face <c>resolve</c> URL that redirects to a CDN).</param>
/// <param name="SizeBytes">Exact size of the file in bytes — use it for progress and to validate a finished download.</param>
/// <param name="Sha256">Lower-case hex SHA-256 of the file, as published by Hugging Face for the file at <see cref="DownloadUri"/>.</param>
/// <param name="IsEnglishOnly">English-only (<c>.en</c>) model. More accurate than the multilingual model of the same size, but cannot transcribe or translate other languages.</param>
/// <param name="Speed">Relative speed, 1 (slowest) to 5 (fastest).</param>
/// <param name="Accuracy">Relative accuracy, 1 (lowest) to 5 (highest).</param>
/// <param name="GoodFor">One line on where the model fits.</param>
public sealed record WhisperModelInfo(
    GgmlType Type,
    QuantizationType Quantization,
    string DisplayName,
    string FileName,
    Uri DownloadUri,
    long SizeBytes,
    string Sha256,
    bool IsEnglishOnly,
    int Speed,
    int Accuracy,
    string GoodFor
)
{
    /// <summary>True when the file is a quantized (smaller, faster, slightly less accurate) build.</summary>
    public bool IsQuantized => this.Quantization != QuantizationType.NoQuantization;

    /// <summary>The download size formatted for a UI, e.g. <c>"148 MB"</c> or <c>"1.5 GB"</c> (decimal units).</summary>
    public string SizeDisplay => FormatSize(this.SizeBytes);

    internal static string FormatSize(long bytes) => bytes >= 1_000_000_000
        ? String.Create(CultureInfo.InvariantCulture, $"{bytes / 1_000_000_000d:0.0} GB")
        : String.Create(CultureInfo.InvariantCulture, $"{Math.Round(bytes / 1_000_000d):0} MB");
}
