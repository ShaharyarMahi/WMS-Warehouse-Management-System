const statusElement = document.getElementById('status');
const cache = { categories: [], suppliers: [], products: [] };

async function api(url, options = {}) {
    const response = await fetch(url, {
        ...options,
        headers: { 'Content-Type': 'application/json', ...(options.headers || {}) }
    });
    if (!response.ok) {
        const body = await response.text();
        let message = body || `${response.status} ${response.statusText}`;
        try {
            const problem = JSON.parse(body);
            message = problem.detail || problem.title || problem.message || body;
        } catch { }
        throw new Error(message);
    }
    return response.status === 204 ? null : response.json();
}

async function run(label, action) {
    statusElement.textContent = `${label}...`;
    try {
        await action();
        statusElement.textContent = `${label}: complete`;
    } catch (error) {
        statusElement.textContent = `${label} failed: ${error.message}`;
    }
}

function addCell(row, value) {
    const cell = document.createElement('td');
    cell.textContent = value == null ? '' : String(value);
    row.append(cell);
}

function addButton(cell, text, action, id) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'action-button';
    button.textContent = text;
    button.dataset.action = action;
    button.dataset.id = id;
    cell.append(button, ' ');
}

function addRow(bodyId, values, actions = []) {
    const body = document.getElementById(bodyId);
    if (!body) return;
    const row = document.createElement('tr');
    values.forEach(value => addCell(row, value));
    if (actions.length) {
        const cell = document.createElement('td');
        actions.forEach(action => addButton(cell, action.text, action.name, action.id));
        row.append(cell);
    }
    body.append(row);
}

function setOptions(selector, items, idKey, nameKey, prompt) {
    const select = document.querySelector(selector);
    if (!select) return;
    const previous = select.value;
    select.replaceChildren(new Option(prompt, ''));
    items.forEach(item => select.add(new Option(`${item[nameKey]} (ID ${item[idKey]})`, item[idKey])));
    if (items.some(item => String(item[idKey]) === previous)) select.value = previous;
}

function setForm(formId, item, mapping) {
    const form = document.getElementById(formId);
    Object.entries(mapping).forEach(([field, key]) => {
        form.elements[field].value = item[key] ?? '';
    });
    form.scrollIntoView({ behavior: 'smooth', block: 'center' });
}

function showEmptyRow(bodyId, columnCount, message = 'No records found.') {
    const body = document.getElementById(bodyId);
    if (!body) return;
    const row = document.createElement('tr');
    const cell = document.createElement('td');
    cell.className = 'manager-empty';
    cell.colSpan = columnCount;
    cell.textContent = message;
    row.append(cell);
    body.append(row);
}

function formatDate(value) {
    if (!value) return '';
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? String(value) : date.toLocaleString();
}

async function loadCategories() {
    cache.categories = await api('/api/categories');
    for (const [bodyId, dashboard] of [['categories', false], ['manager-categories', true]]) {
        const body = document.getElementById(bodyId);
        if (!body) continue;
        body.replaceChildren();
        cache.categories.forEach(item => addRow(bodyId, dashboard
            ? [item.categoryName, item.description]
            : [item.categoryId, item.categoryName, item.description], dashboard ? [] : [
                { text: 'Edit', name: 'edit-category', id: item.categoryId },
                { text: 'Delete', name: 'delete-category', id: item.categoryId }
            ]));
        if (!cache.categories.length) showEmptyRow(bodyId, dashboard ? 2 : 4);
    }
    setOptions('#product-form [name="categoryId"]', cache.categories, 'categoryId', 'categoryName', 'Select category');
    return cache.categories;
}

async function loadSuppliers() {
    cache.suppliers = await api('/api/suppliers');
    for (const [bodyId, dashboard] of [['suppliers', false], ['manager-suppliers', true]]) {
        const body = document.getElementById(bodyId);
        if (!body) continue;
        body.replaceChildren();
        cache.suppliers.forEach(item => addRow(bodyId, dashboard
            ? [item.supplierName, item.contactPerson, item.email, item.phone]
            : [item.supplierId, item.supplierName, item.contactPerson, item.email, item.phone], dashboard ? [] : [
                { text: 'Edit', name: 'edit-supplier', id: item.supplierId },
                { text: 'Delete', name: 'delete-supplier', id: item.supplierId }
            ]));
        if (!cache.suppliers.length) showEmptyRow(bodyId, dashboard ? 4 : 7);
    }
    setOptions('#receipt-form [name="supplierId"]', cache.suppliers, 'supplierId', 'supplierName', 'Select supplier');
    if (window.receivingDashboard) window.receivingDashboard.renderSuppliers(cache.suppliers);
    return cache.suppliers;
}

