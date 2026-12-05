namespace Shiny.Speech.Parakeet;

/// <summary>Progress of a model download, across all of its files.</summary>
/// <param name="BytesDownloaded">Bytes of the whole model on disk so far (files already there count).</param>
/// <param name="TotalBytes">The whole model's size.</param>
/// <param name="File">The file being downloaded now.</param>
public readonly record struct ParakeetDownloadProgress(long BytesDownloaded, long TotalBytes, string File)
{
    /// <summary>0 to 1.</summary>
    public double Fraction => this.TotalBytes > 0 ? Math.Min(1d, (double)this.BytesDownloaded / this.TotalBytes) : 0;
}

/// <summary>What is on disk for a model.</summary>
public enum ParakeetModelState
{
    /// <summary>None of its files.</summary>
    Missing,

    /// <summary>Some of its files, or a file of the wrong size: a download that didn't finish.</summary>
    Partial,

    /// <summary>Every file, each the size the catalog says: it can be loaded.</summary>
    Ready
}
