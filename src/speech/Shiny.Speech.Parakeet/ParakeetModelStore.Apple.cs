using Foundation;
using Microsoft.Extensions.Logging;

namespace Shiny.Speech.Parakeet;

public partial class ParakeetModelStore
{
    // Hundreds of megabytes that can be downloaded again: Apple asks apps not to back them up, and App Review checks.
    partial void OnDownloaded(string directory)
    {
        using var url = NSUrl.FromFilename(directory);
        if (!url.SetResource(NSUrl.IsExcludedFromBackupKey, NSNumber.FromBoolean(true), out var error))
            this.logger.LogWarning("Couldn't keep {Directory} out of iCloud backup: {Error}", directory, error?.LocalizedDescription);
    }
}
