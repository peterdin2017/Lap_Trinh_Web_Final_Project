(function () {
    var config = {
        success: { icon: 'bi-check-circle-fill', delay: 4000 },
        error: { icon: 'bi-x-circle-fill', delay: 6000 },
        warning: { icon: 'bi-exclamation-triangle-fill', delay: 5000 },
        info: { icon: 'bi-info-circle-fill', delay: 4000 }
    };

    function getContainer() {
        var el = document.querySelector('.flash-container');
        if (!el) {
            el = document.createElement('div');
            el.className = 'flash-container toast-container position-fixed end-0 p-3';
            document.body.appendChild(el);
        }
        return el;
    }

    // Dùng được từ bất kỳ đâu: showFlash('success', 'Đã thêm vào giỏ hàng');
    window.showFlash = function (type, message) {
        var cfg = config[type] || config.info;

        var toast = document.createElement('div');
        toast.className = 'toast flash-toast flash-toast--' + (config[type] ? type : 'info');
        toast.setAttribute('role', 'alert');

        var row = document.createElement('div');
        row.className = 'd-flex align-items-start';

        var icon = document.createElement('i');
        icon.className = 'bi ' + cfg.icon + ' flash-toast__icon';
        icon.setAttribute('aria-hidden', 'true');

        var body = document.createElement('div');
        body.className = 'flash-toast__body';
        body.textContent = message; // textContent để tránh chèn HTML

        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close flash-toast__close';
        close.setAttribute('data-bs-dismiss', 'toast');
        close.setAttribute('aria-label', 'Đóng');

        row.appendChild(icon);
        row.appendChild(body);
        row.appendChild(close);
        toast.appendChild(row);
        getContainer().appendChild(toast);

        toast.addEventListener('hidden.bs.toast', function () { toast.remove(); });
        bootstrap.Toast.getOrCreateInstance(toast, { delay: cfg.delay }).show();
    };

    // Hiện các toast do server render
    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('.flash-toast').forEach(function (el) {
            bootstrap.Toast.getOrCreateInstance(el).show();
        });
    });
})();
