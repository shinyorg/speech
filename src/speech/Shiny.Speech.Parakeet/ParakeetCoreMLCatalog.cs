// Generated from the pinned Hugging Face revisions below (file list, exact sizes and SHA-256). To move a model to a newer
// revision, regenerate this file rather than editing it, and check FluidAudio still loads that revision.
namespace Shiny.Speech.Parakeet;

/// <summary>
/// The Core ML builds of Parakeet that run on iOS and Mac Catalyst (through FluidAudio, on the Neural Engine). Each is a
/// folder of compiled Core ML bundles (<c>*.mlmodelc</c>) plus <c>parakeet_vocab.json</c>, downloaded file by file.
/// </summary>
static class ParakeetCoreMLCatalog
{
    const string License = "CC-BY-4.0";

    /// <summary>Parakeet TDT 0.6B v3 for Core ML: 25 European languages, about 480 MB.</summary>
    public static readonly ParakeetModelInfo TdtV3 = new(
        ParakeetModel.TdtV3,
        "Parakeet v3 (25 languages)",
        "parakeet-tdt-0.6b-v3-coreml",
        new Uri("https://huggingface.co/FluidInference/parakeet-tdt-0.6b-v3-coreml/resolve/7dd20fe6b1797d35f5e3307e8b1732d9a178edfe/"),
        [
            new("Decoder.mlmodelc/analytics/coremldata.bin", 243, "4238c4e81ecd0dc94bd7dfbb60f7e2cc824107c1ffe0387b8607b72833dba350"),
            new("Decoder.mlmodelc/coremldata.bin", 554, "18647af085d87bd8f3121c8a9b4d4564c1ede038dab63d295b4e745cf2d7fb99"),
            new("Decoder.mlmodelc/metadata.json", 3_427, "a39e93cd8371b8ded92635c7804fcd0590f0d1dd9415c6d19a0484be073077d9"),
            new("Decoder.mlmodelc/model.mil", 13_110, "ef2a0a281695398a62fde86ac269c68f73d5b578d7ed3b31f2ba91a2d1ea1f35"),
            new("Decoder.mlmodelc/weights/weight.bin", 23_604_992, "48adf0f0d47c406c8253d4f7fef967436a39da14f5a65e66d5a4b407be355d41"),
            new("Encoder.mlmodelc/analytics/coremldata.bin", 243, "42e638870d73f26b332918a3496ce36793fbb413a81cbd3d16ba01328637a105"),
            new("Encoder.mlmodelc/coremldata.bin", 485, "d48034a167a82e88fc3df64f60af963ab3983538271175b8319e7d5720a0fb86"),
            new("Encoder.mlmodelc/metadata.json", 2_921, "da24da9cca943fb29d7fa8e376d57fca7cb3aa08ca51b956b0b0e56813f087e9"),
            new("Encoder.mlmodelc/model.mil", 959_769, "ed7b19156ca29fa7dfd6891deb9fda4b0e8893f68597c985d135736546a43808"),
            new("Encoder.mlmodelc/weights/weight.bin", 445_187_200, "e2020f323703477a5b21d7c2d282c403e371afb5962e79877e3033e73ba6f421"),
            new("JointDecisionv3.mlmodelc/analytics/coremldata.bin", 243, "26def4bf73dd56d29dee21c8ef97cb8969e62f6120ed1adc91e46828e2737b6c"),
            new("JointDecisionv3.mlmodelc/coremldata.bin", 521, "f5fc08b741400f0088492c9e839418b1e18522f19cba28d361dd030c5f398342"),
            new("JointDecisionv3.mlmodelc/metadata.json", 3_453, "d9307211b9a37e0f0ac260c7660b1571a3de25841035cfdf9b58fd40425f890f"),
            new("JointDecisionv3.mlmodelc/model.mil", 11_775, "be60732943389a047175111a83f8839f3eb39d4803adafa828a0871b2f39818d"),
            new("JointDecisionv3.mlmodelc/weights/weight.bin", 12_642_764, "4e0e63d840032f7f07ddb1d64446051166281e5491bf22da8a945c41f6eedb3e"),
            new("parakeet_vocab.json", 151_122, "7ec60e05f1b24480736ec0eed40900f4626bce1fa9a60fd700ec7e2a59198735"),
            new("Preprocessor.mlmodelc/analytics/coremldata.bin", 243, "c9beeb989c8d66f8be11df59bc6df277ec76cee404f6865b46243835ef562f6d"),
            new("Preprocessor.mlmodelc/coremldata.bin", 486, "dbde3f2300842c1fd51ef3ff948a0bcffe65ffd2dca10707f2509f32c1d65b1d"),
            new("Preprocessor.mlmodelc/metadata.json", 2_841, "2a98699e22d279dd37fa1d238aeb1c6db1df0d6fad687775324157689d8f3acf"),
            new("Preprocessor.mlmodelc/model.mil", 28_181, "4b8518a956450fec57f06c2a21bdffc26973f7f1fa6842fb38fe917f896b6b93"),
            new("Preprocessor.mlmodelc/weights/weight.bin", 491_072, "129b76e3aeafa8afa3ea76d995b964b145fe83700d579f6ff42c4c38fa0968ea")
        ],
        ["bg", "hr", "cs", "da", "nl", "en", "et", "fi", "fr", "de", "el", "hu", "it", "lv", "lt", "mt", "pl", "pt", "ro", "sk", "sl", "es", "sv", "ru", "uk"],
        License
    )
    {
        Runtime = ParakeetRuntime.CoreML,
        MinimumIosVersion = 17,
        NativeId = 0
    };

