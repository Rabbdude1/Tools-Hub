const inputRenderers = {
    checkbox(input) {
        const group = document.createElement('div');
        group.className = 'field-group checkbox-row';

        const checkbox = document.createElement('input');
        checkbox.type = 'checkbox';
        checkbox.name = input.name;
        checkbox.id = `input-${input.name}`;
        checkbox.checked = Boolean(input.default);

        const label = document.createElement('label');
        label.htmlFor = checkbox.id;
        label.textContent = input.label;

        group.append(checkbox, label);
        return group;
    },

    textarea(input) {
        const area = document.createElement('textarea');
        area.id = `input-${input.name}`;
        area.name = input.name;
        area.placeholder = input.placeholder || '';
        if (input.default !== undefined) area.value = input.default;
        return wrapWithLabel(input, area);
    },

    int(input) {
        return createNumberControl(input, false);
    },

    float(input) {
        return createNumberControl(input, true);
    },

    slider(input) {
        const row = document.createElement('div');
        row.className = 'slider-row';

        const range = document.createElement('input');
        range.type = 'range';
        range.id = `input-${input.name}`;
        range.name = input.name;
        range.min = input.min ?? 0;
        range.max = input.max ?? 100;
        range.step = input.step ?? 1;
        range.value = input.default ?? range.min;

        const readout = document.createElement('span');
        readout.className = 'slider-val';
        readout.textContent = range.value;

        range.addEventListener('input', () => {
            readout.textContent = range.value;
        });

        row.append(range, readout);
        return wrapWithLabel(input, row);
    },

    select(input) {
        const select = document.createElement('select');
        select.id = `input-${input.name}`;
        select.name = input.name;

        (input.options || []).forEach(opt => {
            const option = document.createElement('option');
            option.value = opt;
            option.textContent = opt;
            if (input.default === opt) option.selected = true;
            select.appendChild(option);
        });

        return wrapWithLabel(input, select);
    },

    file(input) {
        const fileInput = document.createElement('input');
        fileInput.type = 'file';
        fileInput.id = `input-${input.name}`;
        fileInput.name = input.name;
        if (input.accept) fileInput.accept = input.accept;
        return wrapWithLabel(input, fileInput);
    },

    text(input) {
        const textInput = document.createElement('input');
        textInput.type = 'text';
        textInput.id = `input-${input.name}`;
        textInput.name = input.name;
        textInput.placeholder = input.placeholder || '';
        if (input.default !== undefined) textInput.value = input.default;
        return wrapWithLabel(input, textInput);
    },

    color(input) {
        const container = document.createElement('div');
        container.className = 'hsv-picker';

        // Hidden input so executor.js reads form.querySelector('[name="..."]').value as HEX
        const hiddenInput = document.createElement('input');
        hiddenInput.type = 'hidden';
        hiddenInput.id = `input-${input.name}`;
        hiddenInput.name = input.name;

        const initialHsv = hexToHsv(input.default || '#0066cc');
        let hue = initialHsv.h;
        let sat = initialHsv.s;
        let val = initialHsv.v;

        // Top row: Saturation/Brightness square + Vertical Hue bar
        const visualRow = document.createElement('div');
        visualRow.className = 'hsv-visual-row';

        const sbBox = document.createElement('div');
        sbBox.className = 'hsv-sb-box';
        const sbCursor = document.createElement('div');
        sbCursor.className = 'hsv-sb-cursor';
        sbBox.appendChild(sbCursor);

        const hueBar = document.createElement('div');
        hueBar.className = 'hsv-hue-bar';
        const hueThumb = document.createElement('div');
        hueThumb.className = 'hsv-hue-thumb';
        hueBar.appendChild(hueThumb);

        visualRow.append(sbBox, hueBar);

        // Bottom readout row: Live swatch + HEX text input
        const readoutRow = document.createElement('div');
        readoutRow.className = 'hsv-readout-row';

        const previewSwatch = document.createElement('div');
        previewSwatch.className = 'hsv-preview-swatch';

        const hexField = document.createElement('input');
        hexField.type = 'text';
        hexField.className = 'hsv-hex-input';
        hexField.maxLength = 7;

        readoutRow.append(previewSwatch, hexField);
        container.append(hiddenInput, visualRow, readoutRow);

        function syncUI(fromHexInput = false) {
            const hex = hsvToHex(hue, sat, val);
            hiddenInput.value = hex;
            previewSwatch.style.backgroundColor = hex;
            if (!fromHexInput) hexField.value = hex;

            sbBox.style.backgroundColor = `hsl(${Math.round(hue)}, 100%, 50%)`;
            sbCursor.style.left = `${sat * 100}%`;
            sbCursor.style.top = `${(1 - val) * 100}%`;
            hueThumb.style.top = `${(hue / 360) * 100}%`;
        }

        function handleSbMove(clientX, clientY) {
            const rect = sbBox.getBoundingClientRect();
            sat = Math.min(1, Math.max(0, (clientX - rect.left) / rect.width));
            val = Math.min(1, Math.max(0, 1 - (clientY - rect.top) / rect.height));
            syncUI();
        }

        function handleHueMove(clientY) {
            const rect = hueBar.getBoundingClientRect();
            const ratio = Math.min(1, Math.max(0, (clientY - rect.top) / rect.height));
            hue = ratio * 360;
            syncUI();
        }

        function attachDrag(el, moveFn) {
            el.addEventListener('pointerdown', (e) => {
                e.preventDefault();
                el.setPointerCapture(e.pointerId);
                moveFn(e.clientX, e.clientY);

                const onMove = (ev) => moveFn(ev.clientX, ev.clientY);
                const onUp = () => {
                    el.removeEventListener('pointermove', onMove);
                    el.removeEventListener('pointerup', onUp);
                };
                el.addEventListener('pointermove', onMove);
                el.addEventListener('pointerup', onUp);
            });
        }

        attachDrag(sbBox, (x, y) => handleSbMove(x, y));
        attachDrag(hueBar, (_, y) => handleHueMove(y));

        hexField.addEventListener('input', () => {
            const raw = hexField.value.trim();
            if (/^#?[0-9a-fA-F]{6}$/.test(raw)) {
                const parsed = hexToHsv(raw.startsWith('#') ? raw : `#${raw}`);
                hue = parsed.h;
                sat = parsed.s;
                val = parsed.v;
                syncUI(true);
            }
        });

        syncUI();
        return wrapWithLabel(input, container);
    },

};

