import { setupHomePage } from './js/home.js';
import { createInputGroup } from './js/inputs.js';
import { executeTool } from './js/executor.js';
import { initDevMode, devLog } from './js/devmode.js';

initDevMode();

async function init() {
    if (document.getElementById('view-home')) {
        setupNavigation();
    }

    try {
        const toolsRes = await fetch('/api/tools');
        const allTools = await toolsRes.json();

        let featuredIds = [];
        try {
            const featuredRes = await fetch('/api/featured');
            if (featuredRes.ok) featuredIds = await featuredRes.json();
        } catch (err) {
            devLog('Could not load /api/featured, using default featured tools.');
        }

        if (document.getElementById('tools-grid')) {
            setupHomePage(allTools, featuredIds);
        } else if (document.getElementById('tool-container')) {
            const params = new URLSearchParams(window.location.search);
            const tool = allTools.find(t => t.id === params.get('id'));
            if (tool) renderToolPage(tool);
        }
    } catch (err) {
        devLog(`Failed to load tools: ${err.message}`);
    }
}

function setupNavigation() {
    const views = {
        home: document.getElementById('view-home'),
        tools: document.getElementById('view-tools'),
        about: document.getElementById('view-about')
    };

    function switchTab(tabName) {
        const target = views[tabName] ? tabName : 'home';

        Object.entries(views).forEach(([name, el]) => {
            if (el) el.hidden = name !== target;
        });

        document.querySelectorAll('.nav-link').forEach(link => {
            link.classList.toggle('active', link.dataset.nav === target);
        });

        history.replaceState(null, '', `#${target}`);
    }

    document.addEventListener('click', (e) => {
        const navTarget = e.target.closest('[data-nav]');
        if (!navTarget) return;
        e.preventDefault();
        switchTab(navTarget.dataset.nav);
    });

    const tryBtn = document.getElementById('try-tools-btn');
    if (tryBtn) {
        tryBtn.addEventListener('click', () => switchTab('tools'));
    }

    const initialHash = window.location.hash.replace('#', '');
    switchTab(initialHash || 'home');
}

function renderToolPage(tool) {
    const runtime = (tool.runtime || 'csharp').toLowerCase();
    const hasOutput = tool.output !== false;

    document.title = tool.name;
    document.getElementById('tool-name').textContent = tool.name;

    const authorEl = document.getElementById('tool-author');
    if (authorEl) {
        if (tool.author) {
            authorEl.textContent = `By ${tool.author}`;
            authorEl.hidden = false;
        } else {
            authorEl.hidden = true;
        }
    }

    document.getElementById('tool-desc').textContent = tool.description;
    document.getElementById('tool-icon').src = tool.icon;

    const banner = document.getElementById('tool-banner');
    if (tool.banner) {
        banner.src = tool.banner;
    } else {
        banner.hidden = true;
    }

    document.getElementById('tool-badge').textContent = `Runtime: ${runtime.toUpperCase()}`;
    devLog(`Loaded tool "${tool.name}" (${tool.id})`, {
        runtime,
        hasOutput,
        entrypoint: tool.entrypoint || (runtime === 'js' ? 'Processor.js' : runtime === 'python' ? 'Processor.py' : 'Processor.cs')
    });

    const form = document.getElementById('tool-form');
    (tool.inputs || []).forEach(input => {
        form.appendChild(createInputGroup(input));
    });

    const resultSection = document.getElementById('tool-result-section');

    if (hasOutput) {
        const btn = document.createElement('button');
        btn.type = 'submit';
        btn.textContent = 'Run Tool';
        form.appendChild(btn);

        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            await executeTool(tool, runtime, form);
        });
    } else {
        if (resultSection) resultSection.hidden = true;
        form.addEventListener('submit', (e) => {
            e.preventDefault();
        });
    }
}

init();
