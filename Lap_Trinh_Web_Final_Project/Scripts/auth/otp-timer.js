// Đồng hồ đếm ngược trang OTP: tự trừ mỗi giây, không cần tải lại trang.
// Cần các phần tử: #otpTimer (data-expire, data-resend), #otpTimerText, #otpTimerLabel,
// #otpSubmit, #otpResend (có trong _OtpForm.cshtml).
(function () {
    var timer = document.getElementById('otpTimer');
    if (!timer || timer.getAttribute('data-started') === '1') return;
    timer.setAttribute('data-started', '1');

    var textEl = document.getElementById('otpTimerText');
    var labelEl = document.getElementById('otpTimerLabel');
    var submitBtn = document.getElementById('otpSubmit');
    var resendBtn = document.getElementById('otpResend');

    var expireSec = parseInt(timer.getAttribute('data-expire'), 10) || 0;
    var resendSec = parseInt(timer.getAttribute('data-resend'), 10) || 0;

    // Server gửi số giây còn lại; đổi sang mốc giờ của trình duyệt để không lệch đồng hồ máy
    var startedAt = Date.now();
    var expireAt = startedAt + expireSec * 1000;
    var resendAt = startedAt + resendSec * 1000;
    var daBaoHetHan = false;

    function dinhDang(giay) {
        var m = Math.floor(giay / 60);
        var s = giay % 60;
        return (m < 10 ? '0' : '') + m + ':' + (s < 10 ? '0' : '') + s;
    }

    function capNhat() {
        var now = Date.now();
        var conLai = Math.max(0, Math.ceil((expireAt - now) / 1000));
        var choGuiLai = Math.max(0, Math.ceil((resendAt - now) / 1000));

        textEl.textContent = dinhDang(conLai);
        timer.classList.toggle('is-warning', conLai > 0 && conLai <= 60);
        timer.classList.toggle('is-expired', conLai === 0);

        if (conLai === 0) {
            labelEl.textContent = 'Mã OTP đã hết hạn';
            if (submitBtn) submitBtn.disabled = true;

            if (!daBaoHetHan && expireSec > 0 && typeof window.showFlash === 'function') {
                window.showFlash('warning', 'Mã OTP đã hết hạn. Vui lòng gửi lại mã.');
            }
            daBaoHetHan = true;
        } else {
            labelEl.textContent = 'Mã có hiệu lực trong';
            if (submitBtn) submitBtn.disabled = false;
        }

        if (resendBtn) {
            if (choGuiLai > 0) {
                resendBtn.disabled = true;
                resendBtn.textContent = 'Gửi lại sau ' + choGuiLai + 's';
            } else {
                resendBtn.disabled = false;
                resendBtn.textContent = 'Gửi lại mã OTP';
            }
        }
    }

    capNhat();
    setInterval(capNhat, 1000);
})();
