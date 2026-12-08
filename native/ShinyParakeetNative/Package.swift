// swift-tools-version: 6.2
// The Core ML side of Shiny.Speech.Parakeet on iOS and Mac Catalyst: FluidAudio's Parakeet speech-to-text behind a
// small C API that the .NET library calls. Built into ShinyParakeetNative.xcframework by native/build-parakeet.sh.
import PackageDescription

let package = Package(
    name: "ShinyParakeetNative",
    platforms: [.iOS(.v17), .macCatalyst(.v17), .macOS(.v14)],
    products: [
        .library(name: "ShinyParakeetNative", type: .dynamic, targets: ["ShinyParakeetNative"])
    ],
    dependencies: [
        // Pinned: FluidAudio is pre-1.0 and its API moves between releases. Traits off = speech-to-text only,
        // leaving out TTS, diarization and the Rust text normalizer (about 3 MB instead of 17 MB per architecture).
        .package(url: "https://github.com/FluidInference/FluidAudio.git", exact: "0.18.6", traits: [])
    ],
    targets: [
        .target(
            name: "ShinyParakeetNative",
            dependencies: [.product(name: "FluidAudio", package: "FluidAudio")]
        )
    ]
)
