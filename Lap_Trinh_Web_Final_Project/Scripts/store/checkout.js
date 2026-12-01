document.addEventListener("DOMContentLoaded", function () {
    var form = document.getElementById("checkoutForm");
    var btn = document.getElementById("btnPlaceOrder");
    if (!form || !btn) return;

    form.addEventListener("submit", function () {
        if (typeof $ !== "undefined" && typeof $(form).valid === "function") {
            if (!$(form).valid()) return;
        }
        if (!btn.disabled) {
            btn.disabled = true;
            btn.textContent = "Đang xử lý đơn hàng...";
        }
    });
});