    /// <summary>Parakeet TDT 0.6B v2 for Core ML: English only, about 465 MB.</summary>
    public static readonly ParakeetModelInfo TdtV2English = new(
        ParakeetModel.TdtV2English,
        "Parakeet v2 (English)",
        "parakeet-tdt-0.6b-v2-coreml",
        new Uri("https://huggingface.co/FluidInference/parakeet-tdt-0.6b-v2-coreml/resolve/ee09c569f73759e6d44c9bd16766f477b2b36d39/"),
        [
            new("Decoder.mlmodelc/analytics/coremldata.bin", 243, "46de1a6fe2e49d19a2125bc91acf020df7f2aea84ba821532aade8427a440b05"),
            new("Decoder.mlmodelc/coremldata.bin", 554, "d200ca07694a347f6d02a3886a062ae839831e094e443222f2e48a14945966a8"),
            new("Decoder.mlmodelc/metadata.json", 3_427, "90a279b822496316458febc0ce761ab05954fadd9d66aa97bea077a35fc8f2b2"),
            new("Decoder.mlmodelc/model.mil", 13_106, "7b95a5a6b672c652000348a67b6d4d92bb8e176b978c6666fe73c28a4d7ec579"),
            new("Decoder.mlmodelc/weights/weight.bin", 14_429_952, "27d26890221d82322c1092fd99d7b40578e435d5cf4b83c887c42603caf97aba"),
            new("Encoder.mlmodelc/analytics/coremldata.bin", 243, "42e638870d73f26b332918a3496ce36793fbb413a81cbd3d16ba01328637a105"),
            new("Encoder.mlmodelc/coremldata.bin", 485, "4def7aa848599ad0e17a8b9a982edcdbf33cf92e1f4b798de32e2ca0bc74b030"),
            new("Encoder.mlmodelc/metadata.json", 2_926, "58222fbc48c13c49d9715567803cd50cb9c23e4360462e0f8ffcea59a2c73c63"),
            new("Encoder.mlmodelc/model.mil", 959_769, "ed7b19156ca29fa7dfd6891deb9fda4b0e8893f68597c985d135736546a43808"),
            new("Encoder.mlmodelc/weights/weight.bin", 445_187_200, "4adc7ad44f9d05e1bffeb2b06d3bb02861a5c7602dff63a6b494aed3bf8a6c3e"),
            new("JointDecision.mlmodelc/analytics/coremldata.bin", 243, "f1183ba213bb94a918c8d2cad19ab045320618f97f6ca662245b3936d7b090f7"),
            new("JointDecision.mlmodelc/coremldata.bin", 534, "e2c6752f1c8cf2d3f6f26ec93195c9bfa759ad59edf9f806696a138154f96f11"),
            new("JointDecision.mlmodelc/metadata.json", 2_936, "ba8d309417b9acd4a175fdb15687de6a941db2f5b06666a60e7cf3cc8e2d3c3c"),
            new("JointDecision.mlmodelc/model.mil", 9_722, "93bf82042235127cb81ab537dcae47a1c2e7e242ce4ffdaf772981b45eedc4f0"),
            new("JointDecision.mlmodelc/weights/weight.bin", 3_453_388, "ca22a65903a05e64137677da608077578a8606090a598abf4875fa6199aaa19d"),
            new("parakeet_vocab.json", 18_762, "57019fe3c745772ca83a1b048a4bb951cd51329504ea33d4d83316b96e279a97"),
            new("Preprocessor.mlmodelc/analytics/coremldata.bin", 243, "03ab3c1327a054c54c07a40325db967ec574f2c91dcc8192bfa44aa561bcf2d8"),
            new("Preprocessor.mlmodelc/coremldata.bin", 494, "d88ea1fc349459c9e100d6a96688c5b29a1f0d865f544be103001724b986b6d6"),
            new("Preprocessor.mlmodelc/metadata.json", 2_974, "fb16c581ff5e1b962e7cb2181ed892cd32f9f84c12b6e80ff3e089f28e35bcbb"),
            new("Preprocessor.mlmodelc/model.mil", 27_166, "3e06d16fd061294c8a75be68c43a3b1ed1f593d4a9c35249e9cdbccadc59721e"),
            new("Preprocessor.mlmodelc/weights/weight.bin", 298_880, "a5f7df6c7f47147ae9486fe18cc7792f9a44d093ec3c6a11e91ef2dc363c48dc")
        ],
        ["en"],
        License
    )
    {
        Runtime = ParakeetRuntime.CoreML,
        MinimumIosVersion = 17,
        NativeId = 1
    };

