# Coverage-guided fuzzing checkpoint

**Compatibility review complete.** Target fuzzing remains pending.

[SharpFuzz](https://www.nuget.org/packages/SharpFuzz/2.3.0) and [SharpFuzz.CommandLine](https://api.nuget.org/v3/catalog0/data/2026.06.16.09.04.14/sharpfuzz.commandline.2.3.0.json) both publish version 2.3.0 under the MIT license. The upstream guide requires .NET 8 or later to instrument assemblies and describes AFL on Linux and macOS. Its libFuzzer adapter guide documents Linux and Windows. [SharpFuzz requirements](https://github.com/Metalnem/sharpfuzz#requirements), [libFuzzer adapter guide](https://github.com/Metalnem/sharpfuzz/blob/master/docs/libFuzzer.md).

AFL++ documents ARM64 macOS and Linux support with platform limits. Native Apple clang 21.0.0 was available. `afl-fuzz` was absent from PATH and the local Docker endpoint was unavailable. A verified Linux libFuzzer adapter would be the documented isolated alternative. Host compatibility for managed coverage was unverified. [AFL++ installation guide](https://github.com/AFLplusplus/AFLplusplus/blob/stable/docs/INSTALL.md#macos-on-x86_64-and-arm64), [host evidence](../artifacts/published/security-tools/environment-and-pins.txt).

| Measurement | Result |
|---|---|
| Targets instrumented | 0 |
| Harnesses implemented | 0 |
| Corpus files created | 0 |
| Executions | 0 |
| Fuzz coverage | Unmeasured |
| Unique failures | Unmeasured |
| Bounded fuzz runtime | Unused |

Parser, SMTP state, message framing, authentication input, and exception paths have no fuzz-coverage evidence. Integration and baseline test results do not establish coverage-guided fuzzing coverage.
