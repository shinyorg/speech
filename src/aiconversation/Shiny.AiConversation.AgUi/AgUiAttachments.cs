using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AGUI.Abstractions;

namespace Shiny.AiConversation.AgUi;

/// <summary>
/// Files sent with an AG-UI user message (<c>content</c> as parts: text, <c>image</c> and <c>document</c>), and how a
/// session takes them: an image, or a binary document such as a PDF, is attached to the input
/// (<see cref="AiInput.WithImage"/>, stored as an <see cref="ImagePart"/> and given to the model as data); a text document
/// (plain text, Markdown, code, JSON, CSV) goes to the model as its text, in a model-only part, so a person sees only its
/// name. Only <c>data</c> sources are read: a URL or a file id is the front end's to fetch first.
/// </summary>
public static class AgUiAttachments
{
    /// <summary>The metadata key a part's file name is kept under, as front ends send it.</summary>
    public const string FileNameKey = "filename";

    /// <summary>The most characters of a text document given to the model; the rest is cut, and the model told so.</summary>
    public const int MaxTextLength = 200_000;

    /// <summary>An image part for a user message: the bytes as base64, with its file name in the metadata.</summary>
    public static AGUIImageInputContent Image(ReadOnlyMemory<byte> data, string mediaType, string? fileName = null) => new()
    {
        Source = new AGUIInputContentDataSource { Value = Convert.ToBase64String(data.Span), MimeType = mediaType },
        Metadata = Name(fileName)
    };

    /// <summary>A document part for a user message (a PDF, a text file), with its file name in the metadata.</summary>
    public static AGUIDocumentInputContent Document(ReadOnlyMemory<byte> data, string mediaType, string? fileName = null) => new()
    {
        Source = new AGUIInputContentDataSource { Value = Convert.ToBase64String(data.Span), MimeType = mediaType },
        Metadata = Name(fileName)
    };

    /// <summary>A part's file name from its metadata, or null.</summary>
    public static string? FileNameOf(AGUIInputContent part)
    {
        var metadata = part switch
        {
            AGUIMediaInputContent media => media.Metadata,
            AGUITextInputContent text => text.Metadata,
            _ => null
        };
        return metadata is { ValueKind: JsonValueKind.Object } m
            && m.TryGetProperty(FileNameKey, out var name)
            && name.ValueKind == JsonValueKind.String
            ? name.GetString()
            : null;
    }

    /// <summary>A part's bytes and media type, when its source is inline data; null for a URL or a file id.</summary>
    public static (byte[] Data, string MediaType)? DataOf(AGUIInputContent part)
    {
        if (part is not AGUIMediaInputContent { Source: AGUIInputContentDataSource source } || source.Value.Length == 0)
            return null;
        try
        {
            return (Convert.FromBase64String(source.Value), source.MimeType);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether a media type is text the model reads as text: <c>text/*</c>, and JSON, XML, YAML, TOML, JavaScript,
    /// shell scripts and the like sent as <c>application/*</c>.
    /// </summary>
    public static bool IsText(string mediaType)
    {
        var type = mediaType.Split(';')[0].Trim().ToLowerInvariant();
        return type.StartsWith("text/", StringComparison.Ordinal)
            || type.EndsWith("+json", StringComparison.Ordinal)
            || type.EndsWith("+xml", StringComparison.Ordinal)
            || type is "application/json" or "application/xml" or "application/yaml" or "application/x-yaml" or "application/toml"
                or "application/javascript" or "application/x-javascript" or "application/typescript" or "application/x-sh"
                or "application/sql" or "application/x-ndjson" or "application/csv";
    }

    /// <summary>
    /// A text document as the model is given it: its contents between <c>&lt;file&gt;</c> tags carrying its name and
    /// type, cut at <see cref="MaxTextLength"/> characters with a note saying so.
    /// </summary>
    public static string TextForModel(byte[] data, string mediaType, string? fileName)
    {
        var text = Encoding.UTF8.GetString(data);
        var cut = text.Length > MaxTextLength;
        if (cut)
            text = text[..MaxTextLength];
        var name = String.IsNullOrWhiteSpace(fileName) ? "attachment" : fileName.Replace("\"", "'");
        var note = cut ? $"\n[cut: only the first {MaxTextLength} characters of the file are shown]" : "";
        return $"<file name=\"{name}\" type=\"{mediaType}\">\n{text}{note}\n</file>";
    }

    /// <summary>
    /// The user message's content as session input: its text displayed, each file taken as the class remarks say. Null
    /// when it holds nothing (no text, no file that could be read).
    /// </summary>
    internal static AiInput? ToInput(AGUIContent content)
    {
        if (content.IsText)
            return content.ToString() is { Length: > 0 } plain ? AiInput.Text(plain) : null;

        var parts = new List<MessagePart>();
        var images = new List<AiImage>();
        var text = String.Join("\n\n", content.OfType<AGUITextInputContent>().Select(t => t.Text).Where(t => t.Length > 0));
        if (text.Length > 0)
            parts.Add(new TextPart(text, Audience.Displayed));

        foreach (var media in content.OfType<AGUIMediaInputContent>())
        {
            if (DataOf(media) is not { } file)
                continue;
            var name = FileNameOf(media);
            if (media is AGUIDocumentInputContent && IsText(file.MediaType))
                parts.Add(new TextPart(TextForModel(file.Data, file.MediaType, name), Audience.ModelOnly));
            else
                images.Add(new AiImage(file.Data, file.MediaType, name));
        }

        if (parts.Count == 0 && images.Count == 0)
            return null;
        return new AiInput(parts, MessageSource.Typed) { Images = images };
    }

    static JsonElement? Name(string? fileName) => String.IsNullOrWhiteSpace(fileName)
        ? null
        : JsonElement.Parse(new JsonObject { [FileNameKey] = fileName }.ToJsonString());
}
