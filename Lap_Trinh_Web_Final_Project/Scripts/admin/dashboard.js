/* =====================================================================
   Scripts/admin/dashboard.js  -  Biểu đồ trang Tổng quan (Chart.js 4)
   DỮ LIỆU Ở ĐÂY LÀ DỮ LIỆU MẪU. Khi có database, thay phần "sample" bằng
   dữ liệu từ server (ví dụ gọi Ajax tới một Action trả về Json).
   ===================================================================== */
(function () {
    'use strict';
    if (typeof Chart === 'undefined') return;

    function css(name) {
        return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    }

    var PRIMARY = '#1A94FF';
    var ORANGE = '#F79009';

    /* ---------- Dữ liệu mẫu ---------- */
    function pad(n) { return ('0' + n).slice(-2); }

    function buildSample(days) {
        var labels = [], orders = [], revenue = [];
        var today = new Date();
        for (var i = days - 1; i >= 0; i--) {
            var d = new Date(today);
            d.setDate(today.getDate() - i);
            labels.push(pad(d.getDate()) + '/' + pad(d.getMonth() + 1));

            var k = days - 1 - i;
            var o = Math.round(70 + 22 * Math.sin(k / 2.4) + (k % 4) * 6);
            orders.push(o);
            revenue.push(+(o * 0.34 + (k % 3) * 1.5).toFixed(1));   // đơn vị: triệu đồng
        }
        return { labels: labels, orders: orders, revenue: revenue };
    }

    var DATA = { 7: buildSample(7), 30: buildSample(30) };

    /* ---------- Màu chữ / lưới theo giao diện sáng-tối ---------- */
    function applyThemeColors() {
        Chart.defaults.color = css('--ad-muted');
        Chart.defaults.borderColor = css('--ad-border');   // màu đường lưới
        Chart.defaults.font.family = '-apple-system, "Segoe UI", Roboto, Arial, sans-serif';
        Chart.defaults.font.size = 12;
    }
    applyThemeColors();

    /* ---------- Biểu đồ 1: Đơn hàng (cột) + Doanh thu (đường) ---------- */
    var trendEl = document.getElementById('chartTrend');
    var trendChart = null;

    if (trendEl) {
        var first = DATA[7];
        trendChart = new Chart(trendEl, {
            data: {
                labels: first.labels,
                datasets: [
                    {
                        type: 'bar', label: 'Đơn hàng',
                        data: first.orders,
                        backgroundColor: 'rgba(26,148,255,.75)',
                        borderRadius: 5, maxBarThickness: 28, yAxisID: 'y'
                    },
                    {
                        type: 'line', label: 'Doanh thu (triệu đ)',
                        data: first.revenue,
                        borderColor: ORANGE, backgroundColor: ORANGE,
                        borderWidth: 2, tension: 0.35, pointRadius: 2.5, yAxisID: 'y1'
                    }
                ]
            },
            options: {
                responsive: true, maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: { legend: { position: 'top', align: 'end', labels: { usePointStyle: true, boxWidth: 8 } } },
                scales: {
                    x: { grid: { display: false } },
                    y: { beginAtZero: true, position: 'left' },
                    y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false } }
                }
            }
        });

        // Nút 7 ngày / 30 ngày
        document.querySelectorAll('[data-range]').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var d = DATA[btn.getAttribute('data-range')];
                trendChart.data.labels = d.labels;
                trendChart.data.datasets[0].data = d.orders;
                trendChart.data.datasets[1].data = d.revenue;
                trendChart.update();

                document.querySelectorAll('[data-range]').forEach(function (b) { b.classList.remove('active'); });
                btn.classList.add('active');
            });
        });
    }

    /* ---------- Biểu đồ 2: Trạng thái đơn hàng (doughnut) ---------- */
    // Thứ tự + màu phải khớp với danh sách chú thích trong Index.cshtml
    var statusEl = document.getElementById('chartStatus');
    var statusChart = null;

    if (statusEl) {
        statusChart = new Chart(statusEl, {
            type: 'doughnut',
            data: {
                labels: ['Hoàn thành', 'Đang giao', 'Chờ xử lý', 'Đã hủy'],
                datasets: [{
                    data: [1240, 320, 180, 96],
                    backgroundColor: ['#12B76A', PRIMARY, ORANGE, '#F04438'],
                    borderColor: css('--ad-card'), borderWidth: 3
                }]
            },
            options: {
                responsive: true, maintainAspectRatio: false, cutout: '68%',
                plugins: { legend: { display: false } }
            }
        });
    }

    /* ---------- Đổi giao diện sáng/tối -> cập nhật màu biểu đồ ---------- */
    // Biểu đồ đã vẽ thì không tự đổi màu theo Chart.defaults, nên gán lại màu thủ công
    function repaint(chart) {
        var muted = css('--ad-muted');
        var line = css('--ad-border');
        var opts = chart.config.options;   // dùng config gốc (chart.options là proxy, không gán trực tiếp được)
        var scales = opts.scales || {};
        Object.keys(scales).forEach(function (key) {
            var s = scales[key];
            s.grid = s.grid || {}; s.grid.color = line;
            s.ticks = s.ticks || {}; s.ticks.color = muted;
            s.border = s.border || {}; s.border.color = line;
        });
        var legend = opts.plugins && opts.plugins.legend;
        if (legend && legend.labels) legend.labels.color = muted;
    }

    document.addEventListener('admin:theme', function () {
        applyThemeColors();
        if (statusChart) statusChart.data.datasets[0].borderColor = css('--ad-card');
        [trendChart, statusChart].forEach(function (c) {
            if (!c) return;
            repaint(c);
            c.update();
        });
    });
})();