    /// <summary>Parakeet Ultra: moondream's post-training of v3, more accurate than v3 in every language at the same speed. 25 languages, about 630 MB.</summary>
    public static readonly ParakeetModelInfo Ultra = new(
        ParakeetModel.Ultra,
        "Parakeet Ultra (25 languages)",
        "parakeet-ultra-coreml",
        new Uri("https://huggingface.co/FluidInference/parakeet-ultra-coreml/resolve/95eaa59a39d4394f047a4dc5cce480388a60d1b6/"),
        [
            new("Decoder.mlmodelc/analytics/coremldata.bin", 243, "fe92b6cfaa012abd5248c0bc877832f19807015abffc60d87b8ccc8ccb48b3b5"),
            new("Decoder.mlmodelc/coremldata.bin", 560, "3b06e66768f0df7e21795f50e2b29300e33eeb1a2579dc42c695279c2d308497"),
            new("Decoder.mlmodelc/model.mil", 13_110, "956f600207f88396017ca5c96cfa3acd5bfee60835a5b44b762e033a8fb28955"),
            new("Decoder.mlmodelc/weights/weight.bin", 23_604_992, "02a0d219f281b9665bc10c8768649403b2eebbbf4b44c627041d948e0de11bb4"),
            new("Encoder.mlmodelc/analytics/coremldata.bin", 243, "d87101d824d6723cf95304da33755c3c60e762663b9ef2b0c4bd0aa166a09a0d"),
            new("Encoder.mlmodelc/coremldata.bin", 514, "397a84a4062f563cbc5f56077c674f09a61d85be5090f61d2f1932afb92ac0fe"),
            new("Encoder.mlmodelc/model.mil", 1_002_653, "f5d601568a4171d99a314c0fe3f6bc67715da2623732a3fb566e050ea83e5848"),
            new("Encoder.mlmodelc/weights/weight.bin", 594_211_328, "315ba01f33cadbf601d43ac7f5c86208b7aa75fdaa34705c9869d5abe3521c9b"),
            new("JointDecisionv3.mlmodelc/analytics/coremldata.bin", 243, "68d38ca646aebafa7a9329e2efda50f5767c49e89fdb5f77f212072bb66f97c4"),
            new("JointDecisionv3.mlmodelc/coremldata.bin", 592, "5e3af5a4ce686f6c237cadbd9284e10d333bc0e1546633cd0e430e6194044bc4"),
            new("JointDecisionv3.mlmodelc/model.mil", 11_777, "791b3c3cf3eb2079c84623fc880f6bba008d1366e5f8b03e9a8ed8bd4d7194a0"),
            new("JointDecisionv3.mlmodelc/weights/weight.bin", 12_642_764, "3f310b85b82341c53ec383025ab094a4e462ee1c592e1ad7c6bfe39cff66ca25"),
            new("parakeet_vocab.json", 151_122, "7ec60e05f1b24480736ec0eed40900f4626bce1fa9a60fd700ec7e2a59198735"),
            new("Preprocessor.mlmodelc/analytics/coremldata.bin", 243, "c9beeb989c8d66f8be11df59bc6df277ec76cee404f6865b46243835ef562f6d"),
            new("Preprocessor.mlmodelc/coremldata.bin", 486, "dbde3f2300842c1fd51ef3ff948a0bcffe65ffd2dca10707f2509f32c1d65b1d"),
            new("Preprocessor.mlmodelc/metadata.json", 2_841, "2a98699e22d279dd37fa1d238aeb1c6db1df0d6fad687775324157689d8f3acf"),
            new("Preprocessor.mlmodelc/model.mil", 28_181, "4b8518a956450fec57f06c2a21bdffc26973f7f1fa6842fb38fe917f896b6b93"),
            new("Preprocessor.mlmodelc/weights/weight.bin", 491_072, "129b76e3aeafa8afa3ea76d995b964b145fe83700d579f6ff42c4c38fa0968ea")
        ],
        ["bg", "hr", "cs", "da", "nl", "en", "et", "fi", "fr", "de", "el", "hu", "it", "lv", "lt", "mt", "pl", "pt", "ro", "sk", "sl", "es", "sv", "ru", "uk"],
        License
    )
    {
        Runtime = ParakeetRuntime.CoreML,
        MinimumIosVersion = 17,
        NativeId = 2
    };

