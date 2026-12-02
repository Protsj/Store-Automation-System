/////////////////////////////////////////////////////////////////////////////////
// APPLICATION STATE & CONSTANTS
/////////////////////////////////////////////////////////////////////////////////
const SHOP_STORAGE_KEY = 'store_auto_selected_shop_id';

let state = {
    user: null,
    products: [],
    categories: [],
    shops: [],
    customers: [],
    receipts: [],
    activeReceiptId: null
};

let bubbleTimer = null;
let confirmCallback = null;

/////////////////////////////////////////////////////////////////////////////////
// HTTP API CLIENT & NOTIFICATIONS
/////////////////////////////////////////////////////////////////////////////////

/**
 * Sends an asynchronous JSON request to the backend REST API and throws on HTTP error.
 */
async function api(url, method = 'GET', body = null) {
    const opts = { method, headers: {} };
    if (body) {
        opts.headers['Content-Type'] = 'application/json';
        opts.body = JSON.stringify(body);
    }
    const res = await fetch(url, opts);
    const text = await res.text();
    const data = text ? JSON.parse(text) : null;
    if (!res.ok) throw new Error(data?.message || `Помилка запиту (${res.status})`);
    return data;
}

/**
 * Immediately hides any visible toast/speech bubble notification.
 */
function hideBubble() {
    clearTimeout(bubbleTimer);
    const bubble = document.getElementById('speechBubble');
    if (bubble) bubble.classList.add('hidden');
}

/**
 * Displays a green top-center success toast or a red anchored error bubble above the target element.
 */
function showBubble(msg, isError = false, targetEl = null) {
    const bubble = document.getElementById('speechBubble');
    bubble.textContent = msg;

    if (!isError) {
        bubble.className = 'speech-bubble success';
        bubble.style.left = '50%';
        bubble.style.top = '66px';
    } else {
        bubble.className = 'speech-bubble error';
        if (targetEl && typeof targetEl.getBoundingClientRect === 'function') {
            const rect = targetEl.getBoundingClientRect();
            let left = rect.left + rect.width / 2;
            let top = rect.top - 11;

            left = Math.max(165, Math.min(window.innerWidth - 165, left));
            if (top < 60) top = rect.bottom + 46;

            bubble.style.left = `${left}px`;
            bubble.style.top = `${top}px`;
        } else {
            bubble.style.left = '50%';
            bubble.style.top = '115px';
        }
    }

    clearTimeout(bubbleTimer);
    bubbleTimer = setTimeout(() => bubble.classList.add('hidden'), 3000);
}

/////////////////////////////////////////////////////////////////////////////////
// UNIVERSAL CONFIRMATION MODAL
/////////////////////////////////////////////////////////////////////////////////

/**
 * Opens the confirmation dialog with custom message, button labels, and async callback.
 */
function openConfirm(message, cancelLabel, okLabel, onConfirm) {
    hideBubble();
    document.getElementById('confirmMessage').textContent = message;
    document.getElementById('confirmCancelBtn').textContent = cancelLabel;
    document.getElementById('confirmOkBtn').textContent = okLabel;
    confirmCallback = onConfirm;
    document.getElementById('confirmModal').classList.remove('hidden');
}

/**
 * Closes the confirmation dialog and clears its pending callback.
 */
function closeConfirmModal() {
    document.getElementById('confirmModal').classList.add('hidden');
    confirmCallback = null;
}

document.getElementById('confirmOkBtn').addEventListener('click', async () => {
    const fn = confirmCallback;
    closeConfirmModal();
    if (fn) await fn();
});

/////////////////////////////////////////////////////////////////////////////////
// CLIENT-SIDE INPUT VALIDATION
/////////////////////////////////////////////////////////////////////////////////

/**
 * Validates customer full name length and allowed alphabetic characters.
 */
function validatePersonName(name) {
    const clean = (name || '').trim();
    if (clean.length < 2) return "Ім'я та прізвище мають містити мінімум 2 символи.";
    if (!/^[А-Яа-яІіЇїЄєҐґA-Za-z\s\-'’]+$/.test(clean))
        return "Ім'я та прізвище можуть містити тільки літери, пробіл, дефіс або апостроф.";
    return null;
}

/**
 * Validates Ukrainian mobile phone format (+380XXXXXXXXX or 0XXXXXXXXX).
 */
function validatePhone(phone) {
    const clean = (phone || '').trim().replace(/[\s\-()]/g, '');
    if (!/^(\+380\d{9}|0\d{9})$/.test(clean))
        return "Введіть коректний номер телефону (+380XXXXXXXXX або 0XXXXXXXXX).";
    return null;
}

/**
 * Validates entity titles (products, categories, shops) against empty or numeric-only values.
 */
function validateEntityTitle(title, label) {
    const clean = (title || '').trim();
    if (clean.length < 2) return `${label} має містити мінімум 2 символи.`;
    if (/^\d+$/.test(clean)) return `${label} не може складатися лише з цифр.`;
    return null;
}

/////////////////////////////////////////////////////////////////////////////////
// AUTHENTICATION & SESSION MANAGEMENT
/////////////////////////////////////////////////////////////////////////////////

document.getElementById('loginForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    await performLogin(
        document.getElementById('loginUser').value,
        document.getElementById('loginPass').value
    );
});

/**
 * Fills demo credentials and triggers login immediately.
 */
async function quickLogin(u, p) {
    document.getElementById('loginUser').value = u;
    document.getElementById('loginPass').value = p;
    await performLogin(u, p);
}

/**
 * Authenticates user credentials via /api/auth/login and initializes the workspace.
 */
async function performLogin(username, password) {
    const errEl = document.getElementById('loginError');
    errEl.classList.add('hidden');
    try {
        state.user = await api('/api/auth/login', 'POST', { username, password });
        showAuthenticatedUI();
        await initApp();
    } catch (err) {
        errEl.textContent = err.message;
        errEl.classList.remove('hidden');
    }
}

/**
 * Reveals the authenticated header and main application layout.
 */
function showAuthenticatedUI() {
    document.getElementById('loginOverlay').classList.add('hidden');
    document.getElementById('mainHeader').classList.remove('hidden');
    document.getElementById('mainContent').classList.remove('hidden');
}

/**
 * Hides workspace panels and displays the login overlay.
 */
