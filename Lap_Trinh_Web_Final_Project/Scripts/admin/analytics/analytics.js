(function () {
    'use strict';
    var root = document.querySelector('[data-analytics]');
    if (!root) return;

    var tokenInput = root.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : '';
    function notify(type, message) {
        if (window.AdminToast && typeof window.AdminToast.show === 'function') {
            window.AdminToast.show(type, message);
        } else {
            window.alert(message);
        }
    }
    function post(url, values) {
        var body = new URLSearchParams();
        body.append('__RequestVerificationToken', token);
        Object.keys(values).forEach(function (key) { body.append(key, values[key]); });
        return fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
            body: body.toString()
        }).then(function (response) {
            return response.text().then(function (text) {
                var result;
                try { result = JSON.parse(text); } catch (error) { result = null; }
                if (!response.ok) {
                    throw new Error(result && result.message ? result.message : 'Yêu cầu thất bại (' + response.status + ').');
                }
                if (!result) throw new Error('Máy chủ trả về dữ liệu không hợp lệ.');
                return result;
            });
        });
    }

    root.addEventListener('click', function (event) {
        var tab = event.target.closest('[data-tab-target]');
        if (tab) {
            root.querySelectorAll('.an-tab').forEach(function (item) { item.classList.remove('is-active'); });
            root.querySelectorAll('.an-panel').forEach(function (panel) { panel.hidden = true; panel.classList.remove('is-active'); });
            tab.classList.add('is-active');
            var target = document.getElementById(tab.getAttribute('data-tab-target'));
            if (target) { target.hidden = false; target.classList.add('is-active'); }
            return;
        }

        var retrain = event.target.closest('[data-retrain]');
        if (retrain) {
            retrain.disabled = true;
            post(root.getAttribute('data-retrain-url'), {}).then(function (result) {
                if (!result.success) throw new Error(result.message || 'Không thể huấn luyện mô hình.');
                var score = document.getElementById('an-r2');
                var trained = document.getElementById('an-trained-at');
                var rows = document.getElementById('an-training-rows');
                if (score) score.textContent = Number(result.rSquared).toFixed(3);
                if (trained) trained.textContent = result.trainedAt;
                if (rows) rows.textContent = Number(result.trainingRows).toLocaleString('vi-VN');
                notify('success', result.message);
            }).catch(function (error) { notify('error', error.message); })
                .finally(function () { retrain.disabled = false; });
            return;
        }

        var apply = event.target.closest('[data-apply]');
        if (apply) {
            var row = apply.closest('[data-product-row]');
            var input = row ? row.querySelector('.an-percent') : null;
            var percent = input ? parseInt(input.value, 10) : 0;
            apply.disabled = true;
            post(root.getAttribute('data-apply-url'), {
                productId: apply.getAttribute('data-apply'),
                discountPercent: isNaN(percent) ? 0 : percent
            }).then(function (result) {
                if (!result.success) throw new Error(result.message || 'Không thể áp dụng giảm giá.');
                notify('success', result.message);
                if (row) row.remove();
            }).catch(function (error) { notify('error', error.message); })
                .finally(function () { apply.disabled = false; });
        }
    });
})();
