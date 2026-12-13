const STORAGE_KEY = 'toolshub_dev_mode';

export function isDevMode() {
    return localStorage.getItem(STORAGE_KEY) === 'true';
}

export function initDevMode() {
    window.devMode = (forceState) => {
        const nextState = typeof forceState === 'boolean' ? forceState : !isDevMode();
        localStorage.setItem(STORAGE_KEY, nextState ? 'true' : 'false');
        applyDevModeUI();
        console.log(`[ToolsHub] Dev Mode: ${nextState ? 'ON' : 'OFF'}`);
        return nextState;
    };

    const clearBtn = document.getElementById('clear-console-btn');
    if (clearBtn) {
        clearBtn.addEventListener('click', () => {
            const logs = document.getElementById('dev-console-logs');
            if (logs) logs.textContent = '';
        });
    }

    applyDevModeUI();
}

export function applyDevModeUI() {
    const dev = isDevMode();

    const badge = document.getElementById('tool-badge');
    if (badge) badge.hidden = !dev;

    const consoleBox = document.getElementById('dev-console');
    if (consoleBox) consoleBox.hidden = !dev;
}

export function devLog(message, data = null) {
    const time = new Date().toLocaleTimeString();
    const line = data !== null
        ? `[${time}] ${message}\n${JSON.stringify(data, null, 2)}`
        : `[${time}] ${message}`;

    if (isDevMode()) {
        console.log(`[ToolsHub] ${message}`, data ?? '');
    }

    const logs = document.getElementById('dev-console-logs');
    if (logs) {
        logs.textContent += (logs.textContent ? '\n\n' : '') + line;
        logs.scrollTop = logs.scrollHeight;
    }
}
