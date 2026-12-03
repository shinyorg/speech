namespace Shiny.Speech.Whisper;

/// <summary>Progress of a model download.</summary>
/// <param name="BytesDownloaded">Bytes written so far.</param>
/// <param name="TotalBytes">Total size, from the server's <c>Content-Length</c> or the catalog; <c>null</c> when unknown.</param>
public readonly record struct WhisperDownloadProgress(long BytesDownloaded, long? TotalBytes)
{
    /// <summary>0–1 completion, or <c>null</c> when the total size is unknown.</summary>
    public double? Fraction => this.TotalBytes is > 0
        ? Math.Min(1d, (double)this.BytesDownloaded / this.TotalBytes.Value)
        : null;
}
