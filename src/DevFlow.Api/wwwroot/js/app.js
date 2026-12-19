import { api } from './api.js';

const STORAGE_PROFILE_KEY = 'devflow_workspace_profile';

const state = {
    view: 'overview',
    summary: null,
    tasks: [],
    projects: [],
    health: null,
    filters: {
        search: '',
        status: '',
        priority: '',
        projectId: '',
        sortBy: 'createdAt',
        sortDescending: true
    },
    profile: loadProfile(),
    pendingDelete: null
};

const VIEW_META = {
    overview: {
        title: 'Overview',
        subtitle: 'Real-time workspace metrics and active deliverables'
    },
    'all-tasks': {
        title: 'All Tasks',
        subtitle: 'Search, filter, and manage every task across your workspace'
    },
    'my-tasks': {
        title: 'My Tasks',
        subtitle: 'Tasks assigned to your workspace profile'
    },
    completed: {
        title: 'Completed',
        subtitle: 'Delivered work items and completion history'
    },
    settings: {
        title: 'Settings',
        subtitle: 'Manage your workspace profile, projects, and service status'
    }
};

function loadProfile() {
    try {
        const saved = localStorage.getItem(STORAGE_PROFILE_KEY);
        if (saved) return JSON.parse(saved);
    } catch { /* ignore storage errors */ }
    return { name: 'Alex Morgan', defaultCategory: 'Engineering' };
}

function saveProfile(profile) {
    state.profile = profile;
    try {
        localStorage.setItem(STORAGE_PROFILE_KEY, JSON.stringify(profile));
    } catch { /* ignore storage errors */ }
    syncProfileUI();
}

function syncProfileUI() {
    const nameEl = document.getElementById('sidebarUserName');
    const avatarEl = document.getElementById('sidebarUserAvatar');
    const name = state.profile.name?.trim() || 'Workspace Member';
    nameEl.textContent = name;
    const initials = name
        .split(/\s+/)
        .slice(0, 2)
        .map(part => part[0]?.toUpperCase() || '')
        .join('') || 'DF';
    avatarEl.textContent = initials;
}

