# OCR PoC - .NET 10 + Tesseract + Embedded Native Libraries

## Overview

This project is a Proof of Concept (PoC) demonstrating how to execute OCR using Tesseract from a .NET 10 application with the following characteristics:

- Cross-platform support:
  - Windows
  - Linux (tested on Azure Linux 3.0)
- Embedded native dependencies (`.so`) inside the .NET assembly
- Embedded Tesseract language data (`traineddata`)
- Runtime extraction of native dependencies
- Compatibility validation for Azure App Service Linux
- Development environment support through Dev Containers

The PoC validates:

- Native Linux dependency loading
- P/Invoke interoperability
- Runtime extraction from embedded resources
- Tesseract OCR execution
- Linux dynamic linker integration using `LD_LIBRARY_PATH`
- Compatibility with containerized development workflows

---

## Architecture

The application embeds:

- Native Linux shared libraries (`.so`)
- OCR language data (`eng.traineddata`)
- Sample image (`sample.png`)

At runtime:

1. Embedded resources are extracted to disk
2. Linux permissions are applied (`chmod +x`)
3. `TesseractEngine` loads native libraries
4. OCR is executed against the sample image

---

## Requirements

### Windows

- .NET 10 SDK

No additional dependencies required.


### Linux

Tested on:

- Azure Linux 3.0

Requirements:

- .NET 10 Runtime / SDK
- `LD_LIBRARY_PATH` configured correctly

---

## Native Dependencies

### System Libraries

The following native libraries are the original runtime libraries provided by Azure Linux 3.0:

| Library      | Version  |
|--------------|----------|
| libdl        | 2.38.0   |
| libgomp      | 13.2.0   |
| libjpeg      | 3.0.0    |
| libpng       | 1.6.58   |
| libtiff      | 4.6.0    |

These libraries were extracted directly from the Azure Linux 3.0 runtime environment.


### Compiled Libraries

The following libraries were compiled manually from their official upstream repositories with Azure Linux 3.0:

| Library      | Version |
|--------------|---------|
| Tesseract    | 5.5.2   |
| Leptonica    | 1.87.0  |

Official repositories:

- Tesseract:
  - https://github.com/tesseract-ocr/tesseract
- Leptonica:
  - https://github.com/DanBloomberg/leptonica

---

### Important Versioning Note

The current `Tesseract` NuGet package expects the following Linux library filenames:

```text
libleptonica-1.82.0.so
libtesseract50.so
```

Even though newer versions were compiled (`Leptonica 1.87.0` and `Tesseract 5.5.2`), the extracted filenames must currently match the expectations of the NuGet package and `InteropDotNet`.

Current extraction mapping:

```csharp
ExtractResource("libleptonica.so", "x64/libleptonica-1.82.0.so");
ExtractResource("libtesseract.so", "x64/libtesseract50.so");
```

If a future update of the NuGet package requires newer native library filenames, the extraction targets must also be updated accordingly:

```text
lib[name][version].so
```

For example:

```text
libleptonica-1.87.0.so
libtesseract55.so
```

The practical compatibility limit is determined by the versions that have been compiled and embedded into the application.

---

## Dev Container Support

The project was validated inside a VS Code Dev Container using Azure Linux 3.0 as the development environment.

This allows reproducing a Linux runtime locally while developing from Windows.

Example `.devcontainer/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0-azurelinux3.0
```

Example `.devcontainer/devcontainer.json`:

```json
{
  "name": "dotnet-ocr-azurelinux3",
  "build": {
    "dockerfile": "Dockerfile"
  },
  "workspaceFolder": "/workspace",
  "workspaceMount": "source=${localWorkspaceFolder},target=/workspace,type=bind"
}
```

Open the project in the container using:

```text
Dev Containers: Reopen in Container
```

### Dev Containers on Windows / WSLg

This project does not require Linux GUI support inside the Dev Container.

If VS Code attempts to mount WSLg/Wayland sockets and the container fails to start, disable WSLg integration globally in VS Code:

