(function () {
    'use strict';

    if (typeof Chart === 'undefined' || !window.adminDashboardData) return;

    var data = window.adminDashboardData;
    var card = document.querySelector('.ad-chart-card');
    var errorElement = document.getElementById('chartTrendError');
    var revenueTotal = document.getElementById('chartRevenueTotal');
    var ordersTotal = document.getElementById('chartOrdersTotal');
    var activeRange = 7;
    var numberFormat = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    var chart = null;

    function css(name, fallback) {
        var value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
        return value || fallback;
    }

    function formatMoney(value) {
        return numberFormat.format(Number(value) || 0) + ' ₫';
    }

    function applyTheme() {
        Chart.defaults.color = css('--ad-text-secondary', css('--ad-muted', '#64748B'));
        Chart.defaults.borderColor = css('--ad-border', '#E5E7EB');
        Chart.defaults.font.family = '-apple-system, "Segoe UI", Roboto, Arial, sans-serif';
        Chart.defaults.font.size = 12;
    }

    function setError(message) {
        if (!errorElement) return;
        errorElement.textContent = message || '';
        errorElement.hidden = !message;
    }

    function setSummary(payload) {
        if (revenueTotal) revenueTotal.textContent = formatMoney(payload.totalRevenueVnd);
        if (ordersTotal) ordersTotal.textContent = numberFormat.format(Number(payload.totalOrderCount) || 0);
    }

    function applyChartData(payload) {
        chart.data.labels = payload.labels || [];
        chart.data.datasets[0].data = payload.revenueMillions || [];
        chart.data.datasets[0].rawVnd = payload.revenueVnd || [];
        chart.data.datasets[1].data = payload.orderCount || [];
        chart.data.datasets[1].dateLabels = payload.dates || [];
        setSummary(payload);
        chart.options.scales.yRevenue.suggestedMax = Math.max(10, maxOf(payload.revenueMillions || []));
        chart.options.scales.yOrders.suggestedMax = Math.max(5, maxOf(payload.orderCount || []));
        chart.update('active');
    }

    function maxOf(values) {
        return values.reduce(function (max, value) { return Math.max(max, Number(value) || 0); }, 0);
    }

    function loadRange(days) {
        if (!card) return Promise.reject(new Error('Không tìm thấy cấu hình biểu đồ.'));
        var endpoint = card.getAttribute('data-chart-url');
        var separator = endpoint.indexOf('?') === -1 ? '?' : '&';
        var buttons = document.querySelectorAll('[data-range]');
        buttons.forEach(function (button) { button.disabled = true; });
        setError('Đang tải dữ liệu biểu đồ…');

        return fetch(endpoint + separator + 'days=' + days, {
            method: 'GET',
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        }).then(function (response) {
            return response.json().then(function (payload) {
                if (!response.ok || !payload.success) {
                    throw new Error(payload.message || 'Không thể tải dữ liệu biểu đồ.');
                }
                return payload;
            });
        }).then(function (payload) {
            activeRange = days;
            applyChartData(payload);
            setError('');
        }).catch(function (error) {
            setError(error.message || 'Không thể tải dữ liệu biểu đồ.');
            document.querySelectorAll('[data-range]').forEach(function (button) {
                button.classList.toggle('active', Number(button.getAttribute('data-range')) === activeRange);
            });
        }).finally(function () {
            buttons.forEach(function (button) { button.disabled = false; });
        });
    }

    applyTheme();
    var initial = data.seven;
    var canvas = document.getElementById('chartTrend');
    if (canvas && initial) {
        chart = new Chart(canvas, {
            data: {
                labels: initial.labels || [],
                datasets: [
                    {
                        type: 'bar',
                        label: 'Doanh thu (triệu đ)',
                        data: initial.revenueMillions || [],
                        rawVnd: initial.revenueVnd || [],
                        backgroundColor: 'rgba(26,148,255,.82)',
                        borderColor: '#1A94FF',
                        borderWidth: 1,
                        borderRadius: 6,
                        borderSkipped: 'bottom',
                        barPercentage: .45,
                        categoryPercentage: .72,
                        maxBarThickness: 36,
                        yAxisID: 'yRevenue'
                    },
                    {
                        type: 'line',
                        label: 'Số đơn hàng',
                        data: initial.orders || [],
                        dateLabels: initial.dates || [],
                        borderColor: '#F59E0B',
                        backgroundColor: '#F59E0B',
                        borderWidth: 3,
                        tension: .35,
                        pointRadius: 4,
                        pointHoverRadius: 6,
                        pointBackgroundColor: '#F59E0B',
                        pointBorderColor: css('--ad-card', '#FFFFFF'),
                        pointBorderWidth: 2,
                        yAxisID: 'yOrders'
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                animation: { duration: 250 },
                plugins: {
                    legend: {
                        position: 'top',
                        align: 'end',
                        labels: { usePointStyle: true, boxWidth: 8, padding: 16 }
                    },
                    tooltip: {
                        displayColors: true,
                        callbacks: {
                            title: function (items) {
                                if (!items.length) return '';
                                var index = items[0].dataIndex;
                                return chart.data.datasets[1].dateLabels[index] || chart.data.labels[index];
                            },
                            label: function (context) {
                                var index = context.dataIndex;
                                if (context.dataset.yAxisID === 'yRevenue') {
                                    return 'Doanh thu: ' + formatMoney(context.dataset.rawVnd[index]);
                                }
                                return 'Số đơn hàng: ' + (Number(context.parsed.y) || 0) + ' đơn';
                            }
                        }
                    }
                },
                scales: {
                    x: {
                        grid: { display: false },
                        ticks: { autoSkip: false, maxRotation: 45, minRotation: 0, font: { size: 10 } }
                    },
                    yRevenue: {
                        beginAtZero: true,
                        suggestedMax: 10,
                        position: 'left',
                        grid: { drawOnChartArea: true },
                        ticks: {
                            callback: function (value) { return numberFormat.format(value) + ' tr'; }
                        }
                    },
                    yOrders: {
                        beginAtZero: true,
                        suggestedMax: 5,
                        position: 'right',
                        grid: { drawOnChartArea: false },
                        ticks: {
                            stepSize: 1,
                            precision: 0,
                            callback: function (value) { return Number.isInteger(Number(value)) ? value : ''; }
                        }
                    }
                }
            }
        });
        setSummary(initial);
    }

    document.querySelectorAll('[data-range]').forEach(function (button) {
        button.addEventListener('click', function () {
            var days = Number(button.getAttribute('data-range'));
            if ((days !== 7 && days !== 30) || days === activeRange) return;
            document.querySelectorAll('[data-range]').forEach(function (item) {
                item.classList.toggle('active', item === button);
            });
            loadRange(days);
        });
    });

    function repaintTheme() {
        applyTheme();
        if (chart) {
            var textColor = css('--admin-text-secondary', css('--ad-muted', '#64748B'));
            var gridColor = css('--admin-border', css('--ad-border', '#E5E7EB'));
            Object.keys(chart.options.scales || {}).forEach(function (key) {
                var scale = chart.options.scales[key];
                if (scale.ticks) scale.ticks.color = textColor;
                if (scale.grid) scale.grid.color = gridColor;
                if (scale.border) scale.border.color = gridColor;
            });
            if (chart.options.plugins && chart.options.plugins.legend && chart.options.plugins.legend.labels) {
                chart.options.plugins.legend.labels.color = textColor;
            }
            chart.data.datasets[1].pointBorderColor = css('--ad-card', '#FFFFFF');
            chart.update('none');
        }
    }

    document.addEventListener('admin:theme', repaintTheme);
    document.addEventListener('themechange', repaintTheme);
    new MutationObserver(function () { repaintTheme(); })
        .observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme', 'data-bs-theme'] });
})();