function escapeHtml(value) {
    if (value === null || value === undefined) return '';
    return String(value)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

function formatDate(iso) {
    if (!iso) return '—';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '—';
    return d.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' });
}

function isOverdue(task) {
    if (!task.dueDate || task.status === 'Completed') return false;
    return new Date(task.dueDate) < new Date();
}

function statusLabel(status) {
    return {
        Todo: 'To Do',
        InProgress: 'In Progress',
        InReview: 'In Review',
        Completed: 'Completed'
    }[status] || status;
}

function showToast(message, type = 'success') {
    const container = document.getElementById('toastContainer');
    const toast = document.createElement('div');
    toast.className = `toast ${type}`;
    toast.textContent = message;
    container.appendChild(toast);
    setTimeout(() => toast.remove(), 3400);
}

async function loadData() {
    const [summary, projects, tasksPage] = await Promise.all([
        api.getTaskSummary(),
        api.getProjects(),
        api.getTasks({
            pageSize: 100,
            sortBy: state.filters.sortBy,
            sortDescending: state.filters.sortDescending
        })
    ]);

    state.summary = summary;
    state.projects = projects || [];
    state.tasks = tasksPage?.items || [];

    document.getElementById('navAllCount').textContent = summary?.totalTasks ?? 0;
    document.getElementById('navCompletedCount').textContent = summary?.completedCount ?? 0;

    populateProjectSelect();
}

function populateProjectSelect() {
    const select = document.getElementById('taskProject');
    if (!select) return;
    const current = select.value;
    select.innerHTML = '<option value="">No Project</option>' +
        state.projects.map(p => `<option value="${escapeHtml(p.id)}">${escapeHtml(p.name)}</option>`).join('');
    select.value = current;
}

async function setView(viewName) {
    state.view = viewName;
    document.querySelectorAll('.nav-item').forEach(btn => {
        btn.classList.toggle('active', btn.dataset.view === viewName);
    });

    const meta = VIEW_META[viewName] || VIEW_META.overview;
    document.getElementById('pageTitle').textContent = meta.title;
    document.getElementById('pageSubtitle').textContent = meta.subtitle;

    closeMobileSidebar();
    await refreshAndRender();
}

async function refreshAndRender() {
    try {
        await loadData();
        if (state.view === 'settings') {
            state.health = await api.getHealth().catch(() => null);
        }
        renderCurrentView();
    } catch (err) {
        showToast(err.message || 'Unable to load workspace data', 'error');
    }
}

function renderCurrentView() {
    const main = document.getElementById('mainContent');
    main.style.animation = 'none';
    void main.offsetWidth;
    main.style.animation = '';

    switch (state.view) {
        case 'overview':
            renderOverview(main);
            break;
        case 'all-tasks':
            renderTasksView(main, { mode: 'all' });
            break;
        case 'my-tasks':
            renderTasksView(main, { mode: 'my' });
            break;
        case 'completed':
            renderTasksView(main, { mode: 'completed' });
            break;
        case 'settings':
            renderSettings(main);
            break;
    }
}

function renderOverview(container) {
    const s = state.summary || {
        totalTasks: 0,
        todoCount: 0,
        inProgressCount: 0,
        inReviewCount: 0,
        completedCount: 0,
        overdueCount: 0,
        highOrCriticalCount: 0
    };

    const completionRate = s.totalTasks > 0
        ? Math.round((s.completedCount / s.totalTasks) * 100)
        : 0;

    const priorityCounts = { Low: 0, Medium: 0, High: 0, Critical: 0 };
    state.tasks.forEach(t => {
        if (priorityCounts[t.priority] !== undefined) priorityCounts[t.priority]++;
    });
    const maxPriority = Math.max(1, ...Object.values(priorityCounts));

    const recentTasks = state.tasks.slice(0, 6);

    container.innerHTML = `
        <section class="kpi-grid">
            <div class="kpi-card">
                <div class="kpi-header">
                    <span class="kpi-label">Total Tasks</span>
                    <div class="kpi-icon indigo">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M9 11l3 3L22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg>
                    </div>
                </div>
                <div class="kpi-value">${s.totalTasks}</div>
                <div class="kpi-meta">${s.todoCount} to do &middot; ${s.inReviewCount} in review</div>
            </div>
            <div class="kpi-card">
                <div class="kpi-header">
                    <span class="kpi-label">In Progress</span>
                    <div class="kpi-icon blue">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
                    </div>
                </div>
                <div class="kpi-value">${s.inProgressCount}</div>
                <div class="kpi-meta">Active work in motion</div>
            </div>
            <div class="kpi-card">
                <div class="kpi-header">
                    <span class="kpi-label">Completed</span>
                    <div class="kpi-icon green">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M9 12l2 2 4-4"/></svg>
                    </div>
                </div>
                <div class="kpi-value">${s.completedCount}</div>
                <div class="kpi-meta">${completionRate}% completion rate</div>
            </div>
            <div class="kpi-card">
                <div class="kpi-header">
                    <span class="kpi-label">Needs Attention</span>
                    <div class="kpi-icon amber">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>
                    </div>
                </div>
                <div class="kpi-value">${s.highOrCriticalCount}</div>
                <div class="kpi-meta">${s.overdueCount} overdue</div>
            </div>
        </section>

        <section class="dashboard-grid">
            <div class="card">
                <div class="card-header">
                    <h2 class="card-title">Status Breakdown</h2>
                    <span class="kpi-meta">${s.totalTasks} total</span>
                </div>
                <div class="card-body">
                    ${renderStatusDonut(s)}
                </div>
            </div>
            <div class="card">
                <div class="card-header">
                    <h2 class="card-title">Priority Distribution</h2>
                    <span class="kpi-meta">Live count</span>
                </div>
                <div class="card-body">
                    <div class="chart-bars">
                        ${renderPriorityBar('Critical', priorityCounts.Critical, maxPriority, '#DC2626')}
                        ${renderPriorityBar('High', priorityCounts.High, maxPriority, '#D97706')}
                        ${renderPriorityBar('Medium', priorityCounts.Medium, maxPriority, '#2563EB')}
                        ${renderPriorityBar('Low', priorityCounts.Low, maxPriority, '#64748B')}
                    </div>
                </div>
            </div>
        </section>

        <section class="card">
            <div class="card-header">
                <h2 class="card-title">Recent Tasks</h2>
                <button class="btn btn-secondary btn-sm" id="overviewViewAllBtn">View All Tasks</button>
            </div>
            ${recentTasks.length === 0 ? renderEmptyState('No tasks yet', 'Create your first task to start tracking progress in DevFlow.') : renderTaskTableHtml(recentTasks)}
        </section>
    `;

    const viewAllBtn = document.getElementById('overviewViewAllBtn');
    if (viewAllBtn) viewAllBtn.addEventListener('click', () => setView('all-tasks'));
    bindTaskTableEvents(container);
}

function renderStatusDonut(s) {
    const total = s.totalTasks || 0;
    const segments = [
        { label: 'To Do', value: s.todoCount, color: '#94A3B8' },
        { label: 'In Progress', value: s.inProgressCount, color: '#4F46E5' },
        { label: 'In Review', value: s.inReviewCount, color: '#D97706' },
        { label: 'Completed', value: s.completedCount, color: '#059669' }
    ];

    const radius = 52;
    const circumference = 2 * Math.PI * radius;
    let offset = 0;

    const circles = total === 0
        ? `<circle cx="70" cy="70" r="${radius}" fill="none" stroke="#E2E8F0" stroke-width="16"></circle>`
        : segments.map(seg => {
            const len = (seg.value / total) * circumference;
            const el = `<circle cx="70" cy="70" r="${radius}" fill="none" stroke="${seg.color}" stroke-width="16" stroke-dasharray="${len} ${circumference}" stroke-dashoffset="${-offset}" transform="rotate(-90 70 70)"></circle>`;
            offset += len;
            return el;
        }).join('');

    return `
        <div class="donut-wrap">
            <svg width="140" height="140" viewBox="0 0 140 140" aria-label="Task status chart">
                ${circles}
                <text x="70" y="66" text-anchor="middle" font-size="22" font-weight="700" fill="#0F172A">${total}</text>
                <text x="70" y="84" text-anchor="middle" font-size="11" fill="#64748B">Tasks</text>
            </svg>
            <div class="donut-legend">
                ${segments.map(seg => `
                    <div class="legend-item">
                        <span class="legend-left">
                            <span class="legend-dot" style="background:${seg.color}"></span>
                            ${seg.label}
                        </span>
                        <strong>${seg.value}</strong>
                    </div>
                `).join('')}
            </div>
        </div>
    `;
}

function renderPriorityBar(label, count, max, color) {
    const pct = Math.round((count / max) * 100);
    return `
        <div class="chart-row">
            <div class="chart-row-head">
                <span>${label}</span>
                <span>${count}</span>
            </div>
            <div class="chart-track">
                <div class="chart-fill" style="width:${pct}%;background:${color}"></div>
            </div>
        </div>
    `;
}

function getFilteredTasks(mode) {
    let list = [...state.tasks];

    if (mode === 'my') {
        const me = (state.profile.name || '').trim().toLowerCase();
        list = me ? list.filter(t => (t.assignee || '').trim().toLowerCase() === me) : [];
    } else if (mode === 'completed') {
        list = list.filter(t => t.status === 'Completed');
    }

    const { search, status, priority, projectId } = state.filters;
    if (search.trim()) {
        const q = search.trim().toLowerCase();
        list = list.filter(t =>
            t.title.toLowerCase().includes(q) ||
            (t.description || '').toLowerCase().includes(q) ||
            t.category.toLowerCase().includes(q) ||
            (t.assignee || '').toLowerCase().includes(q)
        );
    }
    if (mode !== 'completed' && status) {
        list = list.filter(t => t.status === status);
    }
    if (priority) {
        list = list.filter(t => t.priority === priority);
    }
    if (projectId) {
        list = list.filter(t => t.projectId === projectId);
    }

    return list;
}

function renderTasksView(container, { mode }) {
    const filtered = getFilteredTasks(mode);
    const showStatusFilter = mode !== 'completed';

    container.innerHTML = `
        <div class="filters-bar">
            <div class="search-box">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
                <input type="search" id="filterSearch" placeholder="Search title, category, or assignee..." value="${escapeHtml(state.filters.search)}">
            </div>
            ${showStatusFilter ? `
                <select id="filterStatus" class="filter-select" aria-label="Filter by status">
                    <option value="">All Statuses</option>
                    <option value="Todo" ${state.filters.status === 'Todo' ? 'selected' : ''}>To Do</option>
                    <option value="InProgress" ${state.filters.status === 'InProgress' ? 'selected' : ''}>In Progress</option>
                    <option value="InReview" ${state.filters.status === 'InReview' ? 'selected' : ''}>In Review</option>
                    <option value="Completed" ${state.filters.status === 'Completed' ? 'selected' : ''}>Completed</option>
                </select>
            ` : ''}
            <select id="filterPriority" class="filter-select" aria-label="Filter by priority">
                <option value="">All Priorities</option>
                <option value="Critical" ${state.filters.priority === 'Critical' ? 'selected' : ''}>Critical</option>
                <option value="High" ${state.filters.priority === 'High' ? 'selected' : ''}>High</option>
                <option value="Medium" ${state.filters.priority === 'Medium' ? 'selected' : ''}>Medium</option>
                <option value="Low" ${state.filters.priority === 'Low' ? 'selected' : ''}>Low</option>
            </select>
            <select id="filterProject" class="filter-select" aria-label="Filter by project">
                <option value="">All Projects</option>
                ${state.projects.map(p => `<option value="${escapeHtml(p.id)}" ${state.filters.projectId === p.id ? 'selected' : ''}>${escapeHtml(p.name)}</option>`).join('')}
            </select>
            <select id="filterSort" class="filter-select" aria-label="Sort tasks">
                <option value="createdAt:desc" ${state.filters.sortBy === 'createdAt' && state.filters.sortDescending ? 'selected' : ''}>Newest First</option>
                <option value="dueDate:asc" ${state.filters.sortBy === 'dueDate' && !state.filters.sortDescending ? 'selected' : ''}>Due Date (Earliest)</option>
                <option value="priority:desc" ${state.filters.sortBy === 'priority' && state.filters.sortDescending ? 'selected' : ''}>Highest Priority</option>
                <option value="title:asc" ${state.filters.sortBy === 'title' && !state.filters.sortDescending ? 'selected' : ''}>Title (A–Z)</option>
            </select>
            <button id="clearFiltersBtn" class="btn btn-secondary btn-sm">Clear</button>
        </div>

        <section class="card">
            <div class="card-header">
                <h2 class="card-title">${mode === 'my' ? `Tasks for ${escapeHtml(state.profile.name)}` : VIEW_META[mode].title}</h2>
                <span class="kpi-meta">${filtered.length} ${filtered.length === 1 ? 'task' : 'tasks'}</span>
            </div>
            ${filtered.length === 0
                ? renderEmptyState(
                    mode === 'my' ? 'No tasks assigned to you' : 'No matching tasks',
                    mode === 'my'
                        ? `Tasks assigned to "${escapeHtml(state.profile.name)}" will appear here.`
                        : 'Try adjusting your filters or create a new task.'
                )
                : renderTaskTableHtml(filtered)}
        </section>
    `;

    const searchInput = document.getElementById('filterSearch');
    searchInput.addEventListener('input', (e) => {
        state.filters.search = e.target.value;
        renderCurrentView();
        const nextInput = document.getElementById('filterSearch');
        if (nextInput) {
            nextInput.focus();
            nextInput.setSelectionRange(nextInput.value.length, nextInput.value.length);
        }
    });

    const statusSel = document.getElementById('filterStatus');
    if (statusSel) {
        statusSel.addEventListener('change', (e) => {
            state.filters.status = e.target.value;
            renderCurrentView();
        });
    }

    document.getElementById('filterPriority').addEventListener('change', (e) => {
        state.filters.priority = e.target.value;
        renderCurrentView();
    });

    document.getElementById('filterProject').addEventListener('change', (e) => {
        state.filters.projectId = e.target.value;
        renderCurrentView();
    });

    document.getElementById('filterSort').addEventListener('change', async (e) => {
        const [sortBy, dir] = e.target.value.split(':');
        state.filters.sortBy = sortBy;
        state.filters.sortDescending = dir === 'desc';
        await refreshAndRender();
    });

    document.getElementById('clearFiltersBtn').addEventListener('click', () => {
        state.filters = {
            search: '',
            status: '',
            priority: '',
            projectId: '',
            sortBy: 'createdAt',
            sortDescending: true
        };
        refreshAndRender();
    });

    bindTaskTableEvents(container);
}

function renderTaskTableHtml(tasks) {
    return `
        <div class="table-responsive">
            <table class="task-table">
                <thead>
                    <tr>
                        <th>Task</th>
                        <th>Status</th>
                        <th>Priority</th>
                        <th>Project</th>
                        <th>Assignee</th>
                        <th>Due Date</th>
                        <th>Actions</th>
                    </tr>
                </thead>
                <tbody>
                    ${tasks.map(task => `
                        <tr data-task-id="${escapeHtml(task.id)}">
                            <td>
                                <div class="task-title-cell">${escapeHtml(task.title)}</div>
                                ${task.description ? `<div class="task-desc-sub">${escapeHtml(task.description)}</div>` : `<div class="task-desc-sub">${escapeHtml(task.category)}</div>`}
                            </td>
                            <td>
                                <select class="status-select status-${escapeHtml(task.status)}" data-action="status" data-id="${escapeHtml(task.id)}" aria-label="Task status">
                                    <option value="Todo" ${task.status === 'Todo' ? 'selected' : ''}>To Do</option>
                                    <option value="InProgress" ${task.status === 'InProgress' ? 'selected' : ''}>In Progress</option>
                                    <option value="InReview" ${task.status === 'InReview' ? 'selected' : ''}>In Review</option>
                                    <option value="Completed" ${task.status === 'Completed' ? 'selected' : ''}>Completed</option>
                                </select>
                            </td>
                            <td>
                                <span class="badge priority-${escapeHtml(task.priority)}">${escapeHtml(task.priority)}</span>
                            </td>
                            <td>
                                ${task.projectName
                                    ? `<span class="project-pill"><span class="project-dot" style="background:${escapeHtml(task.projectColorHex || '#4F46E5')}"></span>${escapeHtml(task.projectName)}</span>`
                                    : '<span class="kpi-meta">—</span>'}
                            </td>
                            <td>${task.assignee ? escapeHtml(task.assignee) : '<span class="kpi-meta">Unassigned</span>'}</td>
                            <td class="${isOverdue(task) ? 'due-overdue' : ''}">${formatDate(task.dueDate)}</td>
                            <td>
                                <div class="row-actions">
                                    <button class="icon-btn" data-action="edit" data-id="${escapeHtml(task.id)}" title="Edit task" aria-label="Edit task">
                                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/><path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z"/></svg>
                                    </button>
                                    <button class="icon-btn danger" data-action="delete" data-id="${escapeHtml(task.id)}" title="Delete task" aria-label="Delete task">
                                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="3 6 5 6 21 6"/><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/></svg>
                                    </button>
                                </div>
                            </td>
                        </tr>
                    `).join('')}
                </tbody>
            </table>
        </div>
    `;
}

function renderEmptyState(title, message) {
    return `
        <div class="empty-state">
            <svg width="42" height="42" viewBox="0 0 24 24" fill="none" stroke="#94A3B8" stroke-width="1.6">
                <rect x="3" y="4" width="18" height="18" rx="2"/><line x1="8" y1="10" x2="16" y2="10"/><line x1="8" y1="14" x2="13" y2="14"/>
            </svg>
            <h3>${title}</h3>
            <p>${message}</p>
            <button class="btn btn-primary btn-sm" data-action="empty-create">+ Create Task</button>
        </div>
    `;
}

function bindTaskTableEvents(container) {
    const emptyCreate = container.querySelector('[data-action="empty-create"]');
    if (emptyCreate) {
        emptyCreate.addEventListener('click', () => openTaskModal());
    }

    container.querySelectorAll('[data-action="status"]').forEach(select => {
        select.addEventListener('change', async (e) => {
            const id = e.target.dataset.id;
            const newStatus = e.target.value;
            try {
                await api.updateTaskStatus(id, newStatus);
                showToast(`Task moved to ${statusLabel(newStatus)}`);
                await refreshAndRender();
            } catch (err) {
                showToast(err.message, 'error');
                await refreshAndRender();
            }
        });
    });

    container.querySelectorAll('[data-action="edit"]').forEach(btn => {
        btn.addEventListener('click', () => {
            const task = state.tasks.find(t => t.id === btn.dataset.id);
            if (task) openTaskModal(task);
        });
    });

    container.querySelectorAll('[data-action="delete"]').forEach(btn => {
        btn.addEventListener('click', () => {
            const task = state.tasks.find(t => t.id === btn.dataset.id);
            if (task) openDeleteModal('task', task.id, task.title);
        });
    });
}

function renderSettings(container) {
    const isConnected = state.health?.databaseConnected === true;

    container.innerHTML = `
        <section class="settings-grid">
            <div class="card">
                <div class="card-header">
                    <h2 class="card-title">Workspace Profile</h2>
                </div>
                <form id="profileForm" class="card-body" style="display:flex;flex-direction:column;gap:14px;">
                    <div class="form-group">
                        <label for="profileName">Display Name (used for My Tasks)</label>
                        <input type="text" id="profileName" required minlength="2" value="${escapeHtml(state.profile.name)}">
                    </div>
                    <div class="form-group">
                        <label for="profileCategory">Default Task Category</label>
                        <input type="text" id="profileCategory" required minlength="2" value="${escapeHtml(state.profile.defaultCategory || 'Engineering')}">
                    </div>
                    <div>
                        <button type="submit" class="btn btn-primary">Save Preferences</button>
                    </div>
                </form>
            </div>

            <div class="card">
                <div class="card-header">
                    <h2 class="card-title">Workspace Projects</h2>
                </div>
                <div class="card-body">
                    <form id="projectForm" style="display:flex;gap:8px;flex-wrap:wrap;">
                        <input type="text" id="projectNameInput" required minlength="2" maxlength="120" placeholder="New project name..." style="flex:1;min-width:160px;padding:9px 12px;border:1px solid var(--border-light);border-radius:8px;font-family:inherit;">
                        <input type="color" id="projectColorInput" value="#4F46E5" title="Project accent color" style="width:42px;height:38px;border:1px solid var(--border-light);border-radius:8px;padding:2px;cursor:pointer;">
                        <button type="submit" class="btn btn-primary btn-sm">Add Project</button>
                    </form>
                    <div class="project-list">
                        ${state.projects.length === 0
                            ? '<p class="kpi-meta" style="margin:8px 0 0;">No projects created yet.</p>'
                            : state.projects.map(p => `
                                <div class="project-item">
                                    <span class="legend-left">
                                        <span class="project-dot" style="background:${escapeHtml(p.colorHex)}"></span>
                                        <strong>${escapeHtml(p.name)}</strong>
                                        <span class="kpi-meta">(${p.taskCount} tasks)</span>
                                    </span>
                                    <button class="icon-btn danger" data-delete-project="${escapeHtml(p.id)}" data-project-name="${escapeHtml(p.name)}" title="Delete project">
                                        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="3 6 5 6 21 6"/><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/></svg>
                                    </button>
                                </div>
                            `).join('')}
                    </div>
                </div>
            </div>

            <div class="card">
                <div class="card-header">
                    <h2 class="card-title">Service Status</h2>
                    <span class="badge ${isConnected ? 'status-Completed' : 'priority-High'}">
                        ${isConnected ? 'Operational' : 'Check Connection'}
                    </span>
                </div>
                <div class="card-body">
                    <p class="kpi-meta" style="margin:0;">
                        Workspace synchronization is ${isConnected ? 'active and connected' : 'currently unavailable'}.
                    </p>
                </div>
            </div>
        </section>
    `;

    document.getElementById('profileForm').addEventListener('submit', (e) => {
        e.preventDefault();
        saveProfile({
            name: document.getElementById('profileName').value.trim(),
            defaultCategory: document.getElementById('profileCategory').value.trim()
        });
        showToast('Workspace preferences saved');
    });

    document.getElementById('projectForm').addEventListener('submit', async (e) => {
        e.preventDefault();
        const name = document.getElementById('projectNameInput').value.trim();
        const colorHex = document.getElementById('projectColorInput').value;
        try {
            await api.createProject({ name, colorHex });
            showToast(`Project "${name}" created`);
            await refreshAndRender();
        } catch (err) {
            showToast(err.message, 'error');
        }
    });

    container.querySelectorAll('[data-delete-project]').forEach(btn => {
        btn.addEventListener('click', () => {
            openDeleteModal('project', btn.dataset.deleteProject, btn.dataset.projectName);
        });
    });
}

function openTaskModal(task = null) {
    const modal = document.getElementById('taskModal');
    const errorEl = document.getElementById('taskFormError');
    errorEl.hidden = true;

    document.getElementById('taskModalTitle').textContent = task ? 'Edit Task' : 'Create Task';
    document.getElementById('taskId').value = task ? task.id : '';
    document.getElementById('taskTitle').value = task ? task.title : '';
    document.getElementById('taskDescription').value = task?.description || '';
    document.getElementById('taskStatus').value = task ? task.status : 'Todo';
    document.getElementById('taskPriority').value = task ? task.priority : 'Medium';
    document.getElementById('taskCategory').value = task ? task.category : (state.profile.defaultCategory || 'Engineering');
    document.getElementById('taskAssignee').value = task?.assignee ?? (state.view === 'my-tasks' ? state.profile.name : '');
    document.getElementById('taskDueDate').value = task?.dueDate ? task.dueDate.split('T')[0] : '';
    document.getElementById('taskProject').value = task?.projectId || '';

    modal.hidden = false;
    document.getElementById('taskTitle').focus();
}

function openDeleteModal(type, id, name) {
    state.pendingDelete = { type, id };
    document.getElementById('deleteModalTitle').textContent = type === 'project' ? 'Delete Project' : 'Delete Task';
    document.getElementById('deleteModalMessage').textContent =
        `Are you sure you want to delete "${name}"? This action cannot be undone.`;
    document.getElementById('deleteModal').hidden = false;
}

function closeModal(id) {
    document.getElementById(id).hidden = true;
}

function closeMobileSidebar() {
    document.getElementById('sidebar').classList.remove('open');
    document.getElementById('sidebarBackdrop').classList.remove('open');
}

function initEventListeners() {
    document.querySelectorAll('.nav-item').forEach(btn => {
        btn.addEventListener('click', () => setView(btn.dataset.view));
    });

    document.getElementById('newTaskBtn').addEventListener('click', () => openTaskModal());
    document.getElementById('refreshBtn').addEventListener('click', () => refreshAndRender());

    document.getElementById('openSidebarBtn').addEventListener('click', () => {
        document.getElementById('sidebar').classList.add('open');
        document.getElementById('sidebarBackdrop').classList.add('open');
    });

    document.getElementById('closeSidebarBtn').addEventListener('click', closeMobileSidebar);
    document.getElementById('sidebarBackdrop').addEventListener('click', closeMobileSidebar);

    document.querySelectorAll('[data-close-modal]').forEach(btn => {
        btn.addEventListener('click', () => closeModal(btn.dataset.closeModal));
    });

    document.getElementById('taskForm').addEventListener('submit', async (e) => {
        e.preventDefault();
        const errorEl = document.getElementById('taskFormError');
        errorEl.hidden = true;

        const id = document.getElementById('taskId').value;
        const dueRaw = document.getElementById('taskDueDate').value;
        const projectRaw = document.getElementById('taskProject').value;

        const payload = {
            title: document.getElementById('taskTitle').value.trim(),
            description: document.getElementById('taskDescription').value.trim() || null,
            status: document.getElementById('taskStatus').value,
            priority: document.getElementById('taskPriority').value,
            category: document.getElementById('taskCategory').value.trim(),
            assignee: document.getElementById('taskAssignee').value.trim() || null,
            dueDate: dueRaw ? `${dueRaw}T00:00:00Z` : null,
            projectId: projectRaw || null
        };

        try {
            if (id) {
                await api.updateTask(id, payload);
                showToast('Task updated');
            } else {
                await api.createTask(payload);
                showToast('Task created');
            }
            closeModal('taskModal');
            await refreshAndRender();
        } catch (err) {
            errorEl.textContent = err.message;
            errorEl.hidden = false;
        }
    });

    document.getElementById('confirmDeleteBtn').addEventListener('click', async () => {
        if (!state.pendingDelete) return;
        const { type, id } = state.pendingDelete;
        try {
            if (type === 'project') {
                await api.deleteProject(id);
                showToast('Project deleted');
            } else {
                await api.deleteTask(id);
                showToast('Task deleted');
            }
            state.pendingDelete = null;
            closeModal('deleteModal');
            await refreshAndRender();
        } catch (err) {
            showToast(err.message, 'error');
        }
    });
}

syncProfileUI();
initEventListeners();
setView('overview');