async function loadProducts() {
    cache.products = await api('/api/products');
    for (const [bodyId, dashboard] of [['products', false], ['manager-products', true]]) {
        const body = document.getElementById(bodyId);
        if (!body) continue;
        body.replaceChildren();
        cache.products.forEach(item => addRow(bodyId, dashboard
            ? [item.productName, item.sku, item.categoryName, item.unitOfMeasure, item.minimumStockLevel]
            : [item.productId, item.productName, item.sku, item.categoryName, item.unitOfMeasure, item.minimumStockLevel], dashboard ? [] : [
                { text: 'Edit', name: 'edit-product', id: item.productId }
            ]));
        if (!cache.products.length) showEmptyRow(bodyId, dashboard ? 5 : 7);
    }
    setOptions('#receipt-form [name="productId"]', cache.products, 'productId', 'productName', 'Select product');
    setOptions('#dispatch-form [name="productId"]', cache.products, 'productId', 'productName', 'Select product');
    return cache.products;
}

async function loadStocks() {
    const items = await api('/api/stocks');
    for (const bodyId of ['stocks', 'manager-stock']) {
        const body = document.getElementById(bodyId);
        if (!body) continue;
        body.replaceChildren();
        items.forEach(item => addRow(bodyId, [item.productName, item.sku, item.quantity, formatDate(item.lastUpdated)]));
        if (!items.length) showEmptyRow(bodyId, 4);
    }
    if (window.receivingDashboard) window.receivingDashboard.renderStocks(items);
    return items;
}

async function loadMovements() {
    const items = await api('/api/stocks/movements');
    const body = document.getElementById('movements');
    if (body) {
        body.replaceChildren();
        items.forEach(item => addRow('movements', [formatDate(item.movementDate), item.productName, item.movementType, item.quantity, `${item.referenceType} #${item.referenceId}`, item.userId]));
        if (!items.length) showEmptyRow('movements', 6);
    }
    const recentBody = document.getElementById('manager-recent-movements');
    if (recentBody) {
        recentBody.replaceChildren();
        items.slice(0, 8).forEach((item, index) => {
            addRow('manager-recent-movements', [index + 1, item.productName, item.movementType === 'IN' ? 'Received' : 'Dispatched', item.quantity, formatDate(item.movementDate)]);
            const typeCell = recentBody.lastElementChild.cells[2];
            typeCell.className = `movement-badge ${item.movementType === 'IN' ? 'movement-in' : 'movement-out'}`;
        });
        if (!items.length) showEmptyRow('manager-recent-movements', 5);
    }
    return items;
}

async function loadReceipts() {
    const items = await api('/api/receipts');
    for (const [bodyId, dashboard] of [['receipts', false], ['manager-pending-receipts', true]]) {
        const body = document.getElementById(bodyId);
        if (!body) continue;
        body.replaceChildren();
        items.forEach(item => {
            const details = (item.items || []).map(detail => `${detail.productName || `Product ${detail.productId}`}: ${detail.quantity}`).join(', ');
            const actions = item.status === 'Pending' ? [
                { text: 'Approve', name: 'approve-receipt', id: item.receiptId },
                { text: 'Reject', name: 'reject-receipt', id: item.receiptId }
            ] : [];
            addRow(bodyId, dashboard
                ? [item.receiptNumber, item.supplierName || item.supplierId, details, item.status]
                : [item.receiptId, item.receiptNumber, item.supplierName || item.supplierId, details, item.status], actions);
        });
        if (!items.length) showEmptyRow(bodyId, dashboard ? 5 : 6);
    }
    if (window.receivingDashboard) window.receivingDashboard.render(items);
    return items;
}

async function loadReceivingDashboard() {
    await Promise.all([loadSuppliers(), loadProducts(), loadStocks(), loadReceipts()]);
}

