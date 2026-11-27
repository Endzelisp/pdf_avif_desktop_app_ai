# PdfToAvif — PDF to AVIF Converter

A Windows desktop application that converts PDF pages into AVIF images.

**Version:** 2.0
**Target platform:** Windows 10 (1709+) or Windows 11, x64
**Stack:** .NET 8 SDK (LTS), WPF, Pdfium, libavif 1.4.2 + aom + libyuv (via vcpkg)

---

## Table of contents

1. [Prerequisites](#1-prerequisites)
2. [Unpack the source and create the `NativeLibs` folder](#2-unpack-the-source-and-create-the-nativelibs-folder)
3. [Add the six native DLLs](#3-add-the-six-native-dlls)
4. [Build and run from source](#4-build-and-run-from-source)
5. [Publish a portable single-file executable](#5-publish-a-portable-single-file-executable)
6. [Smoke test](#6-smoke-test)

---

## 1. Prerequisites

Everything is done in **PowerShell** (Windows 10 1709+ / Windows 11, **x64**). The whole procedure is six steps:

> **1** install the tools → **2** create the `NativeLibs` folder → **3** add the six native DLLs → **4** build → **5** publish → **6** test.

Each section ends with a **Checkpoint**. If your output does not match the checkpoint, stop and fix it there — a later step will not report the real problem.

| # | Requirement | Why it is needed | How to check |
|---|---|---|---|
| 1 | Windows 10 (1709+) or Windows 11, **x64** | The native DLLs exist only for x64; ARM64 is not supported | `echo $env:PROCESSOR_ARCHITECTURE` → `AMD64` |
| 2 | **.NET 8 SDK** (8.0.100 or newer) | Builds both projects | `dotnet --version` → `8.0.x` |
| 3 | About **2 GB** free disk | SDK, NuGet packages, publish output (~76 MB) | |
| 4 | Internet access | NuGet restore and the downloads in step 3 | |
| 5 | 7-Zip (or any `.tgz` extractor) | Only to unpack `pdfium-win-x64.tgz` | |
| 6 | Visual Studio 2022 **Build Tools** with *Desktop development with C++* (~6 GB) **and Git** | Only for step 3.2, which compiles libavif from source with vcpkg | |

If `dotnet --version` reports that the command is not recognized, install the SDK and then open a **new** PowerShell window: an already-open window keeps the old `PATH`.

> **The native DLLs are not in the repository.** Step 3 is mandatory. Without it the solution still builds with 0 errors — and then fails on the first conversion. That is the most common way to lose an hour, so do not skip the checkpoints.

### Checkpoint 1 — toolchain ready

```powershell
dotnet --version        # must print 8.0.x
echo $env:PROCESSOR_ARCHITECTURE   # must print AMD64
```

---

## 2. Unpack the source and create the `NativeLibs` folder

1. Extract the package to a **short path without spaces**, for example `C:\PdfToAvif-EFD`.
2. Open PowerShell in that folder and create the folder the build expects:

```powershell
cd C:\PdfToAvif-EFD
New-Item -ItemType Directory src\PdfToAvif\NativeLibs -Force
```

`NativeLibs\` is empty in the repository on purpose: the six DLLs are ~17.5 MB of third-party binaries with their own licenses, so they are downloaded instead of committed (`.gitignore` ignores everything in that folder except `*.md`). The project copies `NativeLibs\*.dll` to the build output and embeds them in the published executable, so the folder must exist and hold the DLLs **before** you build anything you intend to run.

### Checkpoint 2

```powershell
Test-Path src\PdfToAvif\NativeLibs   # must print True
```

---

## 3. Add the six native DLLs

You need exactly these six files in `src\PdfToAvif\NativeLibs\`:

| File | Size (approx.) | Comes from | Role |
|---|---|---|---|
| `pdfium.dll` | 5.4 MB | bblanchon/pdfium-binaries | Renders PDF pages to bitmaps |
| `libavif.dll` | 0.2 MB | vcpkg — libavif 1.4.x | Encodes AVIF |
| `aom.dll` | 9.8 MB | vcpkg — libaom | AV1 codec used by libavif |
| `libyuv.dll` | 0.3 MB | vcpkg — libyuv | YUV/RGB conversion |
| `jpeg62.dll` | 0.7 MB | vcpkg — libjpeg-turbo | JPEG support |
| `turbojpeg.dll` | 1.0 MB | vcpkg — libjpeg-turbo | JPEG support (turbo) |

> The name is **`aom.dll`**, not `libaom.dll`. `libavif.dll` is `avif.dll` renamed (see 3.3), because the C# P/Invoke declarations ask for exactly `libavif.dll`.

### 3.1 `pdfium.dll`

1. Open <https://github.com/bblanchon/pdfium-binaries/releases>.
2. In the newest release, download the asset **`pdfium-win-x64.tgz`** (7–10 MB).
3. Extract it and locate `pdfium.dll` inside: the archive holds several folders and exactly one `.dll`, which is the file you need.
4. Copy that file to `C:\PdfToAvif-EFD\src\PdfToAvif\NativeLibs\pdfium.dll`.

### 3.2 `libavif.dll` and its four dependencies (vcpkg)

Recent libavif releases publish only statically linked executables, so the shared DLLs are built with **vcpkg**.

1. Install **Visual Studio 2022 Build Tools** (<https://visualstudio.microsoft.com/vs/build-tools/>) and select *Desktop development with C++*.
2. In PowerShell:

```powershell
New-Item -ItemType Directory C:\dev -Force
cd C:\dev
git clone https://github.com/microsoft/vcpkg.git
cd vcpkg
.\bootstrap-vcpkg.bat
```

3. Install libavif **with the AV1 codec enabled**. Without the `[aom]` feature vcpkg builds libavif with no AV1 encoder and every conversion fails:

```powershell
.\vcpkg.exe install libavif[aom]:x64-windows
```

This compiles libavif, libaom, libyuv and libjpeg-turbo; expect **10–30 minutes** and a few GB of temporary disk. The DLLs land in `C:\dev\vcpkg\installed\x64-windows\bin\`.

4. Confirm the installed libavif version:

```powershell
.\vcpkg.exe list libavif
```

It must report **1.4.x**. The C# code writes encoder fields at fixed byte offsets that match libavif 1.4; **libavif 1.0.x and 2.x are not compatible** (the layout of `avifRGBImage` and `avifEncoder` differs between those branches). If vcpkg reports another version, install the pinned one instead:

```powershell
.\vcpkg.exe install "libavif[aom]@1.4.2:x64-windows"
```

### 3.3 Copy exactly six files

Copy the five vcpkg DLLs and rename `avif.dll` while copying it:

```powershell
$vcpkg = 'C:\dev\vcpkg\installed\x64-windows\bin'
$dest  = 'C:\PdfToAvif-EFD\src\PdfToAvif\NativeLibs'

Copy-Item "$vcpkg\aom.dll","$vcpkg\libyuv.dll","$vcpkg\jpeg62.dll","$vcpkg\turbojpeg.dll" -Destination $dest -Force
Copy-Item "$vcpkg\avif.dll" -Destination "$dest\libavif.dll" -Force
Copy-Item 'C:\Downloads\pdfium.dll' -Destination $dest -Force   # adjust to where you extracted it in 3.1
```

> Do **not** copy the whole vcpkg `bin` folder (`*.dll`). It contains dozens of unrelated libraries, and duplicate output paths make `dotnet publish` fail with `NETSDK1152`.
>
> Do **not** rename `aom.dll`, `libyuv.dll`, `jpeg62.dll` or `turbojpeg.dll`: `libavif.dll` loads them by those exact names at runtime.

### Checkpoint 3 — six files, right names, right sizes

```powershell
Get-ChildItem src\PdfToAvif\NativeLibs\*.dll |
    Select-Object Name, @{n='MB'; e={[math]::Round($_.Length/1MB,1)}} |
    Sort-Object Name
```

You must see exactly these six rows and nothing else:

```
Name           MB
----           --
aom.dll        9.8
jpeg62.dll     0.7
libavif.dll    0.2
libyuv.dll     0.3
pdfium.dll     5.4
turbojpeg.dll  1.0
```

The sizes are approximate, but a file of **0 KB**, an `avif.dll` still present, or a missing `pdfium.dll` means step 3 is incomplete.

---

## 4. Build and run from source

```powershell
cd C:\PdfToAvif-EFD
dotnet restore
dotnet build -c Debug
```

A correct build prints:

```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Then start the application without packaging it:

```powershell
dotnet run --project src\PdfToAvif\PdfToAvif.csproj
```

The window **"Conversor de PDF a AVIF"** (*PDF to AVIF Converter*) opens. Close it — this step only proves the application loads.

> **Remember:** a successful build proves nothing about the DLLs. If step 3 was skipped or incomplete, the build is still green and the error appears when you press *Iniciar Conversión* (`DllNotFoundException`). Confirm step 3's checkpoint instead of trusting the build.

### Checkpoint 4

The build output folder contains the application **and** the native DLLs side by side:

```powershell
Get-ChildItem src\PdfToAvif\bin\Debug\net8.0-windows\win-x64\*.dll | Select-Object -ExpandProperty Name
```

You must see `pdfium.dll`, `libavif.dll`, `aom.dll`, `libyuv.dll`, `jpeg62.dll` and `turbojpeg.dll` among the results, next to `PdfToAvif.dll`.

To start over from a clean state at any time:

```powershell
dotnet clean
Remove-Item src\PdfToAvif\bin,src\PdfToAvif\obj,tests\PdfToAvif.Tests\bin,tests\PdfToAvif.Tests\obj -Recurse -Force
```

---

## 5. Publish a portable single-file executable

Publish **outside the repository** so the output is not mixed with the source (and not picked up by a later `git add`):

```powershell
dotnet publish src\PdfToAvif\PdfToAvif.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o C:\PdfToAvif-Publish
```

Keep it on **one line**: line-continuation characters are easy to lose when copying.

The `.csproj` already sets `SelfContained`, `PublishSingleFile`, `EnableCompressionInSingleFile` and `IncludeNativeLibrariesForSelfExtract`, so the switches on the command line only make the result explicit.

### Checkpoint 5

```powershell
Get-ChildItem C:\PdfToAvif-Publish
```

It must contain **one file**:

```
PdfToAvif.exe      ~76 MB
```

That single file is the whole application: the .NET 8 runtime, the WPF assemblies **and** the six native DLLs are embedded in it. On first launch Windows extracts the DLLs to `%TEMP%\.net\PdfToAvif\<hash>\` and reuses them afterwards; that is normal and is why you can copy only `PdfToAvif.exe` to another x64 machine.

> If you see several DLLs next to the exe, `PublishSingleFile` did not take effect — check the spelling of the property and that you published into an empty folder.
>
> There is no `.pdb`: the project sets `DebugType=embedded`, so the symbols are inside the executable.

The expected size is 70–90 MB. Slightly less than 10 MB means the publish was **not** self-contained; run the command again exactly as written above.

---

## 6. Smoke test

1. Create an output folder:

```powershell
New-Item -ItemType Directory C:\PdfToAvif-Output -Force
```

2. Run `C:\PdfToAvif-Publish\PdfToAvif.exe` (double-click, or `Start-Process C:\PdfToAvif-Publish\PdfToAvif.exe`). Windows SmartScreen may warn about an unsigned executable: choose *More info* → *Run anyway*.
3. Click **Seleccionar PDF** (*Select PDF*), or drag a `.pdf` file onto the dotted area. Use a small PDF first; Adobe's public sample is <https://www.adobe.com/pdf/pdfs/ISO32000-1.pdf> (60 pages).
4. Check that the **Info del PDF** (*PDF info*) area shows the file path and the page count. If it does, `pdfium.dll` loaded correctly.
5. Configure: *Páginas* (*Pages*) = `1 - 3`, *Calidad* (*Quality*) = `High`, *Resolución* (*Resolution*) = `Standard`, *Ubicación guardado* (*Save location*) = `C:\PdfToAvif-Output`.
6. Click **Iniciar Conversión** (*Start Conversion*). The progress bar advances page by page; three pages take roughly 5–15 seconds.
7. Verify the output:

| Pages converted | Result |
|---|---|
| 1 | `C:\PdfToAvif-Output\pag_001.avif` |
| 2 or more | `C:\PdfToAvif-Output\<pdf-name>.zip` containing `pag_001.avif`, `pag_002.avif`, … |

A page rendered at 200 DPI and *High* quality is typically 200–500 KB. A 0 KB file, or a message about the native libraries, means step 3 is wrong.

8. **Did the AVIF really encode?** Open the file. Windows 11 (22H2+) opens it in Photos; on Windows 10 or older builds install *AV1 Video Extension* from the Microsoft Store, or use IrfanView with its AVIF plugin. If the image opens and is not black, `libavif.dll` + `aom.dll` are working.
9. Optional — cancel: start a conversion of a 50+ page PDF, press **Cancelar** (*Cancel*), and confirm the message *"Operación cancelada. Resultados parciales eliminados."* (*Operation cancelled. Partial results deleted.*) and that no partial files remain.
10. Optional — shutdown: the *Apagar el equipo al finalizar* (*Shut down the computer when finished*) checkbox shuts the machine down immediately when the conversion succeeds. Save your work before testing it.

### Checkpoint 6

You have produced at least one `.avif` (or a `.zip` of them), the file opens in an image viewer, and its size is in the hundreds of KB rather than 0.

---

*End of document.*