function showLoginScreen() {
    hideBubble();
    document.getElementById('mainHeader').classList.add('hidden');
    document.getElementById('mainContent').classList.add('hidden');
    document.getElementById('profileDropdown').classList.add('hidden');
    document.getElementById('loginOverlay').classList.remove('hidden');
}

/**
 * Prompts user confirmation before signing out of the current session.
 */
function askLogoutConfirm() {
    document.getElementById('profileDropdown').classList.add('hidden');
    openConfirm(
        'Ви точно хочете вийти з поточного облікового запису?',
        'Залишитися',
        'Вийти',
        async () => {
            await api('/api/auth/logout', 'POST');
            state.user = null;
            state.activeReceiptId = null;
            showLoginScreen();
        }
    );
}

/**
 * Checks cookie authentication state on load, toggles Mainline-only testing controls, and initializes the workspace.
 */
async function checkSession() {
    const me = await api('/api/auth/me');
    state.isMainline = Boolean(me.isMainline);

    document.getElementById('quickLoginBox')?.classList.toggle('hidden', !state.isMainline);
    document.getElementById('seedDataBtn')?.classList.toggle('hidden', !state.isMainline);

    if (me.authenticated) {
        state.user = me;
        showAuthenticatedUI();
        await initApp();
    } else {
        showLoginScreen();
    }
}

/////////////////////////////////////////////////////////////////////////////////
// PROFILE DROPDOWN & WORKSPACE NAVIGATION
/////////////////////////////////////////////////////////////////////////////////

/**
 * Toggles visibility of the top-right user profile dropdown menu.
 */
function toggleProfileMenu(e) {
    e.stopPropagation();
    document.getElementById('profileDropdown').classList.toggle('hidden');
}

document.addEventListener('click', (e) => {
    const wrapper = document.querySelector('.profile-wrapper');
    if (wrapper && !wrapper.contains(e.target)) {
        document.getElementById('profileDropdown').classList.add('hidden');
    }
});

/**
 * Placeholder handler for the upcoming multi-language and app settings modal.
 */
function openSettingsPlaceholder() {
    document.getElementById('profileDropdown').classList.add('hidden');
    showBubble('Розділ налаштувань буде додано пізніше.', false);
}

/**
 * Configures role-specific avatars, navigation tabs, and loads initial store data.
 */
async function initApp() {
    const isAdmin = state.user.role === 'Admin';
    const roleLabel = isAdmin ? 'Адміністратор' : 'Касир';
    const initial = (state.user.username || 'U')[0].toUpperCase();
    const avatarClass = isAdmin ? 'avatar avatar-admin' : 'avatar avatar-cashier';

    const headerAv = document.getElementById('headerAvatar');
    const dropAv = document.getElementById('dropdownAvatar');
    headerAv.className = avatarClass;
    dropAv.className = avatarClass;
    headerAv.textContent = initial;
    dropAv.textContent = initial;

    document.getElementById('dropdownUsername').textContent = state.user.username;
    document.getElementById('dropdownRole').textContent = roleLabel;
    document.getElementById('menuOpenConsole').classList.toggle('hidden', !isAdmin);

    const nav = document.getElementById('navTabs');
    if (!isAdmin) {
        nav.innerHTML = `<button class="tab-btn active" onclick="switchTab('pos', this)">Робоче місце касира</button>`;
        switchTab('pos');
    } else {
        nav.innerHTML = `
            <button class="tab-btn active" onclick="switchTab('admin-products', this)">Склад та товари</button>
            <button class="tab-btn" onclick="switchTab('admin-receipts', this)">Чеки та звітність</button>
            <button class="tab-btn" onclick="switchTab('admin-entities', this)">Магазини та клієнти</button>
        `;
        switchTab('admin-products');
    }
    await reloadData();
}

/**
 * Switches the active workspace tab section and highlights its navigation button.
 */
function switchTab(tabId, btn) {
    hideBubble();
    document.querySelectorAll('.tab-content').forEach(el => el.classList.add('hidden'));
    document.getElementById(`tab-${tabId}`).classList.remove('hidden');
    if (btn) {
        document.querySelectorAll('.tab-btn').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
    }
}

/**
 * Fetches fresh store state from /api/bootstrap and re-renders all active views.
 */
async function reloadData() {
    const data = await api('/api/bootstrap');
    state.products = data.products;
    state.categories = data.categories;
    state.shops = data.shops;
    state.customers = data.customers;
    state.receipts = data.receipts;

    populateSelects();
    renderPosProducts();
    renderActiveReceipt();
    renderAdminProducts();
    renderAdminCategories();
    renderAdminReceipts();
    renderAdminEntities();
}

/////////////////////////////////////////////////////////////////////////////////
// SHARED SELECTORS, STORAGE & SORTING
/////////////////////////////////////////////////////////////////////////////////

/**
 * Persists the cashier's selected shop branch ID in browser localStorage.
 */
function saveSelectedShop() {
    const shopVal = document.getElementById('shopSelect').value;
    if (shopVal) localStorage.setItem(SHOP_STORAGE_KEY, shopVal);
}

/**
 * Filters the POS customer dropdown by trailing phone digits or customer name.
 */
function filterCustomersSelect() {
    const query = (document.getElementById('customerQuickSearch')?.value || '').trim().toLowerCase();
    const digitsOnly = query.replace(/\D/g, '');
    const sel = document.getElementById('customerSelect');
    const prevVal = sel.value;

    const matched = state.customers.filter(c => {
        if (!query) return true;
        const phoneDigits = c.phone.replace(/\D/g, '');
        const matchByDigits = (digitsOnly.length > 0 && phoneDigits.endsWith(digitsOnly)) ||
            (digitsOnly.length >= 3 && phoneDigits.includes(digitsOnly));
        const matchByName = c.name.toLowerCase().includes(query);
        return matchByDigits || matchByName;
    });

    if (matched.length === 0) {
        sel.innerHTML = `<option value="">Клієнта не знайдено</option>`;
        return;
    }

    sel.innerHTML = matched.map(c => `<option value="${c.id}">${c.name} (${c.phone})</option>`).join('');

    if (!query && prevVal && matched.some(c => String(c.id) === prevVal)) {
        sel.value = prevVal;
    } else {
        sel.value = String(matched[0].id);
    }
}

/**
 * Populates category, shop, customer, and open receipt dropdowns across POS and Admin views.
 */
