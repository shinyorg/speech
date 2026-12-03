namespace Shiny.Speech.Whisper;

/// <summary>
/// The broad class of hardware a model is chosen for — see
/// <see cref="WhisperModels.GetRecommended(WhisperDeviceClass)"/>.
/// </summary>
public enum WhisperDeviceClass
{
    /// <summary>A Mac, Windows or Linux desktop or laptop.</summary>
    Desktop,

    /// <summary>A phone or tablet (iOS, Android).</summary>
    Mobile,

    /// <summary>A small ARM board such as a Raspberry Pi.</summary>
    SingleBoardComputer
}
