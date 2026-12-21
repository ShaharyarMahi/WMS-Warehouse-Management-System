const adminStatus = document.getElementById('status');
const adminRoot = document.getElementById('admin-dashboard');

async function getAdminData(url) {
    const response = await fetch(url);
    if (!response.ok) {
        const body = await response.text();
        let message = body || `${response.status} ${response.statusText}`;
        try {
            const problem = JSON.parse(body);
            message = problem.detail || problem.title || problem.message || body;
        } catch { }
        throw new Error(message);
    }
    return response.json();
}

function showAdminRows(bodyId, rows, columns, emptyMessage) {
    const body = document.getElementById(bodyId);
    body.replaceChildren();
    if (!rows.length) {
        const row = document.createElement('tr');
        const cell = document.createElement('td');
        cell.colSpan = columns;
        cell.className = 'admin-empty';
        cell.textContent = emptyMessage;
        row.append(cell);
        body.append(row);
        return;
    }
    rows.forEach(row => body.append(row));
}

function formatAdminDate(value) {
    if (!value) return '—';
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? String(value) : date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' });
}

async function loadAdminDashboard() {
    adminStatus.textContent = 'Loading dashboard data...';
    const failures = [];
    const [usersResult, productsResult, stocksResult, movementsResult] = await Promise.allSettled([
        getAdminData('/api/users'),
        getAdminData('/api/products'),
        getAdminData('/api/stocks'),
        getAdminData('/api/stocks/movements')
    ]);

    const users = usersResult.status === 'fulfilled' ? usersResult.value : [];
    const products = productsResult.status === 'fulfilled' ? productsResult.value : [];
    const stocks = stocksResult.status === 'fulfilled' ? stocksResult.value : [];
    const movements = movementsResult.status === 'fulfilled' ? movementsResult.value : [];
    for (const [label, result] of [
        ['users', usersResult], ['products', productsResult], ['stock', stocksResult], ['activity', movementsResult]
    ]) {
        if (result.status === 'rejected') failures.push(`${label}: ${result.reason.message}`);
    }

    if (usersResult.status === 'fulfilled') {
        document.getElementById('admin-total-users').textContent = users.length.toLocaleString();
        const userRows = users.map((user, index) => {
            const row = document.createElement('tr');
            const statusClass = user.isActive ? 'admin-badge-active' : 'admin-badge-inactive';
            const values = [index + 1, user.fullName, (user.roles || []).join(', ') || 'No role'];
            values.forEach(value => {
                const cell = document.createElement('td');
                cell.textContent = value ?? '';
                row.append(cell);
            });
            const statusCell = document.createElement('td');
            const badge = document.createElement('span');
            badge.className = `admin-badge ${statusClass}`;
            badge.textContent = user.isActive ? 'Active' : 'Inactive';
            statusCell.append(badge);
            row.append(statusCell);
            return row;
        });
        showAdminRows('admin-users', userRows, 4, 'No users have been created yet.');
    }

    document.getElementById('admin-total-roles').textContent = adminRoot.dataset.roleCount;
    if (productsResult.status === 'fulfilled')
        document.getElementById('admin-total-products').textContent = products.length.toLocaleString();
    if (stocksResult.status === 'fulfilled')
        document.getElementById('admin-total-stock').textContent = stocks.reduce((total, item) => total + Number(item.quantity || 0), 0).toLocaleString();

    if (movementsResult.status === 'fulfilled' && usersResult.status === 'fulfilled') {
        const userNames = new Map(users.map(user => [user.id, user.fullName]));
        const activityRows = movements.slice(0, 8).map((movement, index) => {
            const row = document.createElement('tr');
            const activity = movement.movementType === 'IN' ? 'Received goods' : 'Dispatched goods';
            const values = [index + 1, `${activity}: ${movement.productName} (${movement.quantity})`, userNames.get(movement.userId) || 'System', formatAdminDate(movement.movementDate)];
            values.forEach(value => {
                const cell = document.createElement('td');
                cell.textContent = value ?? '';
                row.append(cell);
            });
            return row;
        });
        showAdminRows('admin-activities', activityRows, 4, 'No stock activity has been recorded yet.');
    }

    adminStatus.textContent = failures.length
        ? `Some dashboard information could not be loaded: ${failures.join(' | ')}`
        : 'Dashboard data is up to date.';
}

document.getElementById('admin-refresh').addEventListener('click', () => {
    loadAdminDashboard().catch(error => { adminStatus.textContent = `Dashboard refresh failed: ${error.message}`; });
});

loadAdminDashboard().catch(error => {
    adminStatus.textContent = `Dashboard could not be loaded: ${error.message}`;
});