    /// <summary>Parakeet Redux: moondream's 2-bit re-training of v3, the smallest download. 25 languages, about 220 MB; iOS 18 or later, and its first load compiles for several minutes.</summary>
    public static readonly ParakeetModelInfo Redux = new(
        ParakeetModel.Redux,
        "Parakeet Redux (25 languages, small)",
        "parakeet-redux-coreml",
        new Uri("https://huggingface.co/FluidInference/parakeet-redux-coreml/resolve/8c5ef97a29cd120dc76b354b3f22b7fec3b486f9/"),
        [
            new("Decoder.mlmodelc/analytics/coremldata.bin", 243, "7f24e7248d57024c6f1c5a2ea306f4a6a89db45a363218523bb6410c4b1aecf0"),
            new("Decoder.mlmodelc/coremldata.bin", 560, "422da51d983e93a3e48cd6d46a17d6c32844452414c8e242fb0caaca2b8af5ed"),
            new("Decoder.mlmodelc/model.mil", 13_110, "956f600207f88396017ca5c96cfa3acd5bfee60835a5b44b762e033a8fb28955"),
            new("Decoder.mlmodelc/weights/weight.bin", 23_604_992, "6c6c88c23ee5492a6b229e8cc636ddadb2b01ae0dd559d9cb63123bebf507d77"),
            new("Encoder.mlmodelc/analytics/coremldata.bin", 243, "7862e972e09315df099d4bfd320743bf106acbf7fe4343317f9de45b0635d7b7"),
            new("Encoder.mlmodelc/coremldata.bin", 506, "ca0b212fe3c06c3ccd35e508fa61e4dfaad19dd0c55b82e4f5bf8711e7758fd9"),
            new("Encoder.mlmodelc/model.mil", 965_906, "165487e314ed93c4a44dfec99d57be4e436e7c3dba6eef49fd3f0daf9de6d0d4"),
            new("Encoder.mlmodelc/weights/weight.bin", 182_389_312, "adbb5550dc6488717d3a1407b53122fbdb1af5e99c330ee20f8d8cfd9ec49252"),
            new("JointDecisionv3.mlmodelc/analytics/coremldata.bin", 243, "fc857a756b8c9c9f31aa9e1062766cc0a82ac035ef369d6e1cbe97184921479c"),
            new("JointDecisionv3.mlmodelc/coremldata.bin", 592, "611ea653e2adede7cc1cfe70da36296844f97e95e2c7dd961d45230e5599389d"),
            new("JointDecisionv3.mlmodelc/model.mil", 11_777, "791b3c3cf3eb2079c84623fc880f6bba008d1366e5f8b03e9a8ed8bd4d7194a0"),
            new("JointDecisionv3.mlmodelc/weights/weight.bin", 12_642_764, "73b0288acd115fc4c36038f66b6cbf49233182488febf5d8c787bea4009535f7"),
            new("parakeet_vocab.json", 151_122, "7ec60e05f1b24480736ec0eed40900f4626bce1fa9a60fd700ec7e2a59198735"),
            new("Preprocessor.mlmodelc/analytics/coremldata.bin", 243, "c9beeb989c8d66f8be11df59bc6df277ec76cee404f6865b46243835ef562f6d"),
            new("Preprocessor.mlmodelc/coremldata.bin", 486, "dbde3f2300842c1fd51ef3ff948a0bcffe65ffd2dca10707f2509f32c1d65b1d"),
            new("Preprocessor.mlmodelc/metadata.json", 2_841, "2a98699e22d279dd37fa1d238aeb1c6db1df0d6fad687775324157689d8f3acf"),
            new("Preprocessor.mlmodelc/model.mil", 28_181, "4b8518a956450fec57f06c2a21bdffc26973f7f1fa6842fb38fe917f896b6b93"),
            new("Preprocessor.mlmodelc/weights/weight.bin", 491_072, "129b76e3aeafa8afa3ea76d995b964b145fe83700d579f6ff42c4c38fa0968ea")
        ],
        ["bg", "hr", "cs", "da", "nl", "en", "et", "fi", "fr", "de", "el", "hu", "it", "lv", "lt", "mt", "pl", "pt", "ro", "sk", "sl", "es", "sv", "ru", "uk"],
        License
    )
    {
        Runtime = ParakeetRuntime.CoreML,
        MinimumIosVersion = 18,
        NativeId = 3
    };

