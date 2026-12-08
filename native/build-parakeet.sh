#!/usr/bin/env bash
# Builds ShinyParakeetNative.xcframework (FluidAudio's Core ML Parakeet behind a C API) for iOS, the iOS simulator and
# Mac Catalyst, zipped (symlinks kept) into src/speech/Shiny.Speech.Parakeet/native/ShinyParakeetNative.xcframework.zip,
# where the library's -ios and -maccatalyst builds pick it up. Zipped so it survives CI artifacts and Windows checkouts:
# the Mac Catalyst slice is a versioned framework full of symlinks. Needs macOS with Xcode 26 or later (Swift 6.2, for
# package traits). CI runs it in the build workflow's native job.
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
package="$here/ShinyParakeetNative"
out="$here/../src/speech/Shiny.Speech.Parakeet/native"
work="${PARAKEET_NATIVE_WORK:-$here/.build-parakeet}"
name="ShinyParakeetNative"

rm -rf "$work/products" "$work/$name.xcframework" "$out/$name.xcframework.zip"
mkdir -p "$work/products" "$out"

build() {
    local slice="$1" destination="$2"
    echo "==> $slice ($destination)"
    (cd "$package" && xcodebuild build \
        -scheme "$name" \
        -destination "$destination" \
        -configuration Release \
        -derivedDataPath "$work/dd-$slice" \
        CODE_SIGNING_ALLOWED=NO \
        ONLY_ACTIVE_ARCH=NO \
        DEBUG_INFORMATION_FORMAT=dwarf \
        PRODUCT_BUNDLE_IDENTIFIER=net.shinylib.ShinyParakeetNative \
        -quiet)
    local framework
    framework="$(find "$work/dd-$slice/Build/Products" -type d -name "$name.framework" -path '*PackageFrameworks*' | head -1)"
    if [ -z "$framework" ]; then
        echo "No $name.framework built for $slice" >&2
        exit 1
    fi
    rm -rf "$work/products/$slice"
    mkdir -p "$work/products/$slice"
    cp -R "$framework" "$work/products/$slice/"
    # Local symbols only: the C entry points stay exported.
    local binary
    binary="$(find "$work/products/$slice/$name.framework" -type f -name "$name" -perm +111 | head -1)"
    strip -x "$binary"
    echo "    $(lipo -archs "$binary"): $(du -h "$binary" | cut -f1)"
}

build ios "generic/platform=iOS"
build ios-simulator "generic/platform=iOS Simulator"
build maccatalyst "generic/platform=macOS,variant=Mac Catalyst"

xcodebuild -create-xcframework \
    -framework "$work/products/ios/$name.framework" \
    -framework "$work/products/ios-simulator/$name.framework" \
    -framework "$work/products/maccatalyst/$name.framework" \
    -output "$work/$name.xcframework"

(cd "$work" && zip -qry "$out/$name.xcframework.zip" "$name.xcframework")
echo "==> $out/$name.xcframework.zip ($(du -h "$out/$name.xcframework.zip" | cut -f1))"
