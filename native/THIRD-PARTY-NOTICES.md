# Third-party notices

The iOS and Mac Catalyst builds of Shiny.Speech.Parakeet include `ShinyParakeetNative.framework`, which statically links:

## FluidAudio 0.18.6

https://github.com/FluidInference/FluidAudio — Apache License 2.0

Copyright FluidInference. Licensed under the Apache License, Version 2.0 (the "License"); you may not use this file
except in compliance with the License. You may obtain a copy of the License at
http://www.apache.org/licenses/LICENSE-2.0. Unless required by applicable law or agreed to in writing, software
distributed under the License is distributed on an "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either
express or implied. See the License for the specific language governing permissions and limitations under the License.

## fastcluster (linked by FluidAudio)

https://github.com/fastcluster/fastcluster — BSD 2-Clause License. © 2011 Daniel Müllner; changes from 1.1.24 on
© Google Inc. All rights reserved. The full licence text is in FluidAudio's repository at
`ThirdPartyLicenses/fastcluster-LICENSE.md`.

## Models

The Parakeet models are downloaded at runtime, not packaged. All are CC-BY-4.0 (credit NVIDIA and, where it applies,
the re-trainer): NVIDIA's Parakeet TDT v2 and v3, Parakeet Ultra and Redux (moondream) and Phonon-2 (Fermion Research),
converted to Core ML by FluidInference.
