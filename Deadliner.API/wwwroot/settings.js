const API = '/api';

let thresholdsData = [];

document.addEventListener('DOMContentLoaded', () => {
    const user = showUserInfo();
    applyRoleRules(user);

    loadThresholds();
});

async function loadThresholds() {
    try {
        const response = await fetch(`${API}/porogisrochnosti`);
        if (!response.ok) throw new Error('Ошибка загрузки');

        thresholdsData = await response.json();

        const green = thresholdsData.find(t => t.cvet.toLowerCase().includes('зел'));
        const yellow = thresholdsData.find(t => t.cvet.toLowerCase().includes('жёл') || t.cvet.toLowerCase().includes('жел'));
        const red = thresholdsData.find(t => t.cvet.toLowerCase().includes('крас'));

        if (green) document.getElementById('greenDays').value = green.dneyOt - 1; 
        if (yellow) {
            document.getElementById('yellowFrom').value = yellow.dneyOt;
            document.getElementById('yellowTo').value = yellow.dneyDo;
        }
        if (red) document.getElementById('redDays').value = red.dneyDo;
    } catch (err) {
        console.error(err);
        showToast('Не удалось загрузить текущие настройки с сервера', 'error', 'Ошибка');
    }
}

async function saveSettings(event) {
    event.preventDefault();

    const greenDays = parseInt(document.getElementById('greenDays').value);
    const yellowFrom = parseInt(document.getElementById('yellowFrom').value);
    const yellowTo = parseInt(document.getElementById('yellowTo').value);
    const redDays = parseInt(document.getElementById('redDays').value);

    if (yellowFrom !== redDays + 1 || yellowTo < yellowFrom || greenDays !== yellowTo) {
        showToast('Диапазоны должны идти подряд, без пропусков и пересечений', 'warning');
        return;
    }
    try {
        const response = await fetch(API + '/porogisrochnosti?' + new URLSearchParams({redDays, yellowTo}), {method: 'PUT'});
        if (!response.ok) throw new Error('Ошибка сохранения');
        showToast('Параметры срочности успешно сохранены!', 'success', 'Сохранено');
        setTimeout(() => {
            window.location.href = 'index.html';
        }, 1200);
    } catch (err) {
        console.error(err);
        showToast('Ошибка при сохранении настроек', 'error', 'Ошибка');
    }
}