export function registerInputType(typeName, rendererFn) {
    inputRenderers[typeName.toLowerCase()] = rendererFn;
}

export function createInputGroup(input) {
    const type = (input.type || 'text').toLowerCase();
    const renderer = inputRenderers[type] || inputRenderers.text;
    return renderer(input);
}

function wrapWithLabel(input, controlEl) {
    const group = document.createElement('div');
    group.className = 'field-group';
    const label = document.createElement('label');
    label.textContent = input.label;
    label.htmlFor = `input-${input.name}`;
    group.append(label, controlEl);
    return group;
}

function createNumberControl(input, allowDecimal) {
    const numInput = document.createElement('input');
    numInput.type = 'number';
    numInput.id = `input-${input.name}`;
    numInput.name = input.name;
    numInput.placeholder = input.placeholder || '';
    numInput.step = input.step !== undefined ? input.step : (allowDecimal ? 'any' : '1');
    if (input.min !== undefined) numInput.min = input.min;
    if (input.max !== undefined) numInput.max = input.max;
    if (input.default !== undefined) numInput.value = input.default;

    enforceStrictNumberInput(numInput, allowDecimal);
    return wrapWithLabel(input, numInput);
}

function enforceStrictNumberInput(el, allowDecimal) {
    el.addEventListener('keydown', (e) => {
        const allowedKeys = [
            'Backspace', 'Delete', 'Tab', 'Escape', 'Enter',
            'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End'
        ];
        if (allowedKeys.includes(e.key) || e.ctrlKey || e.metaKey) return;
        if (e.key >= '0' && e.key <= '9') return;
        if (e.key === '-' && el.selectionStart === 0 && !el.value.includes('-')) return;
        if (allowDecimal && e.key === '.' && !el.value.includes('.')) return;
        e.preventDefault();
    });

    el.addEventListener('input', () => {
        let cleaned = allowDecimal
            ? el.value.replace(/[^0-9.-]/g, '')
            : el.value.replace(/[^0-9-]/g, '');
        cleaned = cleaned.replace(/(?!^)-/g, '');
        if (allowDecimal) {
            const parts = cleaned.split('.');
            if (parts.length > 2) cleaned = parts[0] + '.' + parts.slice(1).join('');
        }
        if (el.value !== cleaned) el.value = cleaned;
    });
}

function hsvToHex(h, s, v) {
    const c = v * s;
    const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
    const m = v - c;
    let r = 0, g = 0, b = 0;

    if (h < 60) [r, g, b] = [c, x, 0];
    else if (h < 120) [r, g, b] = [x, c, 0];
    else if (h < 180) [r, g, b] = [0, c, x];
    else if (h < 240) [r, g, b] = [0, x, c];
    else if (h < 300) [r, g, b] = [x, 0, c];
    else [r, g, b] = [c, 0, x];

    const toHex = (n) => Math.round((n + m) * 255).toString(16).padStart(2, '0').toUpperCase();
    return `#${toHex(r)}${toHex(g)}${toHex(b)}`;
}

function hexToHsv(hex) {
    const clean = hex.replace('#', '');
    const r = parseInt(clean.substring(0, 2), 16) / 255;
    const g = parseInt(clean.substring(2, 4), 16) / 255;
    const b = parseInt(clean.substring(4, 6), 16) / 255;

    const max = Math.max(r, g, b);
    const min = Math.min(r, g, b);
    const d = max - min;

    let h = 0;
    if (d !== 0) {
        if (max === r) h = 60 * (((g - b) / d) % 6);
        else if (max === g) h = 60 * ((b - r) / d + 2);
        else h = 60 * ((r - g) / d + 4);
    }
    if (h < 0) h += 360;

    const s = max === 0 ? 0 : d / max;
    return { h, s, v: max };
}
