let allTools = [];
let featuredIds = [];
let activeCategory = 'All';
let searchQuery = '';

export function setupHomePage(tools, featuredToolIds = []) {
    allTools = tools;
    featuredIds = featuredToolIds;

    renderFeaturedTools();

    const categories = ['All', ...new Set(allTools.map(t => t.category || 'General'))];
    const filterContainer = document.getElementById('category-filters');

    filterContainer.innerHTML = categories.map(cat => `
        <button class="filter-btn ${cat === 'All' ? 'active' : ''}" data-category="${cat}">
            ${cat}
        </button>
    `).join('');

    filterContainer.addEventListener('click', (e) => {
        if (!e.target.classList.contains('filter-btn')) return;
        document.querySelectorAll('.filter-btn').forEach(b => b.classList.remove('active'));
        e.target.classList.add('active');
        activeCategory = e.target.dataset.category;
        renderGrid();
    });

    document.getElementById('search-input').addEventListener('input', (e) => {
        searchQuery = e.target.value.toLowerCase();
        renderGrid();
    });

    renderGrid();
}

function renderFeaturedTools() {
    const featuredGrid = document.getElementById('featured-grid');
    if (!featuredGrid) return;

    let featured = featuredIds
        .map(id => allTools.find(t => t.id === id))
        .filter(Boolean);

    if (featured.length === 0) {
        featured = allTools.slice(0, 3);
    }

    const cardsHtml = featured.map(createToolCardHtml).join('');
    const seeMoreCardHtml = `
        <a href="#tools" class="card see-more-card" data-nav="tools">
            <div class="see-more-icon">→</div>
            <h3>See More Tools</h3>
            <p>Browse all available tools and utilities.</p>
        </a>
    `;

    featuredGrid.innerHTML = cardsHtml + seeMoreCardHtml;
}

function renderGrid() {
    const grid = document.getElementById('tools-grid');
    const filtered = allTools.filter(tool => {
        const cat = tool.category || 'General';
        const matchesCat = activeCategory === 'All' || cat === activeCategory;
        const matchesSearch = tool.name.toLowerCase().includes(searchQuery) ||
            tool.description.toLowerCase().includes(searchQuery);
        return matchesCat && matchesSearch;
    });

    if (filtered.length === 0) {
        grid.innerHTML = `<p class="empty">No tools match your search.</p>`;
        return;
    }

    grid.innerHTML = filtered.map(createToolCardHtml).join('');
}

function createToolCardHtml(tool) {
    return `
        <a href="/tool.html?id=${tool.id}" class="card">
            <img src="${tool.icon}" alt="${tool.name}">
            <span class="category">${tool.category || 'General'}</span>
            <h3>${tool.name}</h3>
            <p>${tool.description}</p>
        </a>
    `;
}
