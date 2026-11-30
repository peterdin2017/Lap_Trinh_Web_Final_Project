// Thêm nút con mắt hiện/ẩn mật khẩu vào mọi ô input[type=password] nằm trong .input-group.
// Không cần sửa view: chỉ cần nạp file này trong layout.
(function () {
    var inputs = document.querySelectorAll('.input-group input[type="password"]');

    inputs.forEach(function (input) {
        var group = input.closest('.input-group');
        if (!group || group.querySelector('.auth-input-group__toggle')) return;

        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'input-group-text auth-input-group__toggle';
        button.setAttribute('aria-label', 'Hiện mật khẩu');
        button.setAttribute('aria-pressed', 'false');
        button.setAttribute('title', 'Hiện mật khẩu');

        var icon = document.createElement('i');
        icon.className = 'bi bi-eye';
        icon.setAttribute('aria-hidden', 'true');
        button.appendChild(icon);

        button.addEventListener('click', function () {
            var dangAn = input.type === 'password';
            input.type = dangAn ? 'text' : 'password';

            icon.className = dangAn ? 'bi bi-eye-slash' : 'bi bi-eye';
            var nhan = dangAn ? 'Ẩn mật khẩu' : 'Hiện mật khẩu';
            button.setAttribute('aria-label', nhan);
            button.setAttribute('title', nhan);
            button.setAttribute('aria-pressed', dangAn ? 'true' : 'false');

            // Giữ con trỏ ở cuối ô để gõ tiếp được ngay
            input.focus();
            var len = input.value.length;
            try { input.setSelectionRange(len, len); } catch (e) { }
        });

        group.appendChild(button);
    });
})();