    /// <summary>Phonon-2: Fermion Research's re-training of v3 for the Neural Engine, the fastest model. English only, about 380 MB; iOS 18 or later.</summary>
    public static readonly ParakeetModelInfo Phonon2English = new(
        ParakeetModel.Phonon2English,
        "Phonon-2 (English, fast)",
        "phonon-2-coreml",
        new Uri("https://huggingface.co/FluidInference/phonon-2-coreml/resolve/1702fc22e76f203d5ca464cd5d3ef130a45ce2c0/"),
        [
            new("Decoder.mlmodelc/analytics/coremldata.bin", 243, "3d1a9cd4d7b7956d20c48d9a8041717f9f02c6db72dfeda565080e1cff1db3a3"),
            new("Decoder.mlmodelc/coremldata.bin", 554, "2590e4588972f8d3d1ddb10ce603decffd2e9bb79a88c6096a58c5732f6369fd"),
            new("Decoder.mlmodelc/model.mil", 13_110, "956f600207f88396017ca5c96cfa3acd5bfee60835a5b44b762e033a8fb28955"),
            new("Decoder.mlmodelc/weights/weight.bin", 23_604_992, "05181616ed1af70b2aad0463d08d1d73a245af4ccb6159df79994f28c135d9d6"),
            new("Encoder.mlmodelc/analytics/coremldata.bin", 243, "3d674b78b1a6916586611089d7ac80b4d20d94f691c0497f92b2a58339c5a0e2"),
            new("Encoder.mlmodelc/coremldata.bin", 500, "4b661445d3e93201e3d70d616eaa9f061117a4ee1e4a6191d18a23dc23068b84"),
            new("Encoder.mlmodelc/model.mil", 2_734_921, "b8954fb3ef2fedcb9ce01c67f0490cfd905b79862a33912dea12100cd24a5170"),
            new("Encoder.mlmodelc/weights/weight.bin", 338_391_488, "d6a51593fc07b3c81989d5f871f687e78c52998aae0b06d000faced47313edb0"),
            new("JointDecisionv3.mlmodelc/analytics/coremldata.bin", 243, "7b53f663c4400205f8bc00243076de50f95d8a1a64978dee7232eb0ddc7d683c"),
            new("JointDecisionv3.mlmodelc/coremldata.bin", 586, "8d2170f28b28466476f62484a0c8b07c2d31713ac254d1b7cf80eba8070e9554"),
            new("JointDecisionv3.mlmodelc/model.mil", 11_777, "791b3c3cf3eb2079c84623fc880f6bba008d1366e5f8b03e9a8ed8bd4d7194a0"),
            new("JointDecisionv3.mlmodelc/weights/weight.bin", 12_642_764, "5f922e335bc57174645fd6ede581395f1ae846f7227898301b5a1a7585f4ab45"),
            new("parakeet_vocab.json", 151_122, "7ec60e05f1b24480736ec0eed40900f4626bce1fa9a60fd700ec7e2a59198735"),
            new("Preprocessor.mlmodelc/analytics/coremldata.bin", 243, "c9beeb989c8d66f8be11df59bc6df277ec76cee404f6865b46243835ef562f6d"),
            new("Preprocessor.mlmodelc/coremldata.bin", 486, "dbde3f2300842c1fd51ef3ff948a0bcffe65ffd2dca10707f2509f32c1d65b1d"),
            new("Preprocessor.mlmodelc/metadata.json", 2_841, "2a98699e22d279dd37fa1d238aeb1c6db1df0d6fad687775324157689d8f3acf"),
            new("Preprocessor.mlmodelc/model.mil", 28_181, "4b8518a956450fec57f06c2a21bdffc26973f7f1fa6842fb38fe917f896b6b93"),
            new("Preprocessor.mlmodelc/weights/weight.bin", 491_072, "129b76e3aeafa8afa3ea76d995b964b145fe83700d579f6ff42c4c38fa0968ea")
        ],
        ["en"],
        License
    )
    {
        Runtime = ParakeetRuntime.CoreML,
        MinimumIosVersion = 18,
        NativeId = 4
    };
}
