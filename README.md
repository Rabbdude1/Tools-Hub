# ToolsHub

A modular, plugin-driven web utility hub powered by an **ASP.NET Core (C#)** backend and a **Vanilla JS** dynamic frontend. Every tool lives in its own isolated folder and is automatically discovered, listed, and rendered from its `manifest.json`.

---

## Security & Sandboxing

All tools run inside a **strict sandbox**:
* **Folder Isolation:** C# tools are locked to their own directory (`Tools/<your-tool-id>/`). Direct access to `System.IO`, `System.Net`, processes, environment variables, and reflection is blocked at compile time.
* **Safe File Access:** Tools may only read or write files inside their own folder using `context.ReadToolFile("file.txt")`, `context.ReadToolBytes("file.bin")`, and `context.WriteToolFile("file.txt", content)`.
* **Pull Request Rules:**
    * **Minimal External Permissions:** Tools cannot access external files, folders, or APIs by default. If your tool requires any external permissions or dependencies to function, **you must explicitly state what permissions you need and why in your Pull Request description**. Keep in mind that **the more external permissions, dependencies, or core changes your PR introduces, the less likely it is to be approved**. Self-contained tools have the highest chance of being merged quickly.
    * **Complete Metadata & Assets:** Make sure your `manifest.json` includes a proper **icon**, **banner**, and clear **description**. PRs missing an icon, banner, or required manifest fields are unlikely to be approved until those assets are added.
    * **Custom Input/Output Types:** You are welcome to add **new input types** or **new output/preview renderers** if existing ones don't fit your tool, **provided you explicitly specify the new input/output types and their schema in your Pull Request description**.
    * **Do not edit `Tools/FeaturedTools.json`:** Featured tools on the homepage are curated by repository admins only. Any Pull Request that modifies `Tools/FeaturedTools.json` will be blocked or asked to revert that change.

---

## How to Create a New Tool

To add a tool, create a new subfolder inside `Tools/` using a URL-friendly `kebab-case` name (e.g., `Tools/word-reverser/`).

### 1. Folder Structure
```text
Tools/
└── your-tool-id/
    ├── manifest.json      # Required: Tool metadata, UI inputs, and runtime config
    ├── Processor.cs       # Required if runtime is "csharp" (default)
    └── Processor.js       # Required if runtime is "js"
```

### 2. Configure `manifest.json`
Create a `manifest.json` file inside your tool folder. The homepage grid and tool input form are generated automatically from this file:

```json
{
  "id": "your-tool-id",
  "name": "Your Tool Name",
  "category": "Text Utilities",
  "description": "A short summary of what your tool does.",
  "icon": "https://placehold.co",
  "banner": "https://placehold.co",
  "runtime": "csharp",
  "entrypoint": "Processor.cs",
  "inputs": [
    {
      "name": "text",
      "label": "Input Text",
      "type": "textarea",
      "placeholder": "Enter text here..."
    }
  ]
}
```

### 3. Write Your Tool Logic

#### Option A: C# Backend (`Processor.cs`)
Import `using ToolsHub.API;` and define a `public class Processor` containing a `public ToolResult Execute(ToolContext context)` method.
* **Important:** Do **not** wrap `Processor.cs` in a `namespace` declaration (the C# script runner compiles tools at the top level and will reject `namespace` blocks).
* **Code Style:** Please use explicit types rather than `var` in C# tool submissions.
* **Form values** arrive in `context.Inputs["<name>"]` (as strings—parse `int`, `float`, or `bool` as needed).
* **Uploaded files** arrive in `context.Files["<name>"]` as an `UploadedToolFile` with `.FileName`, `.MimeType`, and `.Bytes` (`byte[]`).

**Returning Text Output:**
```csharp
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        string input = context.Inputs.GetValueOrDefault("text", "");
        string reversed = new string(input.Reverse().ToArray());

        return ToolResult.FromText($"Result: {reversed}");
    }
}
```

**Handling an Uploaded File & Returning a Live Preview:**
Setting `preview: true` automatically embeds an inline preview (e.g., an embedded PDF viewer or image preview) alongside a download button:
```csharp
using ToolsHub.API;

public class Processor
{
    public ToolResult Execute(ToolContext context)
    {
        if (!context.Files.TryGetValue("document", out UploadedToolFile? uploaded))
            return ToolResult.FromText("Please upload a file first.");

        return ToolResult.FromFile(
            bytes: uploaded.Bytes,
            fileName: "processed_" + uploaded.FileName,
            mimeType: uploaded.MimeType,
            preview: true,
            message: $"Processed {uploaded.FileName} ({uploaded.Bytes.Length} bytes)."
        );
    }
}
```

#### Option B: Browser JavaScript (`Processor.js`)
If `"runtime": "js"` is set in your manifest, export an `execute(inputs)` function. Form values are passed as properties on `inputs` (uploaded files are passed as standard browser `File` objects).

**Returning Text Output:**
```javascript
export function execute(inputs) {
    const input = inputs.text || "";
    return `Result: ${input.split("").reverse().join("")}`;
}
```

**Returning a File & Live Preview:**
```javascript
export function execute(inputs) {
    const blob = new Blob([inputs.text || ""], { type: "text/plain" });
    return {
        output: "File generated successfully.",
        file: {
            url: URL.createObjectURL(blob),
            fileName: "output.txt",
            mimeType: "text/plain",
            preview: true
        }
    };
}
```

### 4. Extending Input & Output Types
If your tool needs a UI input or output preview type not listed in the Manifest Reference below:
1. **Inputs:** Register a new renderer in `wwwroot/js/inputs.js` (via `registerInputType(...)`) and, if needed, a normalizer in `Services/ToolInputParser.cs`.
2. **Outputs / Previews:** Register a new preview renderer in `wwwroot/js/outputs.js` (via `registerPreviewRenderer(...)`).
3. **PR Requirement:** Clearly specify any newly added input or output types—including their manifest properties and expected data format—in your Pull Request description.

### 5. Testing & Dev Mode
1. Run `dotnet run` in the root folder (or hit **Run** in Rider) and verify your tool appears on the homepage and executes cleanly.
2. **Dev Mode:** Open your browser's Developer Tools console (`F12`) and run `devMode()` to toggle Dev Mode on or off. Dev Mode reveals the tool's runtime badge (`CSHARP` / `JS`) and an on-page **Dev Console** showing request payloads, execution times, and detailed compiler/runtime errors.

### 6. Submit a Pull Request
1. Open a Pull Request containing only your new `Tools/<your-tool-id>/` folder (plus any modular input/output extensions). Do **not** modify `Tools/FeaturedTools.json`.
2. Ensure your tool includes a valid **icon**, **banner**, and **description** in `manifest.json`.
3. Clearly list in your PR description:
    * Any **external permissions or dependencies** required (or *"None"* — keep external requests minimal for the best chance of approval).
    * Any **new input or output types** added to the core platform (or *"None"*).

---

## Manifest Reference (`manifest.json`)

### Top-Level Properties

| Field         | Required | Description                                                                                                                                           |
|:--------------|:---------|:------------------------------------------------------------------------------------------------------------------------------------------------------|
| `id`          | Yes      | Unique URL slug matching your folder name (e.g., `"char-counter"`).                                                                                   |
| `name`        | Yes      | Display title shown on the homepage card and tool page.                                                                                               |
| `category`    | No       | Groups your tool under a filter tab on the homepage (defaults to `"General"`).                                                                        |
| `description` | Yes      | Short summary shown below the tool name.                                                                                                              |
| `icon`        | Yes      | URL or `/tools-assets/<id>/icon.png` path for the square card icon.                                                                                   |
| `banner`      | Yes      | URL or `/tools-assets/<id>/banner.png` path for the header banner on the tool page.                                                                   |
| `runtime`     | No       | `"csharp"` (default if omitted) or `"js"`.                                                                                                            |
| `entrypoint`  | No       | Starting file name inside your tool folder. Defaults to `"Processor.cs"` (or `"Processor.js"` for JS). May be renamed during PR merge if appropriate. |
| `inputs`      | Yes      | Array of input objects that auto-generate the tool's UI form.                                                                                         |

### Input Object Properties (`inputs[]`)

Each entry in the `"inputs"` array creates one form control:

| Field         | Required | Description                                                                                       |
|:--------------|:---------|:--------------------------------------------------------------------------------------------------|
| `name`        | Yes      | Key used to look up the value in `context.Inputs` / `context.Files` (C#) or `inputs.<name>` (JS). |
| `label`       | Yes      | Text label displayed next to or above the input control.                                          |
| `type`        | No       | Control type (see supported types below; defaults to `"text"`).                                   |
| `placeholder` | No       | Faint hint text shown inside text/number fields.                                                  |
| `default`     | No       | Initial value (e.g., `10`, `1.5`, `true`, or `"Option A"`).                                       |
| `min` / `max` | No       | Minimum and maximum bounds for `"int"`, `"float"`, and `"slider"` inputs.                         |
| `step`        | No       | Increment size for spinner arrows and sliders (e.g., `1`, `0.01`, `5`).                           |
| `options`     | No       | Array of strings for `"select"` dropdown menus (e.g., `["PDF", "PNG", "JPG"]`).                   |
| `accept`      | No       | Allowed file extensions or MIME types for `"file"` uploads (e.g., `".pdf,.png,.txt"`).            |

### Supported Input Types (`type`)

* **`"text"`**: Single-line text box.
* **`"textarea"`**: Multi-line text area.
* **`"int"`**: Whole-number box with up/down spinner arrows; blocks letters, symbols, and decimal points.
* **`"float"`**: Decimal-number box with up/down spinner arrows; allows digits, a single decimal point `.`, and `-`.
* **`"slider"`**: Interactive range slider with a live numeric value readout.
* **`"select"`**: Dropdown menu populated from the `"options"` array.
* **`"checkbox"`**: Boolean toggle switch (passes `"true"` or `"false"` in C#, or `true`/`false` in JS).
* **`"file"`**: File upload picker (passes an `UploadedToolFile` into `context.Files["<name>"]` in C#, or a browser `File` object in JS).

### Supported Output & Preview Types (`ToolResult`)

* **Text Output (`ToolResult.FromText`)**: Renders formatted text inside the result box.
* **File & Preview Output (`ToolResult.FromFile`)**: Generates a download button and—when `preview: true`—renders an inline viewer for **images** (`image/*`), **PDFs** (`application/pdf`), **HTML** (`text/html`), **audio** (`audio/*`), **video** (`video/*`), and **plain text / JSON** (`text/*`, `application/json`).
