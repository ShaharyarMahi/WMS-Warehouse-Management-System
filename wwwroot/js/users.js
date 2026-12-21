const userStatus = document.getElementById('user-status');

async function userApi(url, options = {}) {
    const response = await fetch(url, {
        ...options,
        headers: { 'Content-Type': 'application/json', ...(options.headers || {}) }
    });
    if (!response.ok) {
        const body = await response.text();
        let message = body || `${response.status} ${response.statusText}`;
        try {
            const problem = JSON.parse(body);
            message = problem.detail || problem.title || problem.message || problem.errors?.join('; ') || body;
        } catch { }
        throw new Error(message);
    }
    return response.status === 204 ? null : response.json();
}

async function refreshUsers() {
    const users = await userApi('/api/users');
    const body = document.getElementById('users');
    body.replaceChildren();
    users.forEach(user => {
        const row = document.createElement('tr');
        [user.fullName, user.employeeCode, user.email, (user.roles || []).join(', '), user.isActive ? 'Yes' : 'No']
            .forEach(value => {
                const cell = document.createElement('td');
                cell.textContent = value ?? '';
                row.append(cell);
            });
        const actionCell = document.createElement('td');
        const action = document.createElement('button');
        action.type = 'button';
        action.textContent = user.isActive ? 'Deactivate' : 'Activate';
        action.dataset.id = user.id;
        action.dataset.active = String(!user.isActive);
        actionCell.append(action);
        row.append(actionCell);
        body.append(row);
    });
}

const form = document.getElementById('user-form');
form.addEventListener('submit', async event => {
    event.preventDefault();
    userStatus.textContent = 'Creating user...';
    try {
        const values = Object.fromEntries(new FormData(form).entries());
        await userApi('/api/users', { method: 'POST', body: JSON.stringify(values) });
        form.reset();
        await refreshUsers();
        userStatus.textContent = 'User created. They must change the temporary password on first sign in.';
    } catch (error) {
        userStatus.textContent = `Could not create user: ${error.message}`;
    }
});

document.getElementById('users').addEventListener('click', async event => {
    const button = event.target.closest('button[data-id]');
    if (!button) return;
    button.disabled = true;
    try {
        await userApi(`/api/users/${encodeURIComponent(button.dataset.id)}/active`, {
            method: 'PUT', body: button.dataset.active
        });
        await refreshUsers();
        userStatus.textContent = 'User status updated.';
    } catch (error) {
        userStatus.textContent = `Could not update user: ${error.message}`;
        button.disabled = false;
    }
});

refreshUsers().catch(error => {
    userStatus.textContent = `Could not load users: ${error.message}`;
});
