const API = '/api';

let activeOrdersData = [];
let archiveOrdersData = [];
let currentReportTab = 'active';

document.addEventListener('DOMContentLoaded', () => {
    const user = showUserInfo();
    applyRoleRules(user);

    loadReportStats();
    loadActiveOrders();
    const form = document.getElementById('reportPeriod');
    form.addEventListener('submit', event => {
        event.preventDefault();
        const from = document.getElementById('periodFrom').value;
        const to = document.getElementById('periodTo').value;
        if (from && to && from > to) return showToast('Проверьте границы периода', 'warning');
        period = { from, to };
        refreshReport();
    });
    form.addEventListener('reset', () => {
        period = {};
        setTimeout(refreshReport, 0);
    });
    document.getElementById('lateOnly').addEventListener('change', refreshReport);
});

async function loadReportStats() {
    try {
        const res = await fetch(`${API}/zakazy/stats`);
        if (!res.ok) throw new Error('Ошибка загрузки статистики');

        const stats = await res.json();

        if (stats.currentMonth) {
            document.getElementById('curMonthTitle').textContent = `Текущий: ${stats.currentMonth.name}`;
            const curRateEl = document.getElementById('curAdherenceRate');
            curRateEl.textContent = stats.currentMonth.total ? `${stats.currentMonth.adherenceRate}%` : 'Нет данных';
            curRateEl.className = `kpi-adherence-rate ${getRateClass(stats.currentMonth.adherenceRate)}`;

            document.getElementById('curTotal').textContent = stats.currentMonth.total;
            document.getElementById('curOnTime').textContent = stats.currentMonth.onTime;
            document.getElementById('curOverdue').textContent = stats.currentMonth.overdue;
        }

        if (stats.prevMonth) {
            document.getElementById('prevMonthTitle').textContent = `Прошлый: ${stats.prevMonth.name}`;
            const prevRateEl = document.getElementById('prevAdherenceRate');
            prevRateEl.textContent = stats.prevMonth.total ? `${stats.prevMonth.adherenceRate}%` : 'Нет данных';
            prevRateEl.className = `kpi-adherence-rate ${getRateClass(stats.prevMonth.adherenceRate)}`;

            document.getElementById('prevTotal').textContent = stats.prevMonth.total;
            document.getElementById('prevOnTime').textContent = stats.prevMonth.onTime;
            document.getElementById('prevOverdue').textContent = stats.prevMonth.overdue;
        }
    } catch (err) {
        console.error('Ошибка загрузки KPI:', err);
    }
}

function getRateClass(rate) {
    if (rate >= 90) return 'good';
    if (rate >= 75) return 'warning';
    return 'danger';
}

async function loadActiveOrders() {
    try {
        const response = await fetch(`${API}/zakazy`);
        if (!response.ok) throw new Error('Ошибка загрузки заказов');

        activeOrdersData = await response.json();
        refreshReport();
    } catch (err) {
        console.error(err);
        document.getElementById('reportsTable').innerHTML = 
            '<tr><td colspan="6" style="text-align:center; color:#ef4444; padding:28px;">Ошибка загрузки заказов</td></tr>';
    }
}

async function loadArchiveOrders() {
    try {
        const response = await fetch(`${API}/zakazy/history`);
        if (!response.ok) throw new Error('Ошибка загрузки архива');

        archiveOrdersData = await response.json();
        if (currentReportTab === 'archive') {
            renderArchiveOrdersTable(archiveOrdersData);
        }
    } catch (err) {
        console.error(err);
        document.getElementById('reportsTable').innerHTML = 
            '<tr><td colspan="7" style="text-align:center; color:#ef4444; padding:28px;">Ошибка загрузки архива</td></tr>';
    }
}

function switchReportTab(tab) {
    currentReportTab = tab;

    const tabActive = document.getElementById('tabActiveOrders');
    const tabArchive = document.getElementById('tabArchiveOrders');

    if (tab === 'active') {
        tabActive.classList.add('active');
        tabArchive.classList.remove('active');
        renderActiveOrdersTable(activeOrdersData);
    } else {
        tabArchive.classList.add('active');
        tabActive.classList.remove('active');
        if (archiveOrdersData.length === 0) {
            loadArchiveOrders();
        } else {
            renderArchiveOrdersTable(archiveOrdersData);
        }
    }
}

let period = {};
function inPeriod(order) {
    return (!period.from || order.planDataOtgruzki >= period.from) &&
        (!period.to || order.planDataOtgruzki <= period.to);
}

function shipped(order) {
    return Boolean(order.factDataOtgruzki) || ['отгружен', 'завершён'].includes(order.status);
}

function late(order) {
    if (order.factDataOtgruzki) return order.factDataOtgruzki > order.planDataOtgruzki;
    return !shipped(order) && order.planDataOtgruzki < new Date().toLocaleDateString('sv-SE');
}

