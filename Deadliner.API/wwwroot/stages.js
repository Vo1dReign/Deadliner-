const API = '/api';

const urlParams = new URLSearchParams(window.location.search);
const zakazId = urlParams.get('zakazId');

let currentStages = [];
let allEmployees = [];
let allCatalogStages = [];
let currentOrder = null;

document.addEventListener('DOMContentLoaded', () => {
    const user = showUserInfo();
    applyRoleRules(user);

    if (!zakazId) {
        showToast('Заказ не выбран!', 'warning', 'Предупреждение');
        setTimeout(() => { window.location.href = 'index.html'; }, 1200);
        return;
    }

    document.getElementById('orderTitle').textContent = `Технологический маршрут заказа №${zakazId}`;
    loadEmployees();
    loadCatalogStages();
    loadStages();
});

async function loadEmployees() {
    try {
        const res = await fetch(`${API}/sotrudniki`);
        if (res.ok) {
            allEmployees = await res.json();
        }
    } catch (e) {
        console.error('Ошибка загрузки сотрудников:', e);
    }
}

async function loadCatalogStages() {
    try {
        const res = await fetch(`${API}/etapproizvodstva`);
        if (res.ok) {
            allCatalogStages = await res.json();
        }
    } catch (e) {
        console.error('Ошибка загрузки регламента операций:', e);
    }
}

async function loadStages() {
    try {
        const [stagesRes, orderRes] = await Promise.all([
            fetch(`${API}/etapyzakaza/zakaz/${zakazId}`),
            fetch(`${API}/zakazy/${zakazId}`)
        ]);

        if (orderRes.ok) {
            currentOrder = await orderRes.json();
            const mgrFio = currentOrder.menedzher?.fio ?? (currentOrder.idMenedzhera ? `Сотрудник #${currentOrder.idMenedzhera}` : 'Не назначен');
            const mgrRole = currentOrder.menedzher?.rol?.nazvanie ? ` • ${currentOrder.menedzher.rol.nazvanie}` : '';
            const clientName = currentOrder.klient?.fioNazvanie ? ` | Заказчик: ${currentOrder.klient.fioNazvanie}` : '';
            document.getElementById('orderTitle').textContent = `Технологический маршрут заказа №${zakazId}${clientName} (Менеджер: ${mgrFio}${mgrRole})`;
        }

        if (!stagesRes.ok) throw new Error('Ошибка загрузки этапов');
        
        currentStages = await stagesRes.json();

        const progressBox = document.getElementById('progressBox');
        const emptyPanel = document.getElementById('emptyStagesPanel');
        const tablePanel = document.getElementById('stagesTablePanel');

        if (!currentStages || currentStages.length === 0) {
            if (progressBox) progressBox.style.display = 'none';
            if (tablePanel) tablePanel.style.display = 'none';
            if (emptyPanel) emptyPanel.style.display = 'block';
        } else {
            if (progressBox) progressBox.style.display = 'block';
            if (tablePanel) tablePanel.style.display = 'block';
            if (emptyPanel) emptyPanel.style.display = 'none';
            renderProgress(currentStages);
            renderTable(currentStages);
        }

        const user = JSON.parse(localStorage.getItem('user')) || {};
        applyRoleRules(user);
    } catch (err) {
        console.error(err);
        showToast('Не удалось загрузить технологический маршрут заказа', 'error');
    }
}

function renderProgress(stages) {
    const track = document.getElementById('progressTrack');
    const percentEl = document.getElementById('progressPercent');
    if (!track) return;
    track.innerHTML = '';

    if (!stages || stages.length === 0) {
        percentEl.textContent = '0%';
        return;
    }

    const doneCount = stages.filter(s => s.status === 'завершён').length;
    const percent = Math.round((doneCount / stages.length) * 100);
    percentEl.textContent = `${percent}% (${doneCount} из ${stages.length} выполнено)`;

    stages.forEach(item => {
        const step = document.createElement('div');
        step.className = 'progress-step';

        if (item.status === 'завершён') {
            step.classList.add('done');
        } else if (item.status === 'в работе') {
            step.classList.add('current');
        }

        step.textContent = item.etap?.nazvanie ?? `Этап #${item.idEtapa}`;
        track.appendChild(step);
    });
}

