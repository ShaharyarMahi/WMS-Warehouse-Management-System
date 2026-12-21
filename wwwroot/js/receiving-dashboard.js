(() => {
    const dashboard = document.getElementById('receiving-dashboard');
    if (!dashboard) return;

    const status = document.getElementById('status');
    const quantityFor = receipt => (receipt.items || []).reduce((total, item) => total + Number(item.quantity || 0), 0);
    const isApproved = receipt => String(receipt.status).toLowerCase() === 'approved';
    const isPending = receipt => String(receipt.status).toLowerCase() === 'pending';
    const formatDate = value => {
        if (!value) return '—';
        const date = new Date(value);
        return Number.isNaN(date.getTime()) ? String(value) : date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' });
    };

    function setEmptyRow(bodyId, columns, message) {
        const body = document.getElementById(bodyId);
        const row = document.createElement('tr');
        const cell = document.createElement('td');
        cell.colSpan = columns;
        cell.className = 'receiving-empty';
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
                const normalizedStatus = String(statusValue).toLowerCase();
                badge.className = `receiving-badge receiving-badge-${normalizedStatus === 'approved' ? 'approved' : normalizedStatus === 'rejected' ? 'rejected' : 'pending'}`;
                badge.textContent = statusValue || 'Unknown';
                cell.append(badge);
            } else {
                cell.textContent = value == null ? '' : String(value);
            }
            row.append(cell);
        });
        body.append(row);
    }

    function render(receipts) {
        const ordered = [...receipts].sort((a, b) => new Date(b.receiptDate) - new Date(a.receiptDate));
        const pending = ordered.filter(isPending);
        const approved = ordered.filter(isApproved);
        const today = new Date();
        const receivedToday = approved.filter(receipt => {
            const receivedAt = new Date(receipt.approvedAt || receipt.receiptDate);
            return receivedAt.toDateString() === today.toDateString();
        });
        const totalQuantity = approved.reduce((total, receipt) => total + quantityFor(receipt), 0);

        document.getElementById('receipt-total-count').textContent = ordered.length.toLocaleString();
        document.getElementById('receipt-pending-count').textContent = pending.length.toLocaleString();
        document.getElementById('receipt-today-count').textContent = receivedToday.length.toLocaleString();
        document.getElementById('receipt-total-quantity').textContent = totalQuantity.toLocaleString();

        const recentBody = document.getElementById('receipt-recent');
        recentBody.replaceChildren();
        ordered.slice(0, 8).forEach((receipt, index) => addRow(recentBody,
            [index + 1, receipt.receiptNumber, receipt.supplierName || `Supplier ${receipt.supplierId}`, quantityFor(receipt), receipt.status], 4, receipt.status));
        if (!ordered.length) setEmptyRow('receipt-recent', 5, 'No goods receipts yet.');

        const pendingBody = document.getElementById('receipt-pending');
        pendingBody.replaceChildren();
        pending.slice(0, 8).forEach((receipt, index) => addRow(pendingBody,
            [index + 1, receipt.receiptNumber, receipt.supplierName || `Supplier ${receipt.supplierId}`, quantityFor(receipt)]));
        if (!pending.length) setEmptyRow('receipt-pending', 4, 'No pending receipts.');

        const listBody = document.getElementById('receipts');
        listBody.replaceChildren();
        ordered.forEach(receipt => addRow(listBody,
            [receipt.receiptId, receipt.receiptNumber, receipt.supplierName || `Supplier ${receipt.supplierId}`, formatDate(receipt.receiptDate), (receipt.items || []).map(item => `${item.productName || `Product ${item.productId}`}: ${item.quantity}`).join(', '), receipt.status], 5, receipt.status));
        if (!ordered.length) setEmptyRow('receipts', 6, 'No goods receipts found.');

        const itemBody = document.getElementById('receipt-items');
        itemBody.replaceChildren();
        ordered.forEach(receipt => (receipt.items || []).forEach(item => addRow(itemBody,
            [formatDate(receipt.receiptDate), receipt.receiptNumber, receipt.supplierName || `Supplier ${receipt.supplierId}`, item.productName || `Product ${item.productId}`, item.quantity, receipt.status], 5, receipt.status)));
        if (!itemBody.children.length) setEmptyRow('receipt-items', 6, 'No receipt items found.');

        document.getElementById('receipt-report-summary').textContent = `${approved.length.toLocaleString()} approved receipts, ${pending.length.toLocaleString()} awaiting Manager review, and ${totalQuantity.toLocaleString()} units received. Pending receipts do not change stock.`;
        status.textContent = 'Dashboard data is up to date.';
    }

    function renderSuppliers(suppliers) {
        const body = document.getElementById('receiving-suppliers');
        body.replaceChildren();
        suppliers.forEach(supplier => addRow(body,
            [supplier.supplierName, supplier.contactPerson, supplier.email, supplier.phone]));
        if (!suppliers.length) setEmptyRow('receiving-suppliers', 4, 'No active suppliers found.');
    }

    function renderStocks(stocks) {
        const body = document.getElementById('receiving-stocks');
        body.replaceChildren();
        stocks.forEach(stock => addRow(body,
            [stock.productName, stock.sku, Number(stock.quantity || 0).toLocaleString(), formatDate(stock.lastUpdated)]));
        if (!stocks.length) setEmptyRow('receiving-stocks', 4, 'No stock records found.');
    }

    dashboard.render = render;
    dashboard.renderSuppliers = renderSuppliers;
    dashboard.renderStocks = renderStocks;
    window.receivingDashboard = dashboard;

    const nav = document.querySelector('.receiving-nav');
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
