import csv
import io
import json

def execute(context):
    raw_csv = ""
    output_name = "converted.json"

    if "file" in context.files and context.files["file"].bytes:
        uploaded = context.files["file"]
        raw_csv = uploaded.bytes.decode("utf-8-sig", errors="replace")
        base_name = uploaded.file_name.rsplit(".", 1)[0]
        output_name = f"{base_name}.json"
    else:
        raw_csv = context.inputs.get("csvText", "")

    if not raw_csv.strip():
        return ToolResult.from_text("Please upload a CSV file or paste CSV text to convert.")

    delim_choice = context.inputs.get("delimiter", "Comma (,)")
    delimiter = ";" if "Semicolon" in delim_choice else ("\t" if "Tab" in delim_choice else ",")

    reader = csv.DictReader(io.StringIO(raw_csv.strip()), delimiter=delimiter)
    rows = list(reader)

    if not rows:
        return ToolResult.from_text("No data rows found in the CSV input.")

    json_output = json.dumps(rows, indent=2, ensure_ascii=False)

    return ToolResult.from_file(
        data_bytes=json_output.encode("utf-8"),
        file_name=output_name,
        mime_type="application/json",
        preview=True,
        message=f"Converted {len(rows)} row(s) to JSON."
    )