function renderTable(stages) {
    const tbody = document.getElementById('stagesTable');
    tbody.innerHTML = '';

    if (!stages || stages.length === 0) {
        return;
    }

    const user = JSON.parse(localStorage.getItem('user')) || {};
    const isSupervisor = user.idRoli === 1 || user.rol === 'Администратор' || (user.rol && user.rol.toLowerCase().includes('начальник'));
    const isOrderManager = currentOrder && (currentOrder.idMenedzhera === user.id);
    const canManageStages = isSupervisor || isOrderManager;

    const todayStr = new Date().toISOString().slice(0, 10);

    stages.forEach((item, index) => {
        const isDone = item.status === 'завершён';
        const isDirectAssignee = item.idSotrudnika === user.id;
        const isRoleMatch = !item.idSotrudnika && (!item.etap?.idRoliOtvetstvennogo || item.etap?.idRoliOtvetstvennogo === user.idRoli);
        const canComplete = isSupervisor || isDirectAssignee || isRoleMatch;

        // Расчет соблюдения мини-дедлайна
        let deadlineBadge = `<span class="mono">${formatDateDisplay(item.planData)}</span>`;
        if (isDone) {
            const planD = new Date(item.planData);
            const factD = new Date(item.factData || item.planData);
            if (factD <= planD) {
                deadlineBadge += ` <span style="color:var(--status-green); font-size:11px; font-weight:700;">(в срок)</span>`;
            } else {
                const diffDays = Math.ceil((factD - planD) / (1000 * 60 * 60 * 24));
                deadlineBadge += ` <span style="color:var(--status-red); font-size:11px; font-weight:700;">(+${diffDays} дн.)</span>`;
            }
        } else {
            const planD = new Date(item.planData);
            const nowD = new Date(todayStr);
            const left = Math.ceil((planD - nowD) / (1000 * 60 * 60 * 24));
            if (left < 0) {
                deadlineBadge += ` <span style="color:var(--status-red); font-size:11px; font-weight:700;">(просрочен)</span>`;
            } else if (left <= 2) {
                deadlineBadge += ` <span style="color:var(--status-yellow); font-size:11px; font-weight:700;">(горит!)</span>`;
            }
        }

        const requiredRoleName = item.etap?.rolOtvetstvennogo?.nazvanie ?? 'Сотрудник цеха';
        const assigneeFio = item.sotrudnik?.fio ?? '<span style="color:#d97706;">Не назначен</span>';

        let actionBtns = [];
        if (isDone) {
            actionBtns.push('<span style="color:var(--status-green); font-weight:700; font-size:13px; align-self:center;">✓ Завершён</span>');
        } else {
            if (canComplete) {
                actionBtns.push(`<button class="btn-table-action action-emerald" onclick="completeStage(${item.id}, '${escapeHtml(item.etap?.nazvanie ?? '')}')">Завершить</button>`);
            } else {
                actionBtns.push(`<button class="btn-table-action action-slate" disabled title="Доступно только для: ${requiredRoleName}">Только ${requiredRoleName}</button>`);
            }

            if (canManageStages) {
                actionBtns.push(`<button class="btn-table-action action-blue" onclick="openAssignModal(${item.id})">Назначить</button>`);
            }
        }

        if (canManageStages) {
            actionBtns.push(`<button class="btn-table-action action-rose manager-only" onclick="deleteStageFromOrder(${item.id}, '${escapeHtml(item.etap?.nazvanie ?? '')}')" title="Удалить этот этап из маршрута">Удалить</button>`);
        }

        const row = document.createElement('tr');
        row.innerHTML = `
            <td class="mono" style="font-weight:600;">${index + 1}</td>
            <td style="font-weight:700;">${escapeHtml(item.etap?.nazvanie ?? '—')}</td>
            <td><span class="btn-table-action action-purple" style="font-size:11.5px;">${escapeHtml(requiredRoleName)}</span></td>
            <td>${assigneeFio}</td>
            <td>${deadlineBadge}</td>
            <td class="mono" style="font-weight:600;">${item.factData ? formatDateDisplay(item.factData) : '—'}</td>
            <td>
                <span class="urgency-indicator urgency-${isDone ? 'green' : (item.status === 'в работе' ? 'yellow' : 'slate')}">
                    <span class="dot"></span>
                    <span>${item.status}</span>
                </span>
            </td>
            <td><div style="display:flex; gap:6px; flex-wrap:wrap;">${actionBtns.join('')}</div></td>
        `;
        tbody.appendChild(row);
    });
}