async function loadDispatches() {
    const items = await api('/api/dispatches');
    for (const [bodyId, dashboard] of [['dispatches', false], ['manager-pending-dispatches', true]]) {
        const body = document.getElementById(bodyId);
        if (!body) continue;
        body.replaceChildren();
        items.forEach(item => {
            const details = (item.items || []).map(detail => `${detail.productName || `Product ${detail.productId}`}: ${detail.quantity}`).join(', ');
            const actions = item.status === 'Pending' ? [
                { text: 'Approve', name: 'approve-dispatch', id: item.dispatchId },
                { text: 'Reject', name: 'reject-dispatch', id: item.dispatchId }
            ] : [];
            addRow(bodyId, dashboard
                ? [item.dispatchNumber, item.recipientName, details, item.status]
                : [item.dispatchId, item.dispatchNumber, item.recipientName, details, formatDate(item.dispatchDate), item.status], actions);
        });
        if (!items.length) showEmptyRow(bodyId, dashboard ? 5 : 6);
    }
    if (window.dispatchDashboard) window.dispatchDashboard.render(items);
    return items;
}

async function loadManagerDashboard() {
    const [products, stocks, receipts, dispatches] = await Promise.all([
        loadProducts(), loadStocks(), loadReceipts(), loadDispatches(),
        loadMovements(), loadCategories(), loadSuppliers()
    ]);
    document.getElementById('manager-total-products').textContent = products.length.toLocaleString();
    document.getElementById('manager-total-stock').textContent = stocks.reduce((total, item) => total + Number(item.quantity || 0), 0).toLocaleString();
    document.getElementById('manager-goods-received').textContent = receipts
        .filter(item => item.status === 'Approved')
        .reduce((total, item) => total + (item.items || []).reduce((sum, detail) => sum + Number(detail.quantity || 0), 0), 0).toLocaleString();
    document.getElementById('manager-goods-dispatched').textContent = dispatches
        .filter(item => item.status === 'Approved')
        .reduce((total, item) => total + (item.items || []).reduce((sum, detail) => sum + Number(detail.quantity || 0), 0), 0).toLocaleString();

    const stockByProduct = new Map(stocks.map(item => [item.productId, item]));
    const lowStock = products.filter(product => {
        const stock = stockByProduct.get(product.productId);
        const minimumStockLevel = Number(product.minimumStockLevel || 0);
        return minimumStockLevel > 0 && Number(stock?.quantity || 0) <= minimumStockLevel;
    });
    const lowStockBody = document.getElementById('manager-low-stock');
    lowStockBody.replaceChildren();
    lowStock.forEach(product => {
        const stock = stockByProduct.get(product.productId);
        addRow('manager-low-stock', [product.productName, stock?.quantity ?? 0, product.minimumStockLevel]);
        lowStockBody.lastElementChild.cells[1].className = 'low-stock-quantity';
    });
    if (!lowStock.length) showEmptyRow('manager-low-stock', 3, 'No low-stock products.');
}

const loaders = {
    categories: loadCategories,
    suppliers: loadSuppliers,
    products: loadProducts,
    stocks: loadStocks,
    movements: loadMovements,
    receipts: loadReceipts,
    dispatches: loadDispatches,
    receivingDashboard: loadReceivingDashboard,
    managerDashboard: loadManagerDashboard
};

function values(form) {
    return Object.fromEntries(new FormData(form).entries());
}

function bindForm(formId, save, refreshAfterSave) {
    const form = document.getElementById(formId);
    if (!form) return;
    form.addEventListener('reset', () => {
        setTimeout(() => { if (form.elements.id) form.elements.id.value = ''; }, 0);
    });
    form.addEventListener('submit', event => {
        event.preventDefault();
        run('Saving', async () => {
            await save(form, values(form));
            form.reset();
            await refreshAfterSave();
        });
    });
}

bindForm('category-form', async (form, data) => {
    const id = data.id;
    delete data.id;
    await api(id ? `/api/categories/${id}` : '/api/categories', {
        method: id ? 'PUT' : 'POST', body: JSON.stringify(data)
    });
}, loadCategories);

bindForm('supplier-form', async (form, data) => {
    const id = data.id;
    delete data.id;
    await api(id ? `/api/suppliers/${id}` : '/api/suppliers', {
        method: id ? 'PUT' : 'POST', body: JSON.stringify(data)
    });
}, loadSuppliers);

