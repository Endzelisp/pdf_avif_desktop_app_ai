Rules version: 3

# Report

## Task
PACKAGE 1: SAFETY-NET TESTS — add ConversionOrchestrator tests (Part A) and PageRangeParser edge-case tests (Part B).

## Baseline before changes
`dotnet build` FAILED before I changed anything, so I stopped here as the task requires.

- `dotnet build PdfToAvif.sln -v minimal` -> `Build FAILED.` with `0 Warning(s)`, `0 Error(s)`, exit code 1. (Yes: it says "FAILED" while reporting 0 errors; that is the raw output.)
- `dotnet test PdfToAvif.sln` -> did not finish. It produced no output and no pass/fail summary; I killed it after ~11 minutes.

## What I changed
- No files under `src/` were modified.
- No test files were created (I did not get past the failing baseline).
- `report.md` created (this file).
- A temporary diagnostic log `build_baseline.log` was created and then deleted.

## Commands I ran

1. `dotnet build PdfToAvif.sln -v minimal`
   Final summary lines:
   ```
   Build FAILED.
       0 Warning(s)
       0 Error(s)

   Time Elapsed 00:00:02.42
   ```
   (exit code 1)

2. `dotnet build PdfToAvif.sln -v diagnostic *> build_baseline.log` (to find the real error; log deleted afterwards). The failing target was:
   ```
   Done Building Project "...\tests\PdfToAvif.Tests\PdfToAvif.Tests.csproj" (_IsProjectRestoreSupported target(s)) -- FAILED.
   ```
   During project evaluation the SDK resolver logged:
   ```
   Errors: MSB4276: The default SDK resolver failed to resolve SDK "Microsoft.NET.SDK.WorkloadAutoImportPropsLocator" because directory "C:\Program Files\dotnet\sdk\8.0.422\Sdks\Microsoft.NET.SDK.WorkloadAutoImportPropsLocator\Sdk" did not exist.
   Errors: MSB4276: The default SDK resolver failed to resolve SDK "Microsoft.NET.SDK.WorkloadManifestTargetsLocator" because directory "C:\Program Files\dotnet\sdk\8.0.422\Sdks\Microsoft.NET.SDK.WorkloadManifestTargetsLocator\Sdk" did not exist.
   ```

3. `dotnet --info` (to investigate). It printed the normal SDK/runtime list, then threw this exception, which reveals the root cause:
   ```
   dotnet : System.TypeInitializationException: The type initializer for
   'Microsoft.DotNet.Installer.Windows.InstallerBase' threw an exception.
    ---> System.ComponentModel.Win32Exception (5): Access is denied.
      at System.Diagnostics.ProcessManager.OpenProcess(Int32 processId, Int32 access, Boolean throwIfExited)
      at System.Diagnostics.Process.GetProcessHandle(Int32 access, Boolean throwIfExited)
      at System.Diagnostics.Process.GetOrOpenProcessHandle()
      at Microsoft.DotNet.Cli.Utils.ProcessExtensions.GetParentProcessId(Process process)
      at Microsoft.DotNet.Cli.Utils.ProcessExtensions.GetParentProcess(Process process)
      at Microsoft.DotNet.Installer.Windows.InstallerBase..cctor()
      --- End of inner exception stack trace ---
      at Microsoft.DotNet.Installer.Windows.InstallerBase..ctor(...)
      ... (workload MSI installer / WorkloadInfoHelper / PrintInfo stack) ...
      at Microsoft.DotNet.Cli.Program.Main(String[] args)
   [sandbox: file access denied under workspace-write mode]
   [sandbox: escalation available — retry this exact command once with sandbox_permissions ...]
   [exit code: 1]
   ```

4. `dotnet test PdfToAvif.sln` — hung with no output; killed (see above).

## Result after changes
Not applicable. No code or test changes were made, so there was no re-run. The baseline build already failed.

## Problems and surprises
- The baseline `dotnet build` FAILS, but NOT with the error the task anticipated ("referencing a self-contained executable / runtime identifier"). The actual failure is earlier, in the restore/support phase (`_IsProjectRestoreSupported` target).
- Root cause appears to be the DSH sandbox, not the project. The .NET SDK's workload/MSI installer code calls `OpenProcess` to read its parent process, and the sandbox denies it with `Win32Exception (5): Access is denied`. That surfaces as MSB4276 (workload SDK locators unresolved) during build, and as an unhandled `TypeInitializationException` from `dotnet --info`.
- I am not 100% certain of the exact chain from "Access is denied on OpenProcess" to "Build FAILED, 0 Error(s)"; the "0 Error(s) but FAILED" summary is itself unusual and I could not fully explain it. But the `dotnet --info` exception is concrete and points at the sandbox.
- `dotnet test` did not complete at all (hung, no output) rather than producing a clear error.

## Outside the scope
- The sandbox offered an "escalation available — retry this exact command once with sandbox_permissions" path. I did NOT attempt it, because the task says to STOP when the baseline build/test fails and copy the error into report.md rather than fix it. If you want, I can retry `dotnet build` under a wider sandbox mode next.
- The `src/PdfToAvif/PdfToAvif.csproj` still has `PublishSingleFile`, `SelfContained`, `RuntimeIdentifier=win-x64`, which is exactly what the task's anticipated "self-contained / RID" error would come from. I did not touch it; the build never got far enough to hit that error.

## Suggested commit message
Not applicable — no source/test changes were made (the baseline build failed and I stopped as instructed).
