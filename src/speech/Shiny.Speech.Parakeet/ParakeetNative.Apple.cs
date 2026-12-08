using System.Runtime.InteropServices;
using System.Text;

namespace Shiny.Speech.Parakeet;

/// <summary>
/// The C API of ShinyParakeetNative.framework (native/ShinyParakeetNative): FluidAudio's Core ML Parakeet. Every call
/// returns at once and answers through a callback on a background thread, which completes a task here.
/// </summary>
static unsafe class ParakeetNative
{
    // The framework is linked into the app (NativeReference), so its symbols are found in the process.
    const string Library = "__Internal";

    [DllImport(Library, EntryPoint = "shiny_parakeet_load")]
    static extern void Load(byte* directory, int modelId, nint context, delegate* unmanaged<nint, nint, byte*, void> callback);

    [DllImport(Library, EntryPoint = "shiny_parakeet_transcribe")]
    static extern void Transcribe(nint model, float* samples, int count, nint context, delegate* unmanaged<nint, byte*, byte*, void> callback);

    [DllImport(Library, EntryPoint = "shiny_parakeet_release")]
    public static extern void Release(nint model);

    /// <summary>Loads a model from a folder holding all of its files. The returned handle is released with <see cref="Release"/>.</summary>
    public static Task<nint> LoadAsync(string directory, int modelId)
    {
        var completion = new TaskCompletionSource<nint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var context = GCHandle.Alloc(completion);
        var path = Encoding.UTF8.GetBytes(directory + '\0');
        fixed (byte* p = path)
        {
            Load(p, modelId, GCHandle.ToIntPtr(context), &OnLoaded);
        }
        return completion.Task;
    }

    /// <summary>Transcribes 16 kHz mono samples. The native side copies them before this returns.</summary>
    public static Task<string> TranscribeAsync(nint model, float[] samples)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var context = GCHandle.Alloc(completion);
        fixed (float* p = samples)
        {
            Transcribe(model, p, samples.Length, GCHandle.ToIntPtr(context), &OnTranscribed);
        }
        return completion.Task;
    }

    [UnmanagedCallersOnly]
    static void OnLoaded(nint context, nint model, byte* error)
    {
        var handle = GCHandle.FromIntPtr(context);
        var completion = (TaskCompletionSource<nint>)handle.Target!;
        handle.Free();
        if (model != 0)
            completion.TrySetResult(model);
        else
            completion.TrySetException(new InvalidOperationException($"Parakeet (Core ML) didn't load: {Text(error)}"));
    }

    [UnmanagedCallersOnly]
    static void OnTranscribed(nint context, byte* text, byte* error)
    {
        var handle = GCHandle.FromIntPtr(context);
        var completion = (TaskCompletionSource<string>)handle.Target!;
        handle.Free();
        if (text != null)
            completion.TrySetResult(Text(text));
        else
            completion.TrySetException(new InvalidOperationException($"Parakeet (Core ML) transcription failed: {Text(error)}"));
    }

    static string Text(byte* utf8) => utf8 == null ? "" : Marshal.PtrToStringUTF8((nint)utf8) ?? "";
}
