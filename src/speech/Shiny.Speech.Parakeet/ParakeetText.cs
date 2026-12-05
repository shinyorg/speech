namespace Shiny.Speech.Parakeet;

/// <summary>Tidies what the model returns: trimmed, with runs of spaces made one.</summary>
static class ParakeetText
{
    public static string Clean(string? text)
        => String.IsNullOrWhiteSpace(text) ? "" : String.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