// Завершение этапа
async function completeStage(stageId, stageName) {
    const user = JSON.parse(localStorage.getItem('user'));
    if (!user) {
        showToast('Необходимо авторизоваться', 'warning');
        return;
    }

    const confirmed = await showConfirm(
        'Завершение технологического этапа',
        `Вы подтверждаете завершение этапа «${stageName}»? Фактическое выполнение и соблюдение мини-дедлайна будут зафиксированы в журнале аудита.`,
        { confirmText: 'Завершить этап', isDanger: false, isInfo: true }
    );
    if (!confirmed) return;

    try {
        const res = await fetch(`${API}/etapyzakaza/${stageId}/complete`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ sotrudnikId: user.id })
        });

        if (res.ok) {
            const data = await res.json();
            showToast(`Технологический этап «${stageName}» успешно выполнен! (${data.deadlineResult})`, 'success');
            loadStages();
        } else {
            const errData = await res.json().catch(() => ({}));
            showToast(errData.message || 'Ошибка при завершении этапа', 'error', 'Отказ');
        }
    } catch (err) {
        showToast('Ошибка связи с сервером', 'error');
    }
}

// Удаление этапа из маршрута заказа
async function deleteStageFromOrder(stageId, stageName) {
    const user = JSON.parse(localStorage.getItem('user'));
    const confirmed = await showConfirm(
        'Удаление технологического этапа',
        `Вы действительно хотите удалить этап «${stageName}» из маршрута этого заказа?`,
        { confirmText: 'Удалить из маршрута', danger: true }
    );
    if (!confirmed) return;

    try {
        const res = await fetch(`${API}/etapyzakaza/${stageId}?requesterId=${user?.id ?? 1}`, {
            method: 'DELETE'
        });

        if (res.ok) {
            showToast(`Этап «${stageName}» удалён из маршрута заказа`, 'success');
            loadStages();
        } else {
            const errData = await res.json().catch(() => ({}));
            showToast(errData.message || 'Не удалось удалить этап', 'error');
        }
    } catch (err) {
        showToast('Ошибка соединения с сервером', 'error');
    }
}

// ==========================================================================
// МОДАЛЬНОЕ ОКНО ДОБАВЛЕНИЯ ЭТАПА В МАРШРУТ
// ==========================================================================

function openAddStageModal() {
    if (allCatalogStages.length === 0) {
        loadCatalogStages().then(populateCatalogDropdown);
    } else {
        populateCatalogDropdown();
    }

    const planDateInput = document.getElementById('inputStagePlanDate');
    if (currentOrder && currentOrder.planDataOtgruzki) {
        planDateInput.value = currentOrder.planDataOtgruzki;
    } else {
        const d = new Date();
        d.setDate(d.getDate() + 3);
        planDateInput.value = d.toISOString().slice(0, 10);
    }

    const overlay = document.getElementById('addStageModalOverlay');
    overlay.style.display = 'flex';
    overlay.classList.add('active');
}

function populateCatalogDropdown() {
    const select = document.getElementById('selectCatalogStage');
    select.innerHTML = '<option value="">-- Выберите операцию из регламента --</option>';

    allCatalogStages.forEach(item => {
        const opt = document.createElement('option');
        opt.value = item.id;
        const role = item.rolOtvetstvennogo?.nazvanie ?? (item.idRoliOtvetstvennogo === 3 ? 'Сотрудник цеха' : 'Специалист');
        opt.textContent = `№ ${item.poryadkovyNomer} • ${item.nazvanie} (${role})`;
        select.appendChild(opt);
    });

    onCatalogStageChange();
}

function onCatalogStageChange() {
    const selectStage = document.getElementById('selectCatalogStage');
    const selectedId = parseInt(selectStage.value);
    const assigneeSelect = document.getElementById('selectStageAssignee');
    assigneeSelect.innerHTML = '<option value="">-- Не назначен (назначить позже) --</option>';

    const stageObj = allCatalogStages.find(s => s.id === selectedId);
    const reqRole = stageObj ? (stageObj.idRoliOtvetstvennogo ?? 3) : 3;
    const isWorkshopOperation = reqRole === 3;

    const filtered = allEmployees.filter(emp => {
        if (isWorkshopOperation) {
            return emp.idRoli === 3 || (emp.rol && emp.rol.nazvanie === 'Сотрудник цеха');
        } else {
            return emp.idRoli !== 3 && (!emp.rol || emp.rol.nazvanie !== 'Сотрудник цеха');
        }
    });

    filtered.forEach(emp => {
        const opt = document.createElement('option');
        opt.value = emp.id;
        const roleName = emp.rol?.nazvanie ?? `Роль #${emp.idRoli}`;
        opt.textContent = `${emp.fio} (${roleName})`;
        assigneeSelect.appendChild(opt);
    });
}

function closeAddStageModal() {
    const overlay = document.getElementById('addStageModalOverlay');
    overlay.style.display = 'none';
    overlay.classList.remove('active');
    document.getElementById('addStageToOrderForm').reset();
}