function populateSelects() {
    const catOptions = `<option value="0">Усі категорії</option>` +
        state.categories.map(c => `<option value="${c.id}">${c.name}</option>`).join('');

    const posCat = document.getElementById('posCategoryFilter');
    const curPosCat = posCat.value;
    posCat.innerHTML = catOptions;
    if (curPosCat) posCat.value = curPosCat;

    const admCat = document.getElementById('adminCategoryFilter');
    const curAdmCat = admCat.value;
    admCat.innerHTML = catOptions;
    if (curAdmCat) admCat.value = curAdmCat;

    const plainCatOptions = state.categories.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
    document.getElementById('prodCategory').innerHTML = plainCatOptions;
    const editCatSel = document.getElementById('editProdCategory');
    if (editCatSel) editCatSel.innerHTML = plainCatOptions;

    const shopSel = document.getElementById('shopSelect');
    shopSel.innerHTML = state.shops.map(s => `<option value="${s.id}">${s.name} (${s.address})</option>`).join('');
    const savedShopId = localStorage.getItem(SHOP_STORAGE_KEY);
    if (savedShopId && state.shops.some(s => String(s.id) === savedShopId)) {
        shopSel.value = savedShopId;
    } else if (state.shops.length > 0) {
        localStorage.setItem(SHOP_STORAGE_KEY, String(state.shops[0].id));
    }

    const recShopFilter = document.getElementById('receiptShopFilter');
    const curShop = recShopFilter.value;
    recShopFilter.innerHTML = `<option value="0">Усі магазини</option>` +
        state.shops.map(s => `<option value="${s.id}">${s.name}</option>`).join('');
    if (curShop) recShopFilter.value = curShop;

    filterCustomersSelect();

    const openReceipts = state.receipts.filter(r => r.state === 1);
    const recSel = document.getElementById('openReceiptsSelect');
    recSel.innerHTML = openReceipts.length
        ? openReceipts.map(r => `<option value="${r.id}">Чек #${r.id} — ${r.customer?.name}</option>`).join('')
        : `<option value="">Немає відкритих чеків</option>`;

    if (openReceipts.some(r => r.id === state.activeReceiptId)) {
        recSel.value = state.activeReceiptId;
    } else {
        state.activeReceiptId = openReceipts.length ? openReceipts[0].id : null;
    }
}

/**
 * Returns a sorted copy of a product array according to the selected sort mode.
 */
function sortProductsList(list, sortMode) {
    const copy = [...list];
    switch (sortMode) {
        case 'name-asc': return copy.sort((a, b) => a.name.localeCompare(b.name, 'uk'));
        case 'price-asc': return copy.sort((a, b) => a.price - b.price);
        case 'price-desc': return copy.sort((a, b) => b.price - a.price);
        case 'stock-asc': return copy.sort((a, b) => a.count - b.count);
        case 'stock-desc': return copy.sort((a, b) => b.count - a.count);
        default: return copy.sort((a, b) => a.id - b.id);
    }
}

/////////////////////////////////////////////////////////////////////////////////
// CASHIER POS WORKSPACE (CATALOG, RECEIPTS & CHECKOUT)
/////////////////////////////////////////////////////////////////////////////////

/**
 * Filters, sorts, and renders product cards in the cashier POS catalog grid.
 */
function renderPosProducts() {
    const query = document.getElementById('posSearch').value.trim().toLowerCase();
    const catId = Number(document.getElementById('posCategoryFilter').value);
    const stockMode = document.getElementById('posStockFilter').value;
    const sortMode = document.getElementById('posSortFilter').value;

    let filtered = state.products.filter(p => {
        const matchesCat = !catId || p.category_id === catId;
        const matchesQuery = !query ||
            p.name.toLowerCase().includes(query) ||
            String(p.id) === query ||
            (p.info?.compositions || '').toLowerCase().includes(query);
        const matchesStock =
            stockMode === 'all' ||
            (stockMode === 'in' && p.count > 0) ||
            (stockMode === 'low' && p.count > 0 && p.count < 15) ||
            (stockMode === 'out' && p.count === 0);
        return matchesCat && matchesQuery && matchesStock;
    });

    filtered = sortProductsList(filtered, sortMode);
    document.getElementById('posResultsCount').textContent = `Знайдено: ${filtered.length} із ${state.products.length}`;

    const grid = document.getElementById('posProductGrid');
    grid.innerHTML = filtered.map(p => {
        const stockClass = p.count === 0 ? 'stock-out' : p.count < 15 ? 'stock-low' : 'stock-ok';
        const infoText = p.info ? `${p.info.calories} ккал | ${p.info.storage_conditions}` : '';
        return `
            <div class="prod-card">
                <div>
                    <span class="stock-badge ${stockClass}">Залишок: ${p.count} шт.</span>
                    <div class="prod-title" style="margin-top:6px;">${p.name}</div>
                    <div class="prod-meta" title="${p.info?.compositions || ''}">${infoText}</div>
                </div>
                <div class="prod-bottom">
                    <span class="price-tag">${p.price.toFixed(2)} грн</span>
                    <div class="prod-actions">
                        <button class="btn btn-outline btn-sm" onclick="openProductInfoModal(${p.id})">Інфо</button>
                        <button class="btn btn-primary btn-sm" ${p.count === 0 ? 'disabled' : ''} onclick="scanItem(${p.id}, 1, this)">Додати</button>
                    </div>
                </div>
            </div>
        `;
    }).join('');
}

/**
 * Opens the detailed product specification modal (composition, calories, storage) on the POS screen.
 */
function openProductInfoModal(productId) {
    const p = state.products.find(x => x.id === productId);
    if (!p) return;

    const catName = state.categories.find(c => c.id === p.category_id)?.name || 'Без категорії';
    const stockEl = document.getElementById('infoModalStock');
    stockEl.className = `stock-badge ${p.count === 0 ? 'stock-out' : p.count < 15 ? 'stock-low' : 'stock-ok'}`;
    stockEl.textContent = `Залишок: ${p.count} шт.`;

    document.getElementById('infoModalCategory').textContent = catName;
    document.getElementById('infoModalTitle').textContent = `${p.name} (ID: ${p.id})`;
    document.getElementById('infoModalPrice').textContent = `${p.price.toFixed(2)} грн`;
    document.getElementById('infoModalComp').textContent = p.info?.compositions || 'Інформація про склад не вказана.';
    document.getElementById('infoModalCal').textContent = p.info ? `${p.info.calories} ккал на 100 г` : 'Не вказано';
    document.getElementById('infoModalStorage').textContent = p.info?.storage_conditions || 'Стандартні умови зберігання';

    const addBtn = document.getElementById('infoModalAddBtn');
    addBtn.disabled = p.count === 0;
    addBtn.onclick = async () => {
        closeProductInfoModal();
        await scanItem(p.id, 1, document.getElementById('btnOpenNewReceipt'));
    };

    document.getElementById('productInfoModal').classList.remove('hidden');
}

