import { devLog, isDevMode } from './devmode.js';
import { renderFileOutput } from './outputs.js';

export async function executeTool(tool, runtime, form) {
    const resultSection = document.getElementById('tool-result-section');
    const resultBox = document.getElementById('tool-result');
    const fileOutput = document.getElementById('tool-file-output');

    resultSection.hidden = false;
    resultBox.classList.remove('error-box');
    resultBox.textContent = 'Processing...';
    fileOutput.hidden = true;
    fileOutput.innerHTML = '';

    const startTime = performance.now();
    devLog(`Executing "${tool.id}" on ${runtime.toUpperCase()}...`);

    try {
        if (runtime === 'js') {
            await runJsTool(tool, form, resultBox, fileOutput);
        } else {
            await runCSharpTool(tool, form, resultBox, fileOutput);
        }
        const elapsed = (performance.now() - startTime).toFixed(1);
        devLog(`Completed in ${elapsed} ms`);
    } catch (err) {
        devLog(`ERROR: ${err.message}`);
        resultBox.classList.add('error-box');
        resultBox.textContent = isDevMode()
            ? 'Execution failed — see Dev Console below.'
            : 'Something went wrong while running this tool.';
    }
}

async function runJsTool(tool, form, resultBox, fileOutput) {
    const jsInputs = {};
    for (const inputDef of (tool.inputs || [])) {
        const el = form.querySelector(`[name="${CSS.escape(inputDef.name)}"]`);
        if (!el) continue;

        if (inputDef.type === 'checkbox') {
            jsInputs[inputDef.name] = el.checked;
        } else if (inputDef.type === 'file') {
            jsInputs[inputDef.name] = el.files[0] || null;
        } else if (inputDef.type === 'int') {
            jsInputs[inputDef.name] = el.value === '' ? null : parseInt(el.value, 10);
        } else if (inputDef.type === 'float' || inputDef.type === 'slider') {
            jsInputs[inputDef.name] = el.value === '' ? null : parseFloat(el.value);
        } else {
            jsInputs[inputDef.name] = el.value;
        }
    }

    devLog('JS Inputs:', jsInputs);

    const entrypoint = tool.entrypoint || 'Processor.js';
    const module = await import(`/tools-assets/${tool.id}/${entrypoint}`);
    const res = await module.execute(jsInputs);

    devLog('JS Raw Output:', res);

    if (typeof res === 'string') {
        resultBox.textContent = res;
    } else {
        resultBox.textContent = res.output || '';
        if (res.file) renderFileOutput(res.file, fileOutput);
    }
}

async function runCSharpTool(tool, form, resultBox, fileOutput) {
    const inputs = {};
    const files = {};

    for (const inputDef of (tool.inputs || [])) {
        const el = form.querySelector(`[name="${CSS.escape(inputDef.name)}"]`);
        if (!el) continue;

        if (inputDef.type === 'checkbox') {
            inputs[inputDef.name] = el.checked ? 'true' : 'false';
        } else if (inputDef.type === 'file') {
            const file = el.files[0];
            if (file) {
                files[inputDef.name] = {
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    base64Data: await fileToBase64(file)
                };
            }
        } else {
            inputs[inputDef.name] = el.value;
        }
    }

    devLog('C# Request Payload:', { inputs, fileKeys: Object.keys(files) });

    const response = await fetch(`/api/execute/${tool.id}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ inputs, files })
    });

    const data = await response.json();
    devLog('C# Server Response:', data);

    if (!response.ok || data.error) {
        throw new Error(data.error || `HTTP ${response.status}`);
    }

    resultBox.textContent = data.output || '';
    if (data.file) renderFileOutput(data.file, fileOutput);
}

function fileToBase64(file) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => {
            const base64 = reader.result.split(',')[1] || '';
            resolve(base64);
        };
        reader.onerror = reject;
        reader.readAsDataURL(file);
    });
}
