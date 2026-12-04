Rules version: 4

# Report
## Task
PACKAGE 1: SAFETY-NET TESTS — add conversion orchestrator tests (Part A) and
parser edge-case tests (Part B). Describe current behavior only; do not touch src/.

## What I changed
- Created `tests/PdfToAvif.Tests/ConversionOrchestratorTests.cs` (13 test methods covering the 12 orchestrator cases; case 4 has two tests).
- Created `tests/PdfToAvif.Tests/TestFakes.cs` (FakePdfiumService, FakeAvifEncoderService, FakeProgress).
- Edited `tests/PdfToAvif.Tests/PageRangeParserTests.cs` (appended 9 new tests; the 8 existing tests are untouched).
- Created `report.md`.

## Static self-check
I read every source file the tests depend on and verified signatures/usings by hand:

- `IPdfiumService` (`PdfToAvif.Models.Services`): `bool OpenDocument(string filePath)`, `RenderedPage? RenderPage(int pageIndex, int dpi)`, and it extends `IDisposable`. The orchestrator calls `Dispose()` in `finally`, so the fakes count `Dispose()` calls.
- `IAvifEncoderService` (`PdfToAvif.Models.Services`): `byte[]? Encode(RenderedPage page, AvifQuality quality)`.
- `IFileNamingService`: `string Generate(string prefix, int sequentialIndex)`. `FileNamingService` pads to 3 digits (`{prefix}_{N:D3}.avif`).
- `IZipService`: `void CreateFromDirectory(string sourceDir, string destinationPath)`. `ZipService` uses `System.IO.Compression.ZipFile.CreateFromDirectory` (managed; no native libs).
- `ConversionOrchestrator` constructor order: `(IPdfiumService, IAvifEncoderService, IFileNamingService, IZipService)`; `ExecuteAsync(ConversionSettings, IProgress<ConversionProgress>, CancellationToken)` returns `Task<ConversionResult>`.
- DTOs: `ConversionSettings` (PdfFilePath, PagesToConvert `List<int>`, Quality, Resolution, Prefix, OutputPath), `ConversionResult` (Success, Message), `ConversionProgress` (CurrentPage, TotalPages), `RenderedPage` (Pixels `byte[]`, Width, Height).
- Enums: `AvifQuality` (Medium, High), `Resolution` (Standard = 200, High = 300).
- `PageRangeParser.Parse(string input, int totalPages)` returns `List<int>` (HashSet + OrderBy). I traced all 9 edge cases against the real code: "0" → ArgumentOutOfRangeException; "-" and "-5" → FormatException (empty first part fails int.TryParse); ",," → empty list (Split with RemoveEmptyEntries); "+3" → [3] (int.TryParse accepts "+"); "1 - 3" → [1,2,3] (TrimEntries); "99999999999" → FormatException (int overflow); "1-2147483647" → ArgumentOutOfRangeException (page 11 > 10 during the range loop); "3,3,3" → [3] (HashSet dedupe).
- Test project `tests/PdfToAvif.Tests/PdfToAvif.Tests.csproj`: net8.0-windows, xUnit 2.6.2, UseWPF true, and it does NOT set `ImplicitUsings` or `Nullable`. So I added explicit `using` directives everywhere, and the test assembly compiles with nullable reference types DISABLED (this is why the fakes return `null` from methods declared without `?` without producing warnings).
- I confirmed the temp folder the orchestrator creates is `Path.Combine(Path.GetTempPath(), "PdfToAvif_" + Guid...)`, which matches test case 12's `"PdfToAvif_*"` search pattern, and that my output folders use `"PdfToAvifTests_out_"` (does NOT match that pattern).

## What I could NOT verify
- Everything that needs a build or test run: the solution compiling, the 11 existing tests passing, and the 22 new tests compiling and passing. Per AGENT_RULES I did not run `dotnet` at all.
- The exact ordering of ZIP entries returned by `ZipFile.CreateFromDirectory` (filesystem enumeration order is not contractually sorted). To make case 1/3/4 assertions ordering-insensitive I sort the entry names with `StringComparer.Ordinal` before comparing.
- The precise cancellation timing of `File.WriteAllBytesAsync(path, bytes, token)` when the token is already cancelled. See "Problems and surprises".

## Problems and surprises
- No expectation in the task disagreed with the real code; every case behaved as the task described when I traced `ConversionOrchestrator.ExecuteAsync` and `PageRangeParser.Parse`.
- Case 10 (cancellation during the first page) is intentionally robust to the exact `File.WriteAllBytesAsync` cancellation semantics: the fake encoder cancels the `CancellationTokenSource` inside `Encode` for page 1, after which `File.WriteAllBytesAsync` either throws `OperationCanceledException` (caught by the orchestrator) or, if the write somehow completes, the loop breaks on the next page and the post-loop `token.IsCancellationRequested` check fires. Both paths return `"Operación cancelada. Resultados parciales eliminados."` (contains "cancelada") with an empty output folder, which is all the test asserts.
- The orchestrator does NOT create the output folder itself; the tests create it before calling the orchestrator (as the task instructed). If the output folder did not exist, the orchestrator would return a generic `"Error: ..."` failure, not throw.
- The fakes and the test class live in the same test assembly; the fakes are `internal` and the test class is `public`, which is fine because they are in the same project.

## Outside the scope
- `ConversionOrchestrator.ExecuteAsync` has a broad `catch (Exception ex)` that converts any non-cancellation exception (including a missing output directory) into `ConversionResult { Success = false, Message = "Error: ..." }`. This is pre-existing behavior I did not change.
- The test project does not enable nullable reference types or implicit usings; I matched that rather than "fixing" it.

## Commands I ran
None. I only read files and wrote/edited the files listed above. No git commands, no `dotnet`.

## Suggested commit message
test: add orchestrator and parser safety-net tests