/**
 * Closes the detailed product specification modal.
 */
function closeProductInfoModal() {
    document.getElementById('productInfoModal').classList.add('hidden');
}

/**
 * Switches the currently active open receipt on the POS panel.
 */
function selectReceipt(id) {
    state.activeReceiptId = id ? Number(id) : null;
    renderActiveReceipt();
}

/**
 * Opens a new receipt for the selected shop and customer.
 */
async function openNewReceipt(btnEl) {
    try {
        const shopId = Number(document.getElementById('shopSelect').value);
        const customerId = Number(document.getElementById('customerSelect').value);
        const rec = await api('/api/receipts', 'POST', { customerId, shopId });
        state.activeReceiptId = rec.id;
        showBubble(`Відкрито чек #${rec.id}.`, false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btnEl); }
}

/**
 * Adds a specified quantity of a product into the active receipt.
 */
async function scanItem(productId, count, btnEl) {
    if (!state.activeReceiptId) {
        showBubble('Спочатку відкрийте новий чек!', true, btnEl);
        return;
    }
    try {
        await api(`/api/receipts/${state.activeReceiptId}/scan`, 'POST', { productId, count });
        await reloadData();
    } catch (err) { showBubble(err.message, true, btnEl); }
}

/**
 * Decrements or removes a product item from the active receipt.
 */
async function removeItem(productId, count, btnEl) {
    try {
        await api(`/api/receipts/${state.activeReceiptId}/remove-item`, 'POST', { productId, count });
        await reloadData();
    } catch (err) { showBubble(err.message, true, btnEl); }
}

/**
 * Renders line items, totals, quick cash buttons, and payment controls for the active receipt.
 */
function renderActiveReceipt() {
    const area = document.getElementById('activeReceiptArea');
    const rec = state.receipts.find(r => r.id === state.activeReceiptId && r.state === 1);
    if (!rec) {
        area.innerHTML = `<p class="muted">Оберіть відкритий чек або створіть новий.</p>`;
        return;
    }

    const total = rec.items.reduce((sum, i) => sum + i.price * i.count, 0);
    const itemsHtml = rec.items.length
        ? rec.items.map(i => {
            const prod = state.products.find(p => p.id === i.product_id);
            return `
                <div class="r-item">
                    <div>
                        <strong>${prod?.name || 'Товар #' + i.product_id}</strong><br>
                        <small>${i.count} шт. x ${i.price.toFixed(2)} грн = <strong>${(i.count * i.price).toFixed(2)} грн</strong></small>
                    </div>
                    <div class="qty-controls">
                        <button class="btn btn-outline btn-sm" onclick="removeItem(${i.product_id}, 1, this)">-</button>
                        <span>${i.count}</span>
                        <button class="btn btn-outline btn-sm" onclick="scanItem(${i.product_id}, 1, this)">+</button>
                        <button class="btn btn-danger btn-sm" onclick="removeItem(${i.product_id}, ${i.count}, this)">Видалити</button>
                    </div>
                </div>
            `;
        }).join('')
        : `<p style="color:#64748b; text-align:center; padding:20px 0;">Чек порожній. Оберіть товари зліва.</p>`;

    area.innerHTML = `
        <div style="font-size:13px; color:#475569; margin-bottom:8px;">
            <strong>Чек #${rec.id}</strong> | ${rec.shop?.name} | Клієнт: ${rec.customer?.name}
        </div>
        <div class="receipt-items">${itemsHtml}</div>
        <div class="total-box">
            <div class="total-line"><span>До сплати:</span><span>${total.toFixed(2)} грн</span></div>
            <div class="quick-bills">
                <button class="btn btn-outline btn-sm" onclick="setCash(${total.toFixed(2)})">Без решти</button>
                <button class="btn btn-outline btn-sm" onclick="setCash(100)">100 грн</button>
                <button class="btn btn-outline btn-sm" onclick="setCash(200)">200 грн</button>
                <button class="btn btn-outline btn-sm" onclick="setCash(500)">500 грн</button>
                <button class="btn btn-outline btn-sm" onclick="setCash(1000)">1000 грн</button>
            </div>
            <div class="pay-row">
                <input type="number" id="cashInput" step="0.01" placeholder="Внесено готівки" oninput="calcChange(${total})">
                <button class="btn btn-success" onclick="payReceipt(${rec.id}, this)">Оплатити</button>
                <button class="btn btn-danger" onclick="cancelReceipt(${rec.id}, this)">Скасувати</button>
            </div>
            <div id="changePreview" style="margin-top:8px; font-size:13px; font-weight:600;"></div>
        </div>
    `;
}

/**
 * Populates the cash tendered input field and recalculates change preview.
 */
function setCash(amount) {
    const inp = document.getElementById('cashInput');
    inp.value = amount;
    inp.dispatchEvent(new Event('input'));
}

/**
 * Displays live customer change or remaining balance below the cash input.
 */
function calcChange(total) {
    const cash = Number(document.getElementById('cashInput').value || 0);
    const el = document.getElementById('changePreview');
    if (cash >= total && total > 0) {
        el.style.color = '#16a34a';
        el.textContent = `Решта покупцю: ${(cash - total).toFixed(2)} грн`;
    } else if (cash > 0) {
        el.style.color = '#dc2626';
        el.textContent = `Не вистачає: ${(total - cash).toFixed(2)} грн`;
    } else {
        el.textContent = '';
    }
}

/**
 * Submits cash payment for a receipt and opens the printable fiscal receipt modal.
 */
async function payReceipt(receiptId, btnEl) {
    try {
        const cashTendered = Number(document.getElementById('cashInput').value || 0);
        const res = await api(`/api/receipts/${receiptId}/pay`, 'POST', { cashTendered });
        showBubble(`Чек #${receiptId} оплачено.`, false);
        showFiscalReceiptModal(res.receipt, res.cashTendered, res.change);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btnEl); }
}

