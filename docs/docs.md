# ToolsHub Technical Documentation

Welcome to the complete technical documentation for **ToolsHub**—a modular, plugin-driven web utility platform built on **ASP.NET Core (.NET 8)** and **Vanilla ES6 JavaScript**.

---

## Table of Contents
1. [Architecture Overview](#1-architecture-overview)
2. [Project Directory Structure](#2-project-directory-structure)
3. [Execution Lifecycle & API Endpoints](#3-execution-lifecycle--api-endpoints)
4. [Tool Plugin Anatomy & `manifest.json` Schema](#4-tool-plugin-anatomy--manifestjson-schema)
5. [Built-In UI Input Types](#5-built-in-ui-input-types)
6. [Output Types & Live Media Previews](#6-output-types--live-media-previews)
7. [Runtime Developer Guides (C#, Python, JavaScript)](#7-runtime-developer-guides-c-python-javascript)
8. [Security & Sandbox Architecture](#8-security--sandbox-architecture)
9. [Extending the Core Platform](#9-extending-the-core-platform)
10. [Dev Mode & Troubleshooting](#10-dev-mode--troubleshooting)
11. [Contributing & Repository Governance](#11-contributing--repository-governance)

---

## 1. Architecture Overview

ToolsHub separates **platform infrastructure** (routing, UI generation, file streaming, and sandboxing) from **individual tools** (self-contained plugins inside `Tools/<tool-id>/`).

* **Zero Hardcoded Tool Pages:** The frontend dynamically renders both the homepage catalog (`index.html`) and every individual tool workspace (`tool.html?id=<tool-id>`) from JSON metadata served by `/api/tools`.
* **Tri-Runtime Execution:** Each tool declares its own runtime in `manifest.json`:
    * **`csharp` (Default):** Compiled in-memory using the Roslyn C# Scripting Engine (`Microsoft.CodeAnalysis.CSharp.Scripting`) with AST syntax validation.
    * **`python`:** Executed in an isolated subprocess (`python -I`) via `PythonSandboxService` with AST import/call validation and a 5-second timeout.
    * **`js`:** Dynamically imported as an ES6 module directly inside the user's browser (`wwwroot/js/executor.js`).

---

## 2. Project Directory Structure

```text
ToolsHub/
├── Program.cs                        # ASP.NET Core entry point, static file rules, & API routes
├── ToolsHub.csproj                   # .NET 8 project file & NuGet dependencies
├── README.md                         # Quick start & contributor overview
├── docs.md                           # Full technical reference (this file)
├── .github/
│   ├── CODEOWNERS                    # Locks FeaturedTools.json & governance files to repo owners
│   └── PULL_REQUEST_TEMPLATE.md      # Standardized PR submission checklist
├── API/
│   └── ToolModels.cs                 # Shared C# models (ToolContext, ToolResult, ToolFile, etc.)
├── Services/
│   ├── ToolDiscoveryService.cs       # Scans Tools/*/manifest.json & FeaturedTools.json
│   ├── ToolInputParser.cs            # Validates & normalizes incoming form inputs
│   ├── ToolSandboxService.cs         # Roslyn C# compiler, AST security walker, & runner
│   └── PythonSandboxService.cs       # Isolated Python subprocess runner & AST validator
├── Tools/
│   ├── FeaturedTools.json            # Admin-curated array of tool IDs shown on the Home view
│   └── <tool-id>/                    # Individual self-contained tool plugin folders
│       ├── manifest.json             # Tool metadata, UI form schema, & runtime configuration
│       ├── icon.svg                  # Square icon displayed on catalog cards
│       ├── banner.svg                # Wide header banner displayed on the tool page
│       └── Processor.cs|.py|.js      # Tool execution entrypoint
└── wwwroot/
    ├── index.html                    # Single-page Home, All Tools, & About views
    ├── tool.html                     # Dynamic tool execution workspace
    ├── style.css                     # Global responsive styling & custom widget CSS
    ├── app.js                        # Client-side router, navigation, & tool bootstrapper
    └── js/
        ├── home.js                   # Featured grid, "See More" tile, search, & category filters
        ├── inputs.js                 # Dynamic form builder & custom HSV colour picker widget
        ├── executor.js               # JS & C#/Python payload serializer, Base64 encoder, & runner
        ├── outputs.js                # Text output, file download builder, & live media previews
        └── devmode.js                # Browser Dev Console toggle & diagnostic logger
```

---

## 3. Execution Lifecycle & API Endpoints

### HTTP Endpoints (`Program.cs`)

| Method | Route | Description |
| :--- | :--- | :--- |
| `GET` | `/api/tools` | Scans all subfolders in `Tools/`, parses each `manifest.json`, and returns a JSON array of all discovered tools. |
| `GET` | `/api/featured` | Reads `Tools/FeaturedTools.json` and returns the ordered list of featured tool IDs for the Home view. |
| `POST` | `/api/execute/{toolId}` | Accepts a `ToolExecutionRequest` JSON payload (`inputs` + Base64 `files`), routes to `ToolSandboxService` (`csharp`) or `PythonSandboxService` (`python`), and returns a `ToolResult`. |
| `GET` | `/tools-assets/{*path}` | Serves static assets (`.svg`, `.png`, `.js`, etc.) from `Tools/`, while returning `403 Forbidden` for `.cs` and `.py` source files. |

### Step-by-Step Execution Flow
1. User opens `/tool.html?id=<tool-id>`.
2. `app.js` fetches `/api/tools`, locates the matching manifest, populates the header/banner, and loops over `manifest.inputs` calling `createInputGroup(input)` in `wwwroot/js/inputs.js`.
3. User fills out the form and clicks **Run Tool**.
4. `executor.js` queries each form control using `form.querySelector('[name="..."]')`:
    * **If `runtime === "js"`:** Converts values to native JS types (`number`, `boolean`, `File`), dynamically imports `/tools-assets/<tool-id>/Processor.js`, and calls `execute(jsInputs)`.
    * **If `runtime === "csharp"` or `"python"`:** Converts uploaded files to Base64 strings, sends a `POST` request to `/api/execute/<tool-id>`, runs the sandboxed backend processor, and renders the returned text and/or downloadable file preview.
## 4. Tool Plugin Anatomy & `manifest.json` Schema

Every tool must live in its own `kebab-case` directory inside `Tools/` (e.g., `Tools/csv-to-json/`) and contain a valid `manifest.json`.

### Top-Level Manifest Fields

| Property | Type | Required | Description |
| :--- | :--- | :--- | :--- |
| `id` | `string` | **Yes** | Unique URL slug matching the tool's folder name (`"csv-to-json"`). Overridden automatically by the folder name at discovery time. |
| `name` | `string` | **Yes** | Display title rendered on cards and the tool header. |
| `author` | `string` | No | Creator's name or GitHub handle; rendered in grey italics (`By <author>`) below the tool title when provided. |
| `category` | `string` | No | Category pill label and homepage filter tab (defaults to `"General"`). |
| `description` | `string` | **Yes** | Concise summary displayed on catalog cards and below the tool title. |
| `icon` | `string` | **Yes** | Path to the square icon (`/tools-assets/<id>/icon.svg`). |
| `banner` | `string` | **Yes** | Path to the wide header banner (`/tools-assets/<id>/banner.svg`). |
| `runtime` | `string` | No | Execution engine: `"csharp"` (default), `"python"`, or `"js"`. |
| `entrypoint` | `string` | No | Entry file inside the tool folder. Defaults to `"Processor.cs"`, `"Processor.py"`, or `"Processor.js"`. |
| `inputs` | `array` | **Yes** | Ordered array of input definition objects that generate the tool's form. |

### Input Definition Object (`inputs[]`)

| Property | Type | Required | Applies To | Description |
| :--- | :--- | :--- | :--- | :--- |
| `name` | `string` | **Yes** | All | Key used to retrieve the value in `context.Inputs` / `context.Files` (C#), `context.inputs` / `context.files` (Python), or `inputs.<name>` (JS). |
| `label` | `string` | **Yes** | All | Human-readable label shown above or beside the control. |
| `type` | `string` | No | All | Input widget type (defaults to `"text"`). |
| `placeholder` | `string` | No | `text`, `textarea`, `int`, `float` | Faint hint text displayed when empty. |
| `default` | `any` | No | All | Initial value (`"Hello"`, `12`, `0.5`, `true`, `"#0066cc"`, or option string). |
| `min` | `number` | No | `int`, `float`, `slider` | Minimum allowed numeric value. |
| `max` | `number` | No | `int`, `float`, `slider` | Maximum allowed numeric value. |
| `step` | `number` | No | `int`, `float`, `slider` | Increment step for spinner buttons or slider ticks. |
| `options` | `string[]` | **Yes** (for `select`) | `select` | Dropdown option strings. |
| `accept` | `string` | No | `file` | File extension or MIME filter (e.g., `".csv,.txt,image/*"`). |

---

## 5. Built-In UI Input Types

`wwwroot/js/inputs.js` maps each `type` to a dedicated DOM widget:

1. **`"text"`:** Standard single-line `<input type="text">`.
2. **`"textarea"`:** Vertically resizable `<textarea>` for multi-line strings, JSON, CSV, or HTML.
3. **`"int"`:** Strict integer `<input type="number" step="1">` with keystroke filtering that blocks letters, symbols, and decimal points.
4. **`"float"`:** Strict decimal `<input type="number">` allowing digits, a single `.`, and a leading `-`.
5. **`"slider"`:** HTML `<input type="range">` paired with a live monospace numeric badge (`.slider-val`).
6. **`"color"`:** Custom interactive HSV colour widget featuring a 2D Saturation/Brightness canvas box, a vertical Hue slider bar, a live swatch chip, and a synchronized `#RRGGBB` hex input. Passes the uppercase `#RRGGBB` string.
7. **`"select"`:** `<select>` dropdown populated from `options`.
8. **`"checkbox"`:** Toggle `<input type="checkbox">` (passes `"true"` / `"false"` strings in C# and Python, or `boolean` in JS).
9. **`"file"`:** File picker `<input type="file">` (passes an `UploadedToolFile` object in C# and Python, or a browser `File` object in JS).

---

## 6. Output Types & Live Media Previews

Every tool returns a `ToolResult` containing an optional text message and/or an optional downloadable file attachment (`ToolFile`).

When `preview: true` is set on a file output, `wwwroot/js/outputs.js` automatically inspects `mimeType` and embeds an inline viewer above the download button:

| MIME Type Pattern | Rendered Preview Element |
| :--- | :--- |
| `image/*` (`image/png`, `image/svg+xml`, `image/jpeg`, etc.) | Responsive `<img>` tag (`.preview-img`) |
| `application/pdf` | Embedded `<iframe>` PDF reader (`.preview-frame`) |
| `text/html` | Sandboxed `<iframe>` (`sandbox="allow-scripts"`) live HTML preview |
| `audio/*` (`audio/wav`, `audio/mpeg`, `audio/ogg`) | Native HTML5 `<audio controls>` player |
| `video/*` (`video/mp4`, `video/webm`) | Native HTML5 `<video controls>` player |
| `text/*` or `application/json` | Scrollable monospace `<pre>` code/text viewer (`.preview-text`) |
## 7. Runtime Developer Guides (C#, Python, JavaScript)

### 7.1 C# Runtime (`Processor.cs`)
* **Rules:**
    * Must include `using ToolsHub.API;`.
    * Must declare `public class Processor` with `public ToolResult Execute(ToolContext context)`.
    * **Do not** include a `namespace` declaration (Roslyn executes scripts at top-level scope).
    * Use explicit types instead of `var` per repository coding standards.
* **Context API:**
    * `context.Inputs.GetValueOrDefault("key", "default")` -> `string`
    * `context.Files.TryGetValue("key", out UploadedToolFile? file)` -> `.FileName`, `.MimeType`, `.Bytes` (`byte[]`)
    * `context.ReadToolFile("data.txt")`, `context.ReadToolBytes("data.bin")`, `context.WriteToolFile("out.txt", text)`
* **Result Helpers:**
    * `ToolResult.FromText("Hello")`
    * `ToolResult.FromFile(byte[] bytes, string fileName, string mimeType, bool preview = true, string? message = null)`

### 7.2 Python Runtime (`Processor.py`)
* **Rules:**
    * Must define a top-level `def execute(context):` function.
    * Runs in isolated mode (`python -I`) with a **5-second execution timeout**.
    * Standard safe libraries (`json`, `csv`, `math`, `re`, `hashlib`, `base64`, `datetime`, `io`, `collections`, `itertools`, `statistics`, `uuid`, `random`, etc.) are supported.
* **Context API:**
    * `context.inputs.get("key", "default")` -> `str`
    * `context.files["key"]` -> `UploadedToolFile` with `.file_name`, `.mime_type`, and `.bytes` (`bytes`)
    * `context.read_tool_text("data.txt")`, `context.read_tool_bytes("data.bin")`, `context.write_tool_text("out.txt", text)`
* **Result Helpers (Injected Automatically):**
    * `ToolResult.from_text("Hello")`
    * `ToolResult.from_file(data_bytes, file_name, mime_type="application/octet-stream", preview=False, message="")`

### 7.3 Browser JavaScript Runtime (`Processor.js`)
* **Rules:**
    * Must export `export function execute(inputs)` (can be `async`).
    * Runs entirely client-side inside the user's browser.
* **Inputs & Return Format:**
    * `inputs.<name>` receives native JS types (`string`, `number`, `boolean`, or `File`).
    * Return either a plain `string` or an object `{ output: "...", file: { url, fileName, mimeType, preview } }`.
## 8. Security & Sandbox Architecture

ToolsHub enforces defense-in-depth across all runtimes:

1. **Static Asset Protection (`Program.cs`):** Requests to `/tools-assets/*.cs` and `/tools-assets/*.py` are intercepted and rejected with `403 Forbidden` so backend source logic is never exposed directly as static files.
2. **C# Roslyn Sandbox (`Services/ToolSandboxService.cs`):**
    * Inspects the C# syntax tree (`CSharpSyntaxWalker`) prior to compilation.
    * Blocks forbidden namespaces (`System.IO`, `System.Net`, `System.Diagnostics`, `System.Reflection`, `System.Runtime.InteropServices`, `Microsoft.Win32`), unsafe blocks, and reflection/process APIs.
    * Restricts assembly references strictly to whitelisted safe assemblies.
3. **Python AST & Subprocess Sandbox (`Services/PythonSandboxService.cs`):**
    * Launches Python with `-I` (isolated mode, ignoring `PYTHONPATH` and user site-packages).
    * Parses `Processor.py` with Python's `ast` module and enforces a runtime `__import__` hook to block dangerous modules (`os`, `sys`, `subprocess`, `shutil`, `socket`, `http`, `urllib`, `ctypes`, `importlib`, `pathlib`, `multiprocessing`, `threading`, etc.) as well as `eval`, `exec`, `compile`, and unrestricted `open`.
    * Enforces a hard **5,000 ms** timeout (`process.Kill(entireProcessTree: true)`).
4. **Scoped Tool Storage:** Both `ToolContext` (C#) and `ToolContext` (Python) resolve relative paths against the tool's own directory (`Tools/<tool-id>/`) and throw `UnauthorizedAccessException` / `PermissionError` if any path traverses outside (`..` or rooted paths).

---

## 9. Extending the Core Platform

### Adding a New Input Type
1. Open `wwwroot/js/inputs.js` and add a renderer function to `inputRenderers` (or call `registerInputType('mytype', fn)`).
2. Ensure the rendered control sets `name = input.name` (or updates a hidden `<input name="...">`) so `executor.js` can read `.value`.
3. Document the new input type and its manifest properties in `README.md` and `docs.md`.

### Adding a New Output Preview Renderer
1. Open `wwwroot/js/outputs.js` and register a custom handler via `registerPreviewRenderer(mimePrefix, fn)`.
2. Document the new preview format in `README.md` and `docs.md`.

### Adding a Third-Party NuGet Dependency (C#)
1. Install the package via `dotnet add package <PackageName>`.
2. Open `Services/ToolSandboxService.cs` and add the assembly reference to `.WithReferences(...)` and namespace to `.WithImports(...)`.
3. Explicitly justify the dependency in your Pull Request description.

---

## 10. Dev Mode & Troubleshooting

### Enabling Dev Mode
Open your browser's Developer Tools console (`F12`) on any ToolsHub page and run:
```javascript
devMode()
```
Dev Mode persists in `localStorage` across reloads and displays:
* The tool's active runtime badge (`CSHARP`, `PYTHON`, or `JS`).
* An on-page **Dev Console** logging exact request payloads, execution latency in milliseconds, server responses, and full Roslyn compiler or Python tracebacks.

### Common Issues & Fixes
* **SVG icons or banners show broken image icons:** Verify the root `<svg>` element includes `xmlns="http://www.w3.org/2000/svg"`. Browsers refuse to render standalone `.svg` files loaded via `<img>` without the XML namespace.
* **C# compilation error (`CS0246` / `namespace` error):** Ensure `Processor.cs` does **not** contain a `namespace` block and includes `using ToolsHub.API;` (plus `using System.Text;` if using `StringBuilder`).
* **Python tool fails to start (`Could not start 'python'`):** Ensure Python 3 is installed and available on your system `PATH` (`python` on Windows, `python3` on Linux/macOS). This is because testing should be done locally.

---

## 11. Contributing & Repository Governance

* **Pull Request Template:** All PRs must complete `.github/PULL_REQUEST_TEMPLATE.md`, specifying the Tool ID, Author, Runtime, any external permissions/dependencies, and any custom input/output types.
* **Duplicate Tools:** Check `Tools/` before building a new plugin. Duplicate tools are unlikely to be approved unless they offer a substantial improvement.
* **Protected Files (`.github/CODEOWNERS`):** `Tools/FeaturedTools.json` and `.github/CODEOWNERS` are locked to repository owners—do not modify them in tool PRs.