bindForm('product-form', async (form, data) => {
    const id = data.id;
    delete data.id;
    data.categoryId = Number(data.categoryId);
    data.minimumStockLevel = Number(data.minimumStockLevel);
    await api(id ? `/api/products/${id}` : '/api/products', {
        method: id ? 'PUT' : 'POST', body: JSON.stringify(data)
    });
}, async () => Promise.all([loadProducts(), loadStocks()]));

bindForm('receipt-form', async (form, data) => {
    await api('/api/receipts', {
        method: 'POST',
        body: JSON.stringify({
            receiptNumber: data.receiptNumber,
            supplierId: Number(data.supplierId),
            items: [{ productId: Number(data.productId), quantity: Number(data.quantity) }]
        })
    });
}, loadReceipts);

bindForm('dispatch-form', async (form, data) => {
    await api('/api/dispatches', {
        method: 'POST',
        body: JSON.stringify({
            dispatchNumber: data.dispatchNumber,
            recipientName: data.recipientName,
            recipientAddress: data.recipientAddress,
            items: [{ productId: Number(data.productId), quantity: Number(data.quantity) }]
        })
    });
}, loadDispatches);

document.addEventListener('click', event => {
    const button = event.target.closest('button');
    if (!button) return;
    if (button.dataset.refresh) {
        run('Refreshing', loaders[button.dataset.refresh]);
        return;
    }

    const id = button.dataset.id;
    const action = button.dataset.action;
    if (!action) return;
    run('Processing action', async () => {
        if (action === 'edit-category') {
            setForm('category-form', cache.categories.find(item => String(item.categoryId) === id), {
                id: 'categoryId', categoryName: 'categoryName', description: 'description'
            });
        } else if (action === 'edit-supplier') {
            setForm('supplier-form', cache.suppliers.find(item => String(item.supplierId) === id), {
                id: 'supplierId', supplierName: 'supplierName', contactPerson: 'contactPerson',
                email: 'email', phone: 'phone', address: 'address'
            });
        } else if (action === 'edit-product') {
            setForm('product-form', cache.products.find(item => String(item.productId) === id), {
                id: 'productId', productName: 'productName', sku: 'sku', description: 'description',
                unitOfMeasure: 'unitOfMeasure', minimumStockLevel: 'minimumStockLevel', categoryId: 'categoryId'
            });
        } else if (action === 'delete-category' || action === 'delete-supplier') {
            if (!confirm('Delete this record?')) return;
            const type = action === 'delete-category' ? 'categories' : 'suppliers';
            await api(`/api/${type}/${id}`, { method: 'DELETE' });
            await loaders[type]();
        } else if (action === 'approve-receipt' || action === 'approve-dispatch') {
            const type = action === 'approve-receipt' ? 'receipts' : 'dispatches';
            await api(`/api/${type}/${id}/approve`, { method: 'POST' });
            if (document.getElementById('manager-dashboard')) await loadManagerDashboard();
            else await Promise.all([loaders[type](), loadStocks(), loadMovements()]);
        } else if (action === 'reject-receipt' || action === 'reject-dispatch') {
            const type = action === 'reject-receipt' ? 'receipts' : 'dispatches';
            const reason = prompt('Rejection reason:');
            if (reason === null) return;
            await api(`/api/${type}/${id}/reject`, { method: 'POST', body: JSON.stringify(reason) });
            if (document.getElementById('manager-dashboard')) await loadManagerDashboard();
            else await loaders[type]();
        }
    });
});

run('Loading page', async () => {
    const present = id => document.getElementById(id) !== null;
    if (present('manager-dashboard')) {
        await loadManagerDashboard();
        return;
    }
    const tasks = [];
    if (present('categories') || present('product-form')) tasks.push(loadCategories());
    if (present('suppliers') || present('receipt-form')) tasks.push(loadSuppliers());
    if (present('products') || present('product-form') || present('receipt-form') || present('dispatch-form')) tasks.push(loadProducts());
    if (present('stocks')) tasks.push(loadStocks());
    if (present('movements')) tasks.push(loadMovements());
    if (present('receipts') || present('receipt-form')) tasks.push(loadReceipts());
    if (present('dispatches') || present('dispatch-form')) tasks.push(loadDispatches());
    await Promise.all(tasks);
});