/**
 * Cancels an open receipt and restores stock quantities.
 */
async function cancelReceipt(receiptId, btnEl) {
    try {
        await api(`/api/receipts/${receiptId}/cancel`, 'POST');
        showBubble(`Чек #${receiptId} скасовано.`, false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btnEl); }
}

/**
 * Renders and displays the formatted paper fiscal receipt modal.
 */
function showFiscalReceiptModal(rec, cash = null, change = null) {
    const total = rec.items.reduce((s, i) => s + i.price * i.count, 0);
    const statusText = rec.state === 2 ? 'ОПЛАЧЕНО' : rec.state === 1 ? 'ВІДКРИТИЙ' : 'СКАСОВАНО';
    const rows = rec.items.length
        ? rec.items.map(i => {
            const p = state.products.find(x => x.id === i.product_id);
            return `<div style="display:flex;justify-content:space-between;gap:12px;margin:4px 0;">
                <span>${p?.name || 'Товар #' + i.product_id} x${i.count}</span>
                <span style="white-space:nowrap;">${(i.price * i.count).toFixed(2)}</span>
            </div>`;
        }).join('')
        : `<div style="text-align:center;color:#64748b;">Позиції відсутні</div>`;

    const cashRows = cash !== null
        ? `<div style="display:flex;justify-content:space-between;"><span>ГОТІВКА:</span><span>${cash.toFixed(2)} грн</span></div>
           <div style="display:flex;justify-content:space-between;"><span>РЕШТА:</span><span>${change.toFixed(2)} грн</span></div>`
        : `<div style="display:flex;justify-content:space-between;"><span>СТАТУС:</span><span>${statusText}</span></div>`;

    document.getElementById('fiscalReceiptContent').innerHTML = `
        <div style="text-align:center; border-bottom:1px dashed #000; padding-bottom:8px;">
            <strong>${rec.shop?.name || 'МАГАЗИН'}</strong><br>
            <small>${rec.shop?.address || ''}</small><br>
            <small>ФІСКАЛЬНИЙ ЧЕК #${rec.id}</small><br>
            <small>${new Date(rec.time).toLocaleString('uk-UA')}</small><br>
            <small>Покупець: ${rec.customer?.name || '-'}</small>
        </div>
        <div style="padding:10px 0; border-bottom:1px dashed #000; font-size:13px;">${rows}</div>
        <div style="padding-top:8px; font-size:14px;">
            <div style="display:flex;justify-content:space-between;"><strong>СУМА:</strong><strong>${total.toFixed(2)} грн</strong></div>
            ${cashRows}
        </div>
        <div style="text-align:center; margin-top:14px; font-size:12px;">Дякуємо за покупку!</div>
    `;
    document.getElementById('fiscalModal').classList.remove('hidden');
}

/**
 * Opens the fiscal receipt preview modal by receipt ID from the admin history tab.
 */
function viewReceiptById(receiptId) {
    const rec = state.receipts.find(r => r.id === receiptId);
    if (rec) showFiscalReceiptModal(rec);
}

/**
 * Closes the fiscal receipt modal.
 */
function closeFiscalModal() { document.getElementById('fiscalModal').classList.add('hidden'); }

/**
 * Opens the quick customer registration modal on the POS screen.
 */
function openNewCustomerModal() { document.getElementById('customerModal').classList.remove('hidden'); }

/**
 * Closes the quick customer registration modal.
 */
function closeCustomerModal() { document.getElementById('customerModal').classList.add('hidden'); }

document.getElementById('addCustomerForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSaveQuickCust');
    const name = document.getElementById('custName').value;
    const phone = document.getElementById('custPhone').value;

    const nameErr = validatePersonName(name);
    if (nameErr) { showBubble(nameErr, true, btn); return; }
    const phoneErr = validatePhone(phone);
    if (phoneErr) { showBubble(phoneErr, true, btn); return; }

    try {
        await api('/api/customers', 'POST', { name, phone });
        e.target.reset();
        closeCustomerModal();
        showBubble('Покупця додано.', false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btn); }
});

/////////////////////////////////////////////////////////////////////////////////
// ADMIN: PRODUCTS & INVENTORY MANAGEMENT
/////////////////////////////////////////////////////////////////////////////////

/**
 * Seeds sample dataset into an empty database via /api/seed.
 */
async function loadTestData(btnEl) {
    try {
        const res = await api('/api/seed', 'POST');
        showBubble(res.message, false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btnEl); }
}

/**
 * Resets all search, category, stock, and sort filters in the admin warehouse table.
 */
function resetAdminFilters() {
    document.getElementById('adminSearch').value = '';
    document.getElementById('adminCategoryFilter').value = '0';
    document.getElementById('adminStockFilter').value = 'all';
    document.getElementById('adminSortFilter').value = 'id-asc';
    renderAdminProducts();
}

/**
 * Renders the filtered and sorted warehouse inventory table and toggles the Mainline test-data button visibility.
 */
function renderAdminProducts() {
    const seedBtn = document.getElementById('seedDataBtn');
    if (seedBtn) seedBtn.classList.toggle('hidden', !state.isMainline || state.products.length > 0);

    const q = (document.getElementById('adminSearch')?.value || '').trim().toLowerCase();
    const catId = Number(document.getElementById('adminCategoryFilter')?.value || 0);
    const stockMode = document.getElementById('adminStockFilter')?.value || 'all';
    const sortMode = document.getElementById('adminSortFilter')?.value || 'id-asc';
    const tbody = document.getElementById('adminProductsTable');
    if (!tbody) return;

    let filtered = state.products.filter(p => {
        const matchesQuery = !q || p.name.toLowerCase().includes(q) || String(p.id) === q;
        const matchesCat = !catId || p.category_id === catId;
        const matchesStock =
            stockMode === 'all' ||
            (stockMode === 'ok' && p.count >= 15) ||
            (stockMode === 'low' && p.count > 0 && p.count < 15) ||
            (stockMode === 'out' && p.count === 0);
        return matchesQuery && matchesCat && matchesStock;
    });

    filtered = sortProductsList(filtered, sortMode);

    tbody.innerHTML = filtered.map(p => {
        const cat = state.categories.find(c => c.id === p.category_id)?.name || '-';
        const cls = p.count === 0 ? 'stock-out' : p.count < 15 ? 'stock-low' : 'stock-ok';
        return `
            <tr>
                <td>${p.id}</td>
                <td><strong>${p.name}</strong></td>
                <td>${cat}</td>
                <td>${p.price.toFixed(2)} грн</td>
                <td><span class="stock-badge ${cls}">${p.count} шт.</span></td>
                <td class="actions-cell">
                    <button class="btn btn-outline btn-sm" onclick="openStockModal(${p.id})">Керування</button>
                    <button class="btn btn-danger btn-sm" onclick="askDeleteProduct(${p.id}, '${p.name.replace(/'/g, "\\'")}', this)">Видалити</button>
                </td>
            </tr>
        `;
    }).join('');
}

