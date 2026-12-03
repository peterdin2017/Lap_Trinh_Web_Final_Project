/* =====================================================================
   Scripts/admin/admin.js  -  Sidebar, giao diện tối, tooltip, toast
   Nạp ở cuối _AdminLayout.cshtml (sau bootstrap.bundle.min.js).
   ===================================================================== */
(function () {
    'use strict';

    var html = document.documentElement;
    var DESKTOP = 992; // px - từ cỡ này trở lên mới có chế độ thu gọn

    // localStorage có thể bị chặn -> bọc try/catch
    function save(key, value) { try { localStorage.setItem(key, value); } catch (e) { } }
    function isDesktop() { return window.innerWidth >= DESKTOP; }
    function isCollapsed() { return isDesktop() && html.classList.contains('ad-collapsed'); }

    /* ---------- 1. Thu gọn / mở rộng sidebar (desktop) ---------- */
    function setCollapsed(value) {
        html.classList.toggle('ad-collapsed', value);
        save('adminSidebar', value ? 'collapsed' : 'open');
    }

    var collapseBtn = document.getElementById('adCollapseBtn');
    if (collapseBtn) {
        collapseBtn.addEventListener('click', function () {
            setCollapsed(!html.classList.contains('ad-collapsed'));
        });
    }

    // Bấm vào mục có menu con khi đang thu gọn -> mở rộng sidebar trước
    document.querySelectorAll('.ad-link[data-bs-toggle="collapse"]').forEach(function (el) {
        el.addEventListener('click', function () {
            if (isCollapsed()) setCollapsed(false);
        });
    });

    /* ---------- 2. Mobile: mở / đóng sidebar ---------- */
    var menuBtn = document.getElementById('adMenuBtn');
    var backdrop = document.getElementById('adBackdrop');
    function closeMobileMenu() { html.classList.remove('ad-open'); }
    if (menuBtn) menuBtn.addEventListener('click', function () { html.classList.toggle('ad-open'); });
    if (backdrop) backdrop.addEventListener('click', closeMobileMenu);
    window.addEventListener('resize', function () { if (isDesktop()) closeMobileMenu(); });

    /* ---------- 3. Tooltip khi sidebar thu gọn ---------- */
    var tip = document.createElement('div');
    tip.className = 'ad-tip';
    document.body.appendChild(tip);

    document.querySelectorAll('.ad-sidebar [data-tip]').forEach(function (el) {
        el.addEventListener('mouseenter', function () {
            if (!isCollapsed()) return;
            var r = el.getBoundingClientRect();
            tip.textContent = el.getAttribute('data-tip');
            tip.style.top = (r.top + r.height / 2) + 'px';
            tip.style.left = (r.right + 10) + 'px';
            tip.classList.add('show');
        });
        el.addEventListener('mouseleave', function () { tip.classList.remove('show'); });
    });

    /* ---------- 4. Giao diện sáng / tối ---------- */
    var themeBtn = document.getElementById('adThemeBtn');
    var themeIcon = themeBtn && themeBtn.querySelector('[data-theme-icon]');
    var themeLabel = themeBtn && themeBtn.querySelector('[data-theme-label]');
    var themeSwitch = themeBtn && themeBtn.querySelector('[data-theme-switch]');

    function applyTheme(theme, persist) {
        theme = theme === 'dark' ? 'dark' : 'light';
        html.setAttribute('data-theme', theme);
        html.setAttribute('data-bs-theme', theme);

        if (persist) {
            save('admin_theme', theme);
            save('adminTheme', theme); // đọc tương thích với các bản cũ
        }

        var isDark = theme === 'dark';
        var nextLabel = isDark ? 'Giao diện sáng' : 'Giao diện tối';

        if (themeIcon) {
            themeIcon.classList.toggle('bi-sun', isDark);
            themeIcon.classList.toggle('bi-moon-stars', !isDark);
        }
        if (themeLabel) themeLabel.textContent = nextLabel;
        if (themeSwitch) themeSwitch.classList.toggle('is-dark', isDark);
        if (themeBtn) {
            themeBtn.setAttribute('data-tip', nextLabel);
            themeBtn.setAttribute('aria-label', nextLabel);
            themeBtn.setAttribute('aria-pressed', String(isDark));
            themeBtn.title = nextLabel;
        }

        // Báo cho biểu đồ hoặc widget cần cập nhật màu chữ/lưới.
        document.dispatchEvent(new CustomEvent('admin:theme'));
    }

    if (themeBtn) {
        applyTheme(
            html.getAttribute('data-theme') || html.getAttribute('data-bs-theme'),
            false
        );
        themeBtn.addEventListener('click', function () {
            var next = html.getAttribute('data-theme') === 'dark'
                ? 'light'
                : 'dark';
            applyTheme(next, true);
        });
    }

    /* ---------- 5. Toast ---------- */
    // Thời gian tự đóng giống quy ước dự án: lỗi 6s, thành công 4s, cảnh báo 5s
    var TOAST = {
        success: { icon: 'bi-check-circle-fill', color: 'c-green', ms: 4000 },
        error: { icon: 'bi-x-circle-fill', color: 'c-red', ms: 6000 },
        warning: { icon: 'bi-exclamation-triangle-fill', color: 'c-orange', ms: 5000 },
        info: { icon: 'bi-info-circle-fill', color: 'c-blue', ms: 4000 }
    };

    var wrap = document.getElementById('adToastWrap');

    function showToast(type, message) {
        if (!wrap || !message) return;
        var cfg = TOAST[type] || TOAST.info;

        var el = document.createElement('div');
        el.className = 'ad-toast ' + cfg.color;
        el.setAttribute('role', 'alert');

        var icon = document.createElement('i');
        icon.className = 'bi ' + cfg.icon;

        var msg = document.createElement('div');
        msg.className = 'ad-toast-msg';
        msg.textContent = message;               // textContent -> an toàn, không chèn HTML

        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close';
        close.setAttribute('aria-label', 'Đóng');

        el.appendChild(icon);
        el.appendChild(msg);
        el.appendChild(close);
        wrap.appendChild(el);

        var timer;
        function remove() {
            clearTimeout(timer);
            el.classList.add('hide');
            setTimeout(function () { if (el.parentNode) el.parentNode.removeChild(el); }, 260);
        }
        function start() { timer = setTimeout(remove, cfg.ms); }

        close.addEventListener('click', remove);
        el.addEventListener('mouseenter', function () { clearTimeout(timer); }); // rê chuột thì tạm dừng
        el.addEventListener('mouseleave', start);
        start();
    }

    // Cho phần khác gọi: AdminToast.show('success', 'Đã lưu')
    window.AdminToast = { show: showToast };

    // 5a. Thông báo từ server (TempData / ViewBag) do _AdminLayout in ra
    document.querySelectorAll('[data-flash]').forEach(function (el) {
        showToast(el.getAttribute('data-type'), el.getAttribute('data-message'));
    });

    // 5b. Nút có data-toast="nội dung" data-toast-type="success"  -> hiện toast khi bấm
    //     (Dùng để demo. Khi làm thật: gửi POST rồi dùng TempData["Success"] ở server.)
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('[data-toast]');
        if (!btn) return;
        e.preventDefault();
        showToast(btn.getAttribute('data-toast-type') || 'info', btn.getAttribute('data-toast'));
    });
})();