async function saveNewOrderStage(event) {
    event.preventDefault();

    const stageIdVal = parseInt(document.getElementById('selectCatalogStage').value);
    const empIdVal = document.getElementById('selectStageAssignee').value;
    const planDateVal = document.getElementById('inputStagePlanDate').value;

    if (!stageIdVal || !planDateVal) {
        showToast('Пожалуйста, выберите операцию и укажите дату мини-дедлайна', 'warning');
        return;
    }

    const user = JSON.parse(localStorage.getItem('user')) || {};
    const payload = {
        idZakaza: parseInt(zakazId),
        idEtapa: stageIdVal,
        planData: planDateVal,
        requesterId: user.id ?? 1
    };
    if (empIdVal) {
        payload.idSotrudnika = parseInt(empIdVal);
    }

    try {
        const res = await fetch(`${API}/etapyzakaza`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (res.ok) {
            showToast('Технологический этап успешно добавлен в маршрут заказа!', 'success');
            closeAddStageModal();
            loadStages();
        } else {
            const errData = await res.json().catch(() => ({}));
            showToast(errData.message || 'Не удалось добавить этап в маршрут', 'error');
        }
    } catch (err) {
        showToast('Ошибка связи с сервером', 'error');
    }
}

// ==========================================================================
// МОДАЛЬНОЕ ОКНО НАЗНАЧЕНИЯ ИСПОЛНИТЕЛЯ И МИНИ-ДЕДЛАЙНА
// ==========================================================================

function openAssignModal(stageId) {
    const stage = currentStages.find(s => s.id === stageId);
    if (!stage) return;

    document.getElementById('assignStageId').value = stageId;
    document.getElementById('assignModalTitle').textContent = `Назначение: ${stage.etap?.nazvanie ?? `Этап #${stage.idEtapa}`}`;

    const select = document.getElementById('assignEmployeeSelect');
    select.innerHTML = '<option value="">-- Выберите исполнителя --</option>';

    const reqRole = stage.etap?.idRoliOtvetstvennogo ?? 3;
    const isWorkshopOperation = reqRole === 3;

    const filteredEmployees = allEmployees.filter(emp => {
        if (isWorkshopOperation) {
            return emp.idRoli === 3 || (emp.rol && emp.rol.nazvanie === 'Сотрудник цеха');
        } else {
            return emp.idRoli !== 3 && (!emp.rol || emp.rol.nazvanie !== 'Сотрудник цеха');
        }
    });

    if (filteredEmployees.length === 0) {
        const warningOpt = document.createElement('option');
        warningOpt.disabled = true;
        warningOpt.textContent = isWorkshopOperation 
            ? 'Внимание: в штате цеха нет сотрудников'
            : 'Внимание: нет доступных офисных специалистов';
        select.appendChild(warningOpt);
    } else {
        filteredEmployees.forEach(emp => {
            const opt = document.createElement('option');
            opt.value = emp.id;
            const roleName = emp.rol?.nazvanie ?? `Роль #${emp.idRoli}`;
            opt.textContent = `${emp.fio} (${roleName})`;
            if (stage.idSotrudnika === emp.id) {
                opt.selected = true;
            }
            select.appendChild(opt);
        });
    }

    document.getElementById('assignPlanDateInput').value = stage.planData || '';

    const overlay = document.getElementById('assignModalOverlay');
    overlay.style.display = 'flex';
    overlay.classList.add('active');
}

function closeAssignModal() {
    const overlay = document.getElementById('assignModalOverlay');
    overlay.style.display = 'none';
    overlay.classList.remove('active');
}

async function saveStageAssignment() {
    const stageId = parseInt(document.getElementById('assignStageId').value);
    const empIdVal = document.getElementById('assignEmployeeSelect').value;
    const planDateVal = document.getElementById('assignPlanDateInput').value;

    if (!stageId) return;

    const user = JSON.parse(localStorage.getItem('user'));
    const payload = {
        requesterId: user?.id ?? 1
    };
    if (empIdVal) {
        payload.idSotrudnika = parseInt(empIdVal);
    }
    if (planDateVal) {
        payload.planData = planDateVal;
    }

    try {
        const res = await fetch(`${API}/etapyzakaza/${stageId}`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (res.ok) {
            showToast('Параметры этапа успешно сохранены!', 'success');
            closeAssignModal();
            loadStages();
        } else {
            const errData = await res.json().catch(() => ({}));
            showToast(errData.message || 'Не удалось сохранить изменения', 'error');
        }
    } catch (err) {
        showToast('Ошибка связи с сервером', 'error');
    }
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
