(() => {
    const dashboard = document.getElementById('dispatch-dashboard');
    if (!dashboard) return;

    const status = document.getElementById('status');
    const formatDate = value => {
        if (!value) return '—';
        const date = new Date(value);
        return Number.isNaN(date.getTime()) ? String(value) : date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' });
    };
    const quantityFor = dispatch => (dispatch.items || []).reduce((total, item) => total + Number(item.quantity || 0), 0);
    const isApproved = dispatch => String(dispatch.status).toLowerCase() === 'approved';
    const isPending = dispatch => String(dispatch.status).toLowerCase() === 'pending';

    function setEmptyRow(bodyId, columns, message) {
        const body = document.getElementById(bodyId);
        const row = document.createElement('tr');
        const cell = document.createElement('td');
        cell.colSpan = columns;
        cell.className = 'dispatch-empty';
        cell.textContent = message;
        row.append(cell);
        body.append(row);
    }

    function addRow(body, values, badgeIndex = -1, statusValue = '') {
        const row = document.createElement('tr');
        values.forEach((value, index) => {
            const cell = document.createElement('td');
            if (index === badgeIndex) {
                const badge = document.createElement('span');
                badge.className = 'dispatch-badge';
                const normalizedStatus = String(statusValue).toLowerCase();
                badge.classList.add(normalizedStatus === 'approved' ? 'dispatch-badge-approved' : normalizedStatus === 'rejected' ? 'dispatch-badge-rejected' : 'dispatch-badge-pending');
                badge.textContent = statusValue || 'Unknown';
                cell.append(badge);
            } else {
                cell.textContent = value == null ? '' : String(value);
            }
            row.append(cell);
        });
        body.append(row);
    }

    function applyStatusBadge(cell, statusValue) {
        const badge = document.createElement('span');
        badge.className = 'dispatch-badge';
        const normalizedStatus = String(statusValue).toLowerCase();
        badge.classList.add(normalizedStatus === 'approved' ? 'dispatch-badge-approved' : normalizedStatus === 'rejected' ? 'dispatch-badge-rejected' : 'dispatch-badge-pending');
        badge.textContent = statusValue || 'Unknown';
        cell.replaceChildren(badge);
    }

    function render(items) {
        const ordered = [...items].sort((a, b) => new Date(b.dispatchDate) - new Date(a.dispatchDate));
        const pending = ordered.filter(isPending);
        const approved = ordered.filter(isApproved);
        const today = new Date();
        const dispatchedToday = approved.filter(item => {
            const approvedDate = new Date(item.approvedAt || item.dispatchDate);
            return approvedDate.toDateString() === today.toDateString();
        });
        const totalDispatchedQuantity = approved.reduce((total, item) => total + quantityFor(item), 0);

        document.getElementById('dispatch-total-count').textContent = ordered.length.toLocaleString();
        document.getElementById('dispatch-pending-count').textContent = pending.length.toLocaleString();
        document.getElementById('dispatch-today-count').textContent = dispatchedToday.length.toLocaleString();
        document.getElementById('dispatch-total-quantity').textContent = totalDispatchedQuantity.toLocaleString();

        document.querySelectorAll('#dispatches tr').forEach(row => {
            if (row.cells.length !== 1 || row.cells[0].colSpan !== 6) {
                const statusCell = row.cells[row.cells.length - 1];
                if (statusCell) applyStatusBadge(statusCell, statusCell.textContent);
            }
        });

        const recentBody = document.getElementById('dispatch-recent');
        recentBody.replaceChildren();
        ordered.slice(0, 6).forEach((item, index) => addRow(recentBody, [index + 1, item.dispatchNumber, item.recipientName, quantityFor(item), item.status], 4, item.status));
        if (!ordered.length) setEmptyRow('dispatch-recent', 5, 'No dispatches yet.');

        const pendingBody = document.getElementById('dispatch-pending');
        pendingBody.replaceChildren();
        pending.slice(0, 8).forEach((item, index) => addRow(pendingBody, [index + 1, item.dispatchNumber, item.recipientName, quantityFor(item)]));
        if (!pending.length) setEmptyRow('dispatch-pending', 4, 'No pending dispatches.');

        const itemBody = document.getElementById('dispatch-item-rows');
        itemBody.replaceChildren();
        ordered.forEach(dispatch => (dispatch.items || []).forEach(item => {
            addRow(itemBody, [formatDate(dispatch.dispatchDate), dispatch.dispatchNumber, item.productName || `Product ${item.productId}`, item.quantity, dispatch.status], 4, dispatch.status);
        }));
        if (!itemBody.children.length) setEmptyRow('dispatch-item-rows', 5, 'No dispatch items found.');

        const report = document.getElementById('dispatch-report-summary');
        report.textContent = `${approved.length.toLocaleString()} approved dispatches, ${pending.length.toLocaleString()} awaiting Manager review, and ${totalDispatchedQuantity.toLocaleString()} total units dispatched.`;
        status.textContent = 'Dashboard data is up to date.';
    }

    dashboard.render = render;
    window.dispatchDashboard = dashboard;

    const nav = document.querySelector('.dispatch-nav');
    const links = [...nav.querySelectorAll('a[href]')];
    function setActive(link) {
        links.forEach(item => {
            const active = item === link;
            item.classList.toggle('active', active);
            if (active) item.setAttribute('aria-current', 'page');
            else item.removeAttribute('aria-current');
        });
    }
    function selectFromLocation() {
        const match = links.find(link => new URL(link.href, location.origin).hash === location.hash && location.hash)
            || links.find(link => new URL(link.href, location.origin).pathname === location.pathname && !new URL(link.href, location.origin).hash);
        if (match) setActive(match);
    }
    links.forEach(link => link.addEventListener('click', () => {
        const target = new URL(link.href, location.origin);
        if (target.pathname === location.pathname && target.hash) setActive(link);
    }));
    window.addEventListener('hashchange', selectFromLocation);
    selectFromLocation();

    if ('IntersectionObserver' in window) {
        const sections = links.map(link => {
            const target = new URL(link.href, location.origin);
            const section = target.pathname === location.pathname && target.hash
                ? document.getElementById(decodeURIComponent(target.hash.slice(1)))
                : null;
            return section ? { link, section } : null;
        }).filter(Boolean);
        const visible = new Map();
        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => visible.set(entry.target, entry.isIntersecting));
            const current = sections.find(item => visible.get(item.section));
            if (current) setActive(current.link);
        }, { rootMargin: '-15% 0px -70% 0px' });
        sections.forEach(item => observer.observe(item.section));
    }
})();
