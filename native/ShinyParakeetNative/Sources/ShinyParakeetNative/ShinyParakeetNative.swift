import CoreML
import Foundation
import FluidAudio

// C API for Shiny.Speech.Parakeet (see ParakeetNative.Apple.cs). Every call returns at once and reports through a
// callback on a background thread; strings handed to a callback are only valid during it.

/// (context, handle, error): handle is null and error set when the model didn't load.
public typealias ShinyParakeetLoadCallback = @convention(c) (UnsafeMutableRawPointer?, UnsafeMutableRawPointer?, UnsafePointer<CChar>?) -> Void

/// (context, text, error): text is null and error set when transcription failed.
public typealias ShinyParakeetTextCallback = @convention(c) (UnsafeMutableRawPointer?, UnsafePointer<CChar>?, UnsafePointer<CChar>?) -> Void

/// The caller's context and C callback, carried into a Task. The caller keeps the context alive until the callback
/// runs, and a C function pointer has no state of its own, so both are safe to send.
struct Reply<Callback>: @unchecked Sendable {
    let context: UnsafeMutableRawPointer?
    let callback: Callback
}

/// A retained handle carried into a Task (released when the Task ends).
struct OwnedHandle: @unchecked Sendable {
    let handle: Unmanaged<ParakeetHandle>
}

final class ParakeetHandle: Sendable {
    let manager: AsrManager

    init(manager: AsrManager) {
        self.manager = manager
    }
}

/// The catalog's model ids, in step with ParakeetNativeModel in the .NET library.
func modelVersion(_ id: Int32) -> AsrModelVersion? {
    switch id {
    case 0: return .v3
    case 1: return .v2
    case 2: return .ultra
    case 3: return .redux
    case 4: return .phonon2
    default: return nil
    }
}

func describe(_ error: Error) -> String {
    let text = String(describing: error)
    return text.isEmpty ? error.localizedDescription : text
}

/// Loads a model from a folder that already holds its files (the .NET side downloads them). Never downloads.
@_cdecl("shiny_parakeet_load")
public func shiny_parakeet_load(
    _ directory: UnsafePointer<CChar>,
    _ modelId: Int32,
    _ context: UnsafeMutableRawPointer?,
    _ callback: ShinyParakeetLoadCallback
) {
    let path = String(cString: directory)
    let reply = Reply(context: context, callback: callback)
    guard let version = modelVersion(modelId) else {
        "Unknown Parakeet model id \(modelId)".withCString { callback(context, nil, $0) }
        return
    }
    Task.detached(priority: .userInitiated) {
        do {
            let url = URL(fileURLWithPath: path, isDirectory: true)
            let models = try AsrModels.loadLocal(from: url, version: version)
            let manager = AsrManager(config: .default)
            try await manager.loadModels(models)
            let handle = Unmanaged.passRetained(ParakeetHandle(manager: manager)).toOpaque()
            reply.callback(reply.context, handle, nil)
        } catch {
            describe(error).withCString { reply.callback(reply.context, nil, $0) }
        }
    }
}

/// Transcribes 16 kHz mono float samples in [-1, 1]. The samples are copied before this returns.
@_cdecl("shiny_parakeet_transcribe")
public func shiny_parakeet_transcribe(
    _ handle: UnsafeMutableRawPointer,
    _ samples: UnsafePointer<Float>,
    _ count: Int32,
    _ context: UnsafeMutableRawPointer?,
    _ callback: ShinyParakeetTextCallback
) {
    let owner = Unmanaged<ParakeetHandle>.fromOpaque(handle).retain()
    let audio = Array(UnsafeBufferPointer(start: samples, count: Int(count)))
    let reply = Reply(context: context, callback: callback)
    let model = OwnedHandle(handle: owner)
    Task.detached(priority: .userInitiated) {
        defer { model.handle.release() }
        do {
            var state = TdtDecoderState.make()
            let result = try await model.handle.takeUnretainedValue().manager.transcribe(audio, decoderState: &state)
            result.text.withCString { reply.callback(reply.context, $0, nil) }
        } catch {
            describe(error).withCString { reply.callback(reply.context, nil, $0) }
        }
    }
}

/// Lets a loaded model go. A transcription still under way keeps it until that finishes.
@_cdecl("shiny_parakeet_release")
public func shiny_parakeet_release(_ handle: UnsafeMutableRawPointer) {
    Unmanaged<ParakeetHandle>.fromOpaque(handle).release()
}