```json
{
  "dev.containers.enableWSLg": false
}
```

---

## Project Structure

```text
OCR/
├── Program.cs
├── OCR.csproj
├── native/
│   └── linux-x64/
│       ├── libdl.so
│       ├── libgomp.so
│       ├── libjpeg.so
│       ├── libpng.so
│       ├── libtiff.so
│       ├── libleptonica.so
│       └── libtesseract.so
├── tessdata/
│   └── eng.traineddata
└── sample.png
```

---

## Embedded Resources

The following assets are embedded into the assembly:

### Native Libraries

- `libdl.so`
- `libgomp.so`
- `libjpeg.so`
- `libpng.so`
- `libtiff.so`
- `libleptonica.so`
- `libtesseract.so`

### OCR Data

- `eng.traineddata`

### Sample Input

- `sample.png`

---

## csproj Configuration

Example:

```xml
<ItemGroup>
  <EmbeddedResource Include="native/linux-x64/**" />
  <EmbeddedResource Include="tessdata/**" />
  <EmbeddedResource Include="sample.png" />
</ItemGroup>
```

---

## Running on Windows

```bash
dotnet run
```

Expected output:

```text
Hello
World!!
```

---

## Running on Linux

Linux requires `LD_LIBRARY_PATH` to be configured before the .NET process starts.

Example:

```bash
LD_LIBRARY_PATH=/workspace/bin/Debug/net10.0/x64 dotnet run
```

Published application:

```bash
LD_LIBRARY_PATH=/app/x64 dotnet OCR.dll
```

---

## Why LD_LIBRARY_PATH Is Required

The NuGet package `Tesseract` uses `InteropDotNet`, which relies on Linux dynamic linking mechanisms (`dlopen`).

Although native libraries are extracted at runtime, the Linux loader must know where to resolve them before the process starts.

Because of this:

```text
Environment.SetEnvironmentVariable("LD_LIBRARY_PATH", ...)
```

inside the application is insufficient.

The environment variable must be defined externally.

---

## Azure App Service Linux

### App Settings

For Azure App Service Linux:

```text
LD_LIBRARY_PATH=/home/site/wwwroot/x64
```

---

### Azure CLI

```bash
az webapp config appsettings set \
  --resource-group <resource-group> \
  --name <app-name> \
  --settings LD_LIBRARY_PATH=/home/site/wwwroot/x64
```

---

## Resource Extraction

Embedded resources are extracted only if the destination file does not already exist or is empty.

Extraction process:

- Creates directories automatically
- Writes files to disk
- Applies executable permissions on Linux

---

## OCR Execution Flow

1. Extract native libraries
2. Extract `traineddata`
3. Extract sample image
4. Load image into memory
5. Initialize `TesseractEngine`
6. Execute OCR
7. Output recognized text

---

## Supported Languages

Currently included:

- English (`eng`)

Additional languages can be added by embedding more `.traineddata` files.

Example:

```text
spa.traineddata
fra.traineddata
deu.traineddata
```

And initializing:

```csharp
new TesseractEngine(path, "eng+spa", EngineMode.Default);
```

---

## Important Technical Notes

### Linux Native Dependency Resolution

Native dependency chains were resolved manually using:

```bash
ldd <library>
```

Dependencies required:

- libpng
- libjpeg
- libtiff
- libgomp
- libdl

---

### InteropDotNet Behavior

The Tesseract NuGet package uses `InteropDotNet`, which:

- expects platform-specific library names
- relies on Linux loader behavior
- searches native libraries using `LD_LIBRARY_PATH`

This required:

- exact native filenames
- `x64` directory structure
- preconfigured environment variables

---

## Validated Scenarios

Successfully validated:

- Windows execution
- Dev Container execution with .NET 10 SDK & Azure Linux 3.0
- Native dependency extraction
- Embedded resource loading
- OCR execution

---

## Example Output

```text
Hello
World!!
```

---

## License

This PoC is intended for testing and compatibility validation purposes.
