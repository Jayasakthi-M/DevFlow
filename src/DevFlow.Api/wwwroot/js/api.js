const API_BASE = '/api';

async function request(path, options = {}) {
    const config = {
        headers: {
            'Content-Type': 'application/json',
            ...(options.headers || {})
        },
        ...options
    };

    const response = await fetch(`${API_BASE}${path}`, config);

    if (response.status === 204) {
        return null;
    }

    const text = await response.text();
    const data = text ? JSON.parse(text) : null;

    if (!response.ok) {
        const validationErrors = data?.errors
            ? Object.values(data.errors).flat().join(' ')
            : null;
        const message = validationErrors || data?.detail || data?.title || `Request failed (${response.status})`;
        throw new Error(message);
    }

    return data;
}

export const api = {
    getHealth: () => request('/health'),

    getTaskSummary: () => request('/tasks/summary'),

    getTasks: (params = {}) => {
        const query = new URLSearchParams();
        Object.entries(params).forEach(([key, value]) => {
            if (value !== undefined && value !== null && value !== '') {
                query.append(key, String(value));
            }
        });
        const qs = query.toString();
        return request(`/tasks${qs ? `?${qs}` : ''}`);
    },

    createTask: (payload) => request('/tasks', {
        method: 'POST',
        body: JSON.stringify(payload)
    }),

    updateTask: (id, payload) => request(`/tasks/${id}`, {
        method: 'PUT',
        body: JSON.stringify(payload)
    }),

    updateTaskStatus: (id, status) => request(`/tasks/${id}/status`, {
        method: 'PATCH',
        body: JSON.stringify({ status })
    }),

    deleteTask: (id) => request(`/tasks/${id}`, {
        method: 'DELETE'
    }),

    getProjects: () => request('/projects'),

    createProject: (payload) => request('/projects', {
        method: 'POST',
        body: JSON.stringify(payload)
    }),

    deleteProject: (id) => request(`/projects/${id}`, {
        method: 'DELETE'
    })
};
