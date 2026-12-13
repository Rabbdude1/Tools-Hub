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
    }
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