/**
 * Opens the full product editor modal pre-filled with the selected product's data.
 */
function openStockModal(productId) {
    const p = state.products.find(x => x.id === productId);
    if (!p) return;
    document.getElementById('editProductId').value = p.id;
    document.getElementById('stockModalTitle').textContent = `Редагування: ${p.name}`;
    document.getElementById('stockModalSubtitle').textContent = `ID: ${p.id} | Поточний залишок на складі: ${p.count} шт.`;
    document.getElementById('editProdName').value = p.name;
    document.getElementById('editProdCategory').value = p.category_id;
    document.getElementById('editAddedCount').value = 0;
    document.getElementById('editNewPrice').value = p.price.toFixed(2);
    document.getElementById('editProdComp').value = p.info?.compositions || '';
    document.getElementById('editProdCal').value = p.info?.calories ?? 0;
    document.getElementById('editProdStorage').value = p.info?.storage_conditions || '';
    document.getElementById('stockModal').classList.remove('hidden');
}

/**
 * Closes the full product editor modal.
 */
function closeStockModal() {
    document.getElementById('stockModal').classList.add('hidden');
}

document.getElementById('stockModalForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSaveStock');
    const id = Number(document.getElementById('editProductId').value);
    const name = document.getElementById('editProdName').value;
    const categoryId = Number(document.getElementById('editProdCategory').value);
    const addedCount = Number(document.getElementById('editAddedCount').value || 0);
    const price = Number(document.getElementById('editNewPrice').value);
    const composition = document.getElementById('editProdComp').value;
    const calRaw = document.getElementById('editProdCal').value;
    const calories = calRaw === '' ? 0 : Number(calRaw);
    const storageConditions = document.getElementById('editProdStorage').value;

    const titleErr = validateEntityTitle(name, 'Назва товару');
    if (titleErr) { showBubble(titleErr, true, btn); return; }
    if (addedCount < 0) { showBubble("Кількість не може бути від'ємною.", true, btn); return; }
    if (price <= 0) { showBubble("Ціна має бути більшою за 0.", true, btn); return; }
    if (calories < 0) { showBubble("Калорійність не може бути від'ємною.", true, btn); return; }

    try {
        await api(`/api/products/${id}`, 'PUT', {
            name, categoryId, addedCount, price, composition, calories, storageConditions
        });
        closeStockModal();
        showBubble('Товар успішно оновлено.', false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btn); }
});

document.getElementById('addProductForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSubmitProduct');
    const name = document.getElementById('prodName').value;
    const categoryId = Number(document.getElementById('prodCategory').value);
    const count = Number(document.getElementById('prodCount').value);
    const price = Number(document.getElementById('prodPrice').value);
    const composition = document.getElementById('prodComp').value;
    const calRaw = document.getElementById('prodCal').value;
    const calories = calRaw === '' ? 0 : Number(calRaw);
    const storageConditions = document.getElementById('prodStorage').value;

    const titleErr = validateEntityTitle(name, 'Назва товару');
    if (titleErr) { showBubble(titleErr, true, btn); return; }
    if (!categoryId) { showBubble('Спочатку створіть категорію.', true, btn); return; }
    if (count <= 0) { showBubble('Кількість має бути більшою за 0.', true, btn); return; }
    if (price <= 0) { showBubble('Ціна має бути більшою за 0.', true, btn); return; }
    if (calories < 0) { showBubble("Калорійність не може бути від'ємною.", true, btn); return; }

    try {
        await api('/api/products', 'POST', {
            name, categoryId, count, price, composition, calories, storageConditions
        });
        e.target.reset();
        showBubble('Новий товар додано.', false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btn); }
});

/**
 * Prompts confirmation before deleting a single product.
 */
function askDeleteProduct(productId, productName, btnEl) {
    openConfirm(
        `Ви точно хочете видалити товар «${productName}»?`,
        'Скасувати',
        'Видалити',
        async () => {
            try {
                await api(`/api/products/${productId}`, 'DELETE');
                showBubble('Товар видалено.', false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/**
 * Prompts confirmation before deleting all products from inventory.
 */
function askDeleteAllProducts(btnEl) {
    openConfirm(
        'Ви точно хочете видалити всі товари зі складу?',
        'Скасувати',
        'Видалити все',
        async () => {
            try {
                const res = await api('/api/products/all', 'DELETE');
                showBubble(res.message, false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/////////////////////////////////////////////////////////////////////////////////
// ADMIN: CATEGORIES MANAGEMENT
/////////////////////////////////////////////////////////////////////////////////

/**
 * Renders category chips with individual delete buttons.
 */
function renderAdminCategories() {
    const container = document.getElementById('adminCategoriesList');
    if (!container) return;
    container.innerHTML = state.categories.map(c => `
        <span class="cat-chip">
            <span>${c.name}</span>
            <button type="button" class="cat-del-btn" title="Видалити категорію" onclick="askDeleteCategory(${c.id}, '${c.name.replace(/'/g, "\\'")}', this)">x</button>
        </span>
    `).join('');
}

document.getElementById('addCategoryForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSubmitCategory');
    const name = document.getElementById('catName').value;

    const titleErr = validateEntityTitle(name, 'Назва категорії');
    if (titleErr) { showBubble(titleErr, true, btn); return; }

    try {
        await api('/api/categories', 'POST', { name });
        e.target.reset();
        showBubble('Категорію створено.', false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btn); }
});

/**
 * Prompts confirmation before deleting a single category.
 */
function askDeleteCategory(id, name, btnEl) {
    openConfirm(
        `Ви точно хочете видалити категорію «${name}»?`,
        'Скасувати',
        'Видалити',
        async () => {
            try {
                await api(`/api/categories/${id}`, 'DELETE');
                showBubble('Категорію видалено.', false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/**
 * Prompts confirmation before deleting all categories.
 */
function askDeleteAllCategories(btnEl) {
    openConfirm(
        'Ви точно хочете видалити всі категорії?',
        'Скасувати',
        'Видалити все',
        async () => {
            try {
                const res = await api('/api/categories/all', 'DELETE');
                showBubble(res.message, false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/////////////////////////////////////////////////////////////////////////////////
// ADMIN: RECEIPTS HISTORY & ANALYTICS
/////////////////////////////////////////////////////////////////////////////////

/**
 * Calculates revenue KPI cards and renders the filtered receipt history grid.
 */
function renderAdminReceipts() {
    const paid = state.receipts.filter(r => r.state === 2);
    const canceled = state.receipts.filter(r => r.state === 3);
    const revenue = paid.reduce((sum, r) => sum + r.items.reduce((s, i) => s + i.price * i.count, 0), 0);
    const avg = paid.length ? revenue / paid.length : 0;

    document.getElementById('analyticsCards').innerHTML = `
        <div class="stat-card"><span>Загальний виторг</span><strong>${revenue.toFixed(2)} грн</strong></div>
        <div class="stat-card"><span>Оплачених чеків</span><strong>${paid.length}</strong></div>
        <div class="stat-card"><span>Середній чек</span><strong>${avg.toFixed(2)} грн</strong></div>
        <div class="stat-card"><span>Скасованих чеків</span><strong>${canceled.length}</strong></div>
    `;

    const query = (document.getElementById('receiptSearch')?.value || '').trim().toLowerCase();
    const shopFilter = Number(document.getElementById('receiptShopFilter')?.value || 0);
    const statusFilter = document.getElementById('receiptStatusFilter')?.value || 'all';
    const sortFilter = document.getElementById('receiptSortFilter')?.value || 'date-desc';

    let list = state.receipts.filter(r => {
        const matchesStatus = statusFilter === 'all' || String(r.state) === statusFilter;
        const matchesShop = !shopFilter || r.shop_id === shopFilter;
        const productNames = r.items.map(i => state.products.find(p => p.id === i.product_id)?.name || '').join(' ').toLowerCase();
        const matchesQuery = !query ||
            String(r.id) === query ||
            (r.customer?.name || '').toLowerCase().includes(query) ||
            productNames.includes(query);
        return matchesStatus && matchesShop && matchesQuery;
    });

    list = [...list].sort((a, b) => {
        const sumA = a.items.reduce((s, i) => s + i.price * i.count, 0);
        const sumB = b.items.reduce((s, i) => s + i.price * i.count, 0);
        switch (sortFilter) {
            case 'date-asc': return new Date(a.time) - new Date(b.time);
            case 'sum-desc': return sumB - sumA;
            case 'sum-asc': return sumA - sumB;
            default: return new Date(b.time) - new Date(a.time);
        }
    });

    document.getElementById('receiptsResultsCount').textContent = `Показано: ${list.length} із ${state.receipts.length}`;

    document.getElementById('adminReceiptsList').innerHTML = list.map(r => {
        const statusBadge = r.state === 2
            ? `<span class="receipt-status-badge status-paid">Оплачено</span>`
            : r.state === 1
                ? `<span class="receipt-status-badge status-open">Відкритий</span>`
                : `<span class="receipt-status-badge status-canceled">Скасовано</span>`;

        const total = r.items.reduce((s, i) => s + i.price * i.count, 0);
        const items = r.items.map(i => {
            const p = state.products.find(x => x.id === i.product_id);
            return `<li>${p?.name || '#' + i.product_id} — ${i.count} шт. x ${i.price.toFixed(2)} грн</li>`;
        }).join('');

        return `
            <div class="hist-card">
                <div>
                    <div style="display:flex;justify-content:space-between;align-items:center;">
                        <strong>Чек #${r.id} (${r.shop?.name})</strong>
                        ${statusBadge}
                    </div>
                    <div style="color:#64748b;margin:6px 0;">Покупець: ${r.customer?.name} | ${new Date(r.time).toLocaleString('uk-UA')}</div>
                    <ul style="padding-left:18px;margin:6px 0;">${items || '<li>Порожній чек</li>'}</ul>
                </div>
                <div class="hist-card-footer">
                    <strong>Разом: ${total.toFixed(2)} грн</strong>
                    <div class="actions-cell">
                        <button class="btn btn-outline btn-sm" onclick="viewReceiptById(${r.id})">Переглянути чек</button>
                        <button class="btn btn-danger btn-sm" onclick="askDeleteReceipt(${r.id}, this)">Видалити</button>
                    </div>
                </div>
            </div>
        `;
    }).join('');
}

/**
 * Prompts confirmation before deleting a single receipt from history.
 */
function askDeleteReceipt(receiptId, btnEl) {
    openConfirm(
        `Ви точно хочете видалити чек #${receiptId}?`,
        'Скасувати',
        'Видалити',
        async () => {
            try {
                await api(`/api/receipts/${receiptId}`, 'DELETE');
                showBubble(`Чек #${receiptId} видалено.`, false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/**
 * Prompts confirmation before deleting all receipts from history.
 */
function askDeleteAllReceipts(btnEl) {
    openConfirm(
        'Ви точно хочете видалити всі чеки з історії?',
        'Скасувати',
        'Видалити все',
        async () => {
            try {
                const res = await api('/api/receipts/all', 'DELETE');
                showBubble(res.message, false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/////////////////////////////////////////////////////////////////////////////////
// ADMIN: SHOPS & CUSTOMERS MANAGEMENT
/////////////////////////////////////////////////////////////////////////////////

/**
 * Renders the store branches table and registered customers table.
 */
function renderAdminEntities() {
    const shopsBody = document.getElementById('adminShopsTable');
    if (shopsBody) {
        shopsBody.innerHTML = state.shops.map(s => {
            const recCount = state.receipts.filter(r => r.shop_id === s.id).length;
            return `
                <tr>
                    <td>${s.id}</td>
                    <td><strong>${s.name}</strong></td>
                    <td>${s.address}</td>
                    <td>${recCount}</td>
                    <td>
                        <button class="btn btn-danger btn-sm" onclick="askDeleteShop(${s.id}, '${s.name.replace(/'/g, "\\'")}', this)">Видалити</button>
                    </td>
                </tr>
            `;
        }).join('');
    }

    const custBody = document.getElementById('adminCustomersTable');
    if (custBody) {
        custBody.innerHTML = state.customers.map(c => {
            const recCount = state.receipts.filter(r => r.customer_id === c.id).length;
            return `
                <tr>
                    <td>${c.id}</td>
                    <td><strong>${c.name}</strong></td>
                    <td>${c.phone}</td>
                    <td>${recCount}</td>
                    <td>
                        <button class="btn btn-danger btn-sm" onclick="askDeleteCustomer(${c.id}, '${c.name.replace(/'/g, "\\'")}', this)">Видалити</button>
                    </td>
                </tr>
            `;
        }).join('');
    }
}

document.getElementById('addShopForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSubmitShop');
    const name = document.getElementById('newShopName').value;
    const address = document.getElementById('newShopAddress').value;

    const nameErr = validateEntityTitle(name, 'Назва магазину');
    if (nameErr) { showBubble(nameErr, true, btn); return; }
    if ((address || '').trim().length < 5) {
        showBubble('Адреса магазину має містити мінімум 5 символів.', true, btn);
        return;
    }

    try {
        await api('/api/shops', 'POST', { name, address });
        e.target.reset();
        showBubble('Магазин додано.', false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btn); }
});

/**
 * Prompts confirmation before deleting a single store branch.
 */
function askDeleteShop(shopId, shopName, btnEl) {
    openConfirm(
        `Ви точно хочете видалити магазин «${shopName}»?`,
        'Скасувати',
        'Видалити',
        async () => {
            try {
                await api(`/api/shops/${shopId}`, 'DELETE');
                showBubble('Магазин видалено.', false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/**
 * Prompts confirmation before deleting all store branches.
 */
function askDeleteAllShops(btnEl) {
    openConfirm(
        'Ви точно хочете видалити всі магазини?',
        'Скасувати',
        'Видалити все',
        async () => {
            try {
                const res = await api('/api/shops/all', 'DELETE');
                showBubble(res.message, false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

document.getElementById('adminAddCustomerForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const btn = document.getElementById('btnSubmitAdminCust');
    const name = document.getElementById('adminCustName').value;
    const phone = document.getElementById('adminCustPhone').value;

    const nameErr = validatePersonName(name);
    if (nameErr) { showBubble(nameErr, true, btn); return; }
    const phoneErr = validatePhone(phone);
    if (phoneErr) { showBubble(phoneErr, true, btn); return; }

    try {
        await api('/api/customers', 'POST', { name, phone });
        e.target.reset();
        showBubble('Покупця додано.', false);
        await reloadData();
    } catch (err) { showBubble(err.message, true, btn); }
});

/**
 * Prompts confirmation before deleting a single customer.
 */
function askDeleteCustomer(customerId, customerName, btnEl) {
    openConfirm(
        `Ви точно хочете видалити покупця «${customerName}»?`,
        'Скасувати',
        'Видалити',
        async () => {
            try {
                await api(`/api/customers/${customerId}`, 'DELETE');
                showBubble('Покупця видалено.', false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/**
 * Prompts confirmation before deleting all customers.
 */
function askDeleteAllCustomers(btnEl) {
    openConfirm(
        'Ви точно хочете видалити всіх покупців?',
        'Скасувати',
        'Видалити все',
        async () => {
            try {
                const res = await api('/api/customers/all', 'DELETE');
                showBubble(res.message, false);
                await reloadData();
            } catch (err) { showBubble(err.message, true, btnEl); }
        }
    );
}

/////////////////////////////////////////////////////////////////////////////////
// SYSTEM LOG CONSOLE & .TXT EXPORT
/////////////////////////////////////////////////////////////////////////////////

/**
 * Opens the live Serilog console modal for administrators.
 */
async function openConsoleModal() {
    document.getElementById('profileDropdown').classList.add('hidden');
    if (state.user?.role !== 'Admin') return;
    document.getElementById('consoleModal').classList.remove('hidden');
    await pollLogs();
}

/**
 * Closes the system log console modal.
 */
function closeConsoleModal() {
    document.getElementById('consoleModal').classList.add('hidden');
}

/**
 * Polls /api/logs every 2 seconds while the console modal is open and auto-scrolls to newest entries.
 */
async function pollLogs() {
    if (state.user?.role !== 'Admin') return;
    const modal = document.getElementById('consoleModal');
    if (modal.classList.contains('hidden')) return;

    try {
        const logs = await api('/api/logs');
        const out = document.getElementById('consoleOutput');
        const wasAtBottom = out.scrollHeight - out.scrollTop <= out.clientHeight + 30;
        out.innerHTML = logs.map(l => {
            const cls = l.level === 'ERROR' || l.level === 'FATAL' ? 'log-err' : 'log-inf';
            return `<div><span style="color:#64748b">[${l.timestamp}]</span> <span class="${cls}">[${l.level}]</span> ${l.message}</div>`;
        }).join('');
        if (wasAtBottom) out.scrollTop = out.scrollHeight;
    } catch { }
}

/**
 * Clears the server in-memory log buffer and refreshes the console display.
 */
async function clearLogs() {
    await api('/api/logs/clear', 'POST');
    await pollLogs();
}

/**
 * Downloads the current in-memory log buffer as a timestamped UTF-8 .txt file.
 */
async function downloadLogsTxt() {
    document.getElementById('profileDropdown').classList.add('hidden');
    try {
        const logs = await api('/api/logs');
        const lines = logs.length
            ? logs.map(l => `[${l.timestamp}] [${l.level}] ${l.message}`).join('\n')
            : 'Журнал подій порожній.';

        const blob = new Blob([lines], { type: 'text/plain;charset=utf-8' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        const now = new Date().toISOString().slice(0, 16).replace('T', '_').replace(':', '-');
        a.href = url;
        a.download = `store_logs_${now}.txt`;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
        showBubble('Файл логів (.txt) збережено.', false);
    } catch (err) {
        showBubble('Не вдалося сформувати файл логів.', true);
    }
}

/////////////////////////////////////////////////////////////////////////////////
// APPLICATION BOOTSTRAP
/////////////////////////////////////////////////////////////////////////////////
setInterval(pollLogs, 2000);
checkSession();