function refreshReport() {
    const rows = activeOrdersData.filter(inPeriod);
    document.getElementById('totalCount').textContent = rows.length;
    document.getElementById('doneCount').textContent = rows.filter(shipped).length;
    document.getElementById('overdueCount').textContent = rows.filter(late).length;
    document.getElementById('comparisonGrid').hidden = Boolean(period.from || period.to);
    if (currentReportTab === 'active') renderActiveOrdersTable(activeOrdersData);
    else renderArchiveOrdersTable(archiveOrdersData);
}

function renderActiveOrdersTable(orders) {
    orders = orders.filter(o => !shipped(o) && inPeriod(o) &&
        (!document.getElementById('lateOnly').checked || late(o)));
    const thead = document.getElementById('reportsTableHead');
    thead.innerHTML = `
        <tr>
            <th style="width: 80px;">Номер</th>
            <th>Контрагент (клиент)</th>
            <th style="width: 150px;">Дата приёма</th>
            <th style="width: 160px;">План отгрузки</th>
            <th style="width: 160px;">Остаток дней</th>
            <th style="width: 150px;">Текущий статус</th>
        </tr>
    `;

    const tbody = document.getElementById('reportsTable');
    tbody.innerHTML = '';

    if (!orders || orders.length === 0) {
        tbody.innerHTML = '<tr><td colspan="6" style="text-align:center; padding:32px;">Заказы в производстве отсутствуют</td></tr>';
        return;
    }

    orders.forEach(order => {
        const daysLeft = remainingDays(order.planDataOtgruzki);

        let badgeClass = 'yellow';
        if (order.status === 'завершён' || order.status === 'отгружен') badgeClass = 'green';
        if (order.status === 'просрочен' || daysLeft < 0) badgeClass = 'red';

        const daysText = (order.status === 'завершён' || order.status === 'отгружен')
            ? 'Закрыт'
            : (daysLeft < 0 ? `Просрочен на ${Math.abs(daysLeft)} дн.` : `${daysLeft} дн.`);

        const row = document.createElement('tr');
        row.innerHTML = `
            <td class="mono" style="font-weight:700;">#${order.id}</td>
            <td style="font-weight:600;">${escapeHtml(order.klient?.fioNazvanie ?? '—')}</td>
            <td class="mono" style="color:var(--text-secondary);">${order.dataPriema}</td>
            <td class="mono" style="font-weight:600;">${order.planDataOtgruzki}</td>
            <td>
                <span class="urgency-indicator urgency-${badgeClass}">
                    <span class="dot"></span>
                    <span>${daysText}</span>
                </span>
            </td>
            <td><span style="font-weight:600; color:var(--text-secondary);">${order.status}</span></td>
        `;
        tbody.appendChild(row);
    });
}

function renderArchiveOrdersTable(orders) {
    orders = orders.filter(o => inPeriod(o) &&
        (!document.getElementById('lateOnly').checked || late(o)));
    const thead = document.getElementById('reportsTableHead');
    thead.innerHTML = `
        <tr>
            <th style="width: 80px;">Номер</th>
            <th>Клиент / Заказчик</th>
            <th style="width: 130px;">Принят</th>
            <th style="width: 130px;">План. срок</th>
            <th style="width: 130px;">Факт отгрузки</th>
            <th style="width: 160px;">Соблюдение срока</th>
            <th style="width: 140px;">Предоплата (${BEL_RUBLE_SVG})</th>
        </tr>
    `;

    const tbody = document.getElementById('reportsTable');
    tbody.innerHTML = '';

    if (!orders || orders.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" style="text-align:center; padding:32px;">В архиве пока нет отгруженных заказов</td></tr>';
        return;
    }

    orders.forEach(order => {
        let deadlineBadge;
        if (order.wasOnTime) {
            deadlineBadge = `
                <span class="urgency-indicator urgency-green">
                    <span class="dot"></span>
                    <span>Отгружен в срок</span>
                </span>
            `;
        } else {
            deadlineBadge = `
                <span class="urgency-indicator urgency-red">
                    <span class="dot"></span>
                    <span>Задержка ${order.delayDays} дн.</span>
                </span>
            `;
        }

        const factDateFormatted = order.factDataOtgruzki 
            ? formatDateDisplay(order.factDataOtgruzki)
            : 'Дата не указана';

        const row = document.createElement('tr');
        row.innerHTML = `
            <td class="mono" style="font-weight:700;">#${order.id}</td>
            <td style="font-weight:600;">${escapeHtml(order.klientFio)}</td>
            <td class="mono" style="color:var(--text-secondary);">${formatDateDisplay(order.dataPriema)}</td>
            <td class="mono" style="color:var(--text-secondary);">${formatDateDisplay(order.planDataOtgruzki)}</td>
            <td class="mono" style="font-weight:700; color:var(--text-main);">${factDateFormatted}</td>
            <td>${deadlineBadge}</td>
            <td class="mono" style="font-weight:600;">${formatByn(order.summaPredoplaty)}</td>
        `;
        tbody.appendChild(row);
    });
}

function formatDateDisplay(dateStr) {
    if (!dateStr) return '—';
    const parts = dateStr.split('-');
    if (parts.length === 3) return `${parts[2]}.${parts[1]}.${parts[0]}`;
    return dateStr;
}

function escapeHtml(str) {
    if (!str) return '';
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
}