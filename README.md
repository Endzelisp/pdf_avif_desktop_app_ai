# PdfToAvif

Windows desktop application that converts PDF pages into AVIF images.

- **Platform:** Windows 10 (1709+) or Windows 11, **x64 only** (ARM64 is not supported)
- **Stack:** .NET 8, WPF, Pdfium (rendering), libavif 1.4.x + aom + libyuv (encoding), both called through P/Invoke
- **UI language:** Spanish

## What it does

- Loads a PDF by drag & drop or with a file picker. Corrupt and password-protected/encrypted PDFs are rejected.
- Converts all pages or a custom range (e.g. `1-3,7,10-12`).
- Quality: **Medium** (4:2:0, quality 50) or **High** (4:4:4, quality 75).
- Resolution: **Standard** (200 DPI) or **High** (300 DPI).
- Output files are named `{prefix}_{NNN}.avif` (default prefix `pag`). Numbering is sequential from 001, regardless of the original page numbers.
  - 1 page converted → `pag_001.avif` in the output folder.
  - 2+ pages → `<pdf-name>.zip` containing the `.avif` files.
- Cancellation discards all partial results.
- Optional: shut down the computer when the conversion succeeds (immediate `shutdown /s /t 0`, so save your work first).

## Project layout

```
src/PdfToAvif/
  Interop/      P/Invoke declarations for pdfium.dll and libavif.dll
  Models/       DTOs, enums and services (Pdfium rendering, AVIF encoding, ZIP, naming, orchestration)
  ViewModels/   MVVM (MainViewModel, RelayCommand)
  Views/        MainWindow (XAML)
  Helpers/      PageRangeParser, InverseBooleanConverter
  NativeLibs/   native DLLs (not in the repository, see step 3)
tests/PdfToAvif.Tests/   xUnit tests (PageRangeParser, FileNamingService)
```

## Build and run

### 1. Prerequisites

| Requirement | Check |
|---|---|
| Windows x64 | `echo $env:PROCESSOR_ARCHITECTURE` → `AMD64` |
| .NET 8 SDK (8.0.100+) | `dotnet --version` → `8.0.x` |
| 7-Zip or any `.tgz` extractor | to unpack the Pdfium archive |
| Visual Studio 2022 Build Tools (*Desktop development with C++*) and Git | only to compile libavif with vcpkg (step 3.2) |
| Internet access and several GB of free disk | NuGet, downloads, vcpkg build |

If `dotnet` is not recognized after installing the SDK, open a **new** PowerShell window.

### 2. Get the source and create `NativeLibs`

Clone or extract the project to a short path without spaces, e.g. `C:\PdfToAvif`, then:

```powershell
cd C:\PdfToAvif
New-Item -ItemType Directory src\PdfToAvif\NativeLibs -Force
```

The native DLLs are third-party binaries and are **not** distributed with the repository (`.gitignore` ignores everything in `NativeLibs\` except `*.md`).

> Without the DLLs the solution still builds with 0 errors and only fails at the first conversion (`DllNotFoundException`). A green build does not prove the DLLs are in place.

### 3. Add the six native DLLs

`src\PdfToAvif\NativeLibs\` must contain exactly these files:

| File | Approx. size | Source |
|---|---|---|
| `pdfium.dll` | 5.4 MB | [bblanchon/pdfium-binaries](https://github.com/bblanchon/pdfium-binaries/releases) |
| `libavif.dll` | 0.2 MB | vcpkg `avif.dll`, **renamed** |
| `aom.dll` | 9.8 MB | vcpkg (libaom) |
| `libyuv.dll` | 0.3 MB | vcpkg |
| `jpeg62.dll` | 0.7 MB | vcpkg (libjpeg-turbo) |
| `turbojpeg.dll` | 1.0 MB | vcpkg (libjpeg-turbo) |

#### 3.1 `pdfium.dll`

Download `pdfium-win-x64.tgz` from the newest release of pdfium-binaries, extract it, and copy the single `pdfium.dll` it contains (inside `bin\`) to `NativeLibs\`.

#### 3.2 libavif and its dependencies (vcpkg)

Recent libavif releases only ship static executables, so the DLLs are built with vcpkg:

```powershell
New-Item -ItemType Directory C:\dev -Force
cd C:\dev
git clone https://github.com/microsoft/vcpkg.git
cd vcpkg
.\bootstrap-vcpkg.bat
.\vcpkg.exe install libavif[aom]:x64-windows
```

- The `[aom]` feature is required. Without it libavif has no AV1 encoder and every conversion fails.
- The build takes roughly 10–30 minutes. The DLLs end up in `C:\dev\vcpkg\installed\x64-windows\bin\`.
- Check the version with `.\vcpkg.exe list libavif`. It **must be 1.4.x**: the C# code writes encoder fields at byte offsets that match libavif 1.4, and the `avifRGBImage`/`avifEncoder` layouts differ in 1.0.x and 2.x. If vcpkg installs another version, pin it:

```powershell
.\vcpkg.exe install "libavif[aom]@1.4.2:x64-windows"
```

#### 3.3 Copy the files

```powershell
$vcpkg = 'C:\dev\vcpkg\installed\x64-windows\bin'
$dest  = 'C:\PdfToAvif\src\PdfToAvif\NativeLibs'

Copy-Item "$vcpkg\aom.dll","$vcpkg\libyuv.dll","$vcpkg\jpeg62.dll","$vcpkg\turbojpeg.dll" -Destination $dest -Force
Copy-Item "$vcpkg\avif.dll" -Destination "$dest\libavif.dll" -Force
Copy-Item 'C:\Downloads\pdfium.dll' -Destination $dest -Force   # adjust to your extraction path
```

- Do **not** copy the whole vcpkg `bin` folder: it contains many unrelated DLLs and causes `NETSDK1152` on publish.
- Only `avif.dll` is renamed (the P/Invoke declarations ask for `libavif.dll`). Keep the other names: `libavif.dll` loads them by those exact names.

**Checkpoint** — you must see exactly six files with sizes close to the table above (no 0 KB files, no leftover `avif.dll`):

```powershell
Get-ChildItem src\PdfToAvif\NativeLibs\*.dll | Select-Object Name, @{n='MB'; e={[math]::Round($_.Length/1MB,1)}}
```

### 4. Build, test and run

```powershell
cd C:\PdfToAvif
dotnet restore
dotnet build -c Debug
dotnet test
dotnet run --project src\PdfToAvif\PdfToAvif.csproj
```

The build output folder `src\PdfToAvif\bin\Debug\net8.0-windows\win-x64\` must contain the application and the six native DLLs side by side.

To start from a clean state:

```powershell
dotnet clean
Remove-Item src\PdfToAvif\bin,src\PdfToAvif\obj,tests\PdfToAvif.Tests\bin,tests\PdfToAvif.Tests\obj -Recurse -Force
```

### 5. Publish a portable single-file executable

Publish outside the repository, on a single line:

```powershell
dotnet publish src\PdfToAvif\PdfToAvif.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o C:\PdfToAvif-Publish
```

The result is one file, `PdfToAvif.exe` (~76 MB, expected range 70–90 MB), containing the .NET runtime, WPF and the six native DLLs. On first launch the DLLs are extracted to `%TEMP%\.net\PdfToAvif\<hash>\` and reused afterwards. You can copy just the `.exe` to any other x64 machine. There is no `.pdb` (`DebugType=embedded`).

If the output is under ~10 MB the publish was not self-contained; if several DLLs appear next to the exe, `PublishSingleFile` did not apply. Publish again into an empty folder with the command above.

## Smoke test

1. Run `C:\PdfToAvif-Publish\PdfToAvif.exe`. SmartScreen may warn about an unsigned executable: *More info* → *Run anyway*.
2. Load a small PDF with **Seleccionar PDF** or by dragging it onto the drop area (sample: <https://www.adobe.com/pdf/pdfs/ISO32000-1.pdf>). The path and page count must appear. If they do, `pdfium.dll` loaded correctly.
3. Choose *Rango específico* = `1-3`, *Calidad* = High, *Resolución* = Standard, and an output folder (e.g. `C:\PdfToAvif-Output`).
4. Press **Iniciar Conversión**. Three pages take roughly 5–15 seconds.
5. Expected output: `C:\PdfToAvif-Output\<pdf-name>.zip` with `pag_001.avif`, `pag_002.avif`, `pag_003.avif`. A page at 200 DPI / High is typically 200–500 KB.
6. Open an `.avif`. Windows 11 22H2+ opens it in Photos; on older systems install *AV1 Video Extension* from the Microsoft Store or use IrfanView with its AVIF plugin. If the image shows correctly and is not black, `libavif.dll` and `aom.dll` work.
7. Optional: cancel a 50+ page conversion with **Cancelar**. You should see *"Operación cancelada. Resultados parciales eliminados."* and no partial files.

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| `DllNotFoundException` / message about `pdfium.dll` | Step 3 incomplete, or DLLs missing next to the exe |
| Every page fails to encode | libavif built without `[aom]`, or version is not 1.4.x |
| 0 KB output file | A native DLL is 0 KB or has the wrong name |
| `NETSDK1152` on publish | `NativeLibs\` contains extra or duplicate DLLs |
| "El PDF está protegido." | Encrypted PDFs are not supported (no password prompt) |