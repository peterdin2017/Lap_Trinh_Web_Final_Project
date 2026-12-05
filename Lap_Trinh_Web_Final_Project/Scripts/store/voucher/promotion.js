(function () {
    var page = document.querySelector(".promotions-page");
    if (!page) return;

    var toast = document.getElementById("voucherToast");
    var toastTimer;

    function showToast(message, isError) {
        if (!toast) return;
        toast.textContent = message || "Đã xảy ra lỗi. Vui lòng thử lại.";
        toast.classList.toggle("is-error", !!isError);
        toast.classList.toggle("is-success", !isError);
        toast.classList.add("show");
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(function () { toast.classList.remove("show"); }, 3200);
    }

    function markAsSaved(button) {
        var actions = button.parentNode;
        button.className = "voucher-saved";
        button.disabled = true;
        button.textContent = "Đã lưu ✓";

        if (!actions.querySelector("[data-use-now]")) {
            var link = document.createElement("a");
            link.href = page.getAttribute("data-cart-url");
            link.setAttribute("data-use-now", "true");
            link.innerHTML = "Dùng ngay <i class=\"bi bi-arrow-right\" aria-hidden=\"true\"></i>";
            actions.appendChild(link);
        }
    }

    function saveVoucher(form, button) {
        if (button.disabled) return;
        var tokenInput = form.querySelector("input[name='__RequestVerificationToken']");
        var token = tokenInput ? tokenInput.value : "";
        if (!token) {
            showToast("Thiếu mã xác thực biểu mẫu. Hãy tải lại trang rồi thử lại.", true);
            return;
        }

        button.disabled = true;
        var body = new URLSearchParams(new FormData(form));

        fetch(form.getAttribute("action") || page.getAttribute("data-save-url"), {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                "X-Requested-With": "XMLHttpRequest"
            },
            body: body.toString()
        }).then(function (response) {
            return response.text().then(function (text) {
                var result;
                try { result = text ? JSON.parse(text) : {}; }
                catch (error) { result = { success: false, message: "Máy chủ trả về phản hồi không hợp lệ (HTTP " + response.status + ")." }; }

                if (!response.ok) {
                    if (result.requireLogin && result.loginUrl) {
                        window.location.href = result.loginUrl;
                        return null;
                    }
                    throw new Error(result.message || "Không thể lưu voucher (HTTP " + response.status + ").");
                }
                return result;
            });
        }).then(function (result) {
            if (!result) return;
            if (result.requireLogin && result.loginUrl) {
                window.location.href = result.loginUrl;
                return;
            }
            if (!result.success) throw new Error(result.message || "Không thể lưu voucher.");
            markAsSaved(button);
            showToast(result.message || "Đã lưu mã giảm giá vào ví của bạn!", false);
        }).catch(function (error) {
            showToast(error && error.message ? error.message : "Không thể kết nối để lưu voucher. Hãy thử lại.", true);
            button.disabled = false;
        });
    }

    page.addEventListener("submit", function (event) {
        var form = event.target.closest("form[data-voucher-save-form]");
        if (!form) return;
        event.preventDefault();
        var saveButton = form.querySelector("[data-voucher-save]");
        if (saveButton) saveVoucher(form, saveButton);
    });

    page.addEventListener("click", function (event) {
        var copyButton = event.target.closest("[data-copy-code]");
        if (!copyButton) return;
        var code = copyButton.getAttribute("data-copy-code");
        var copyPromise = navigator.clipboard && navigator.clipboard.writeText
            ? navigator.clipboard.writeText(code)
            : Promise.reject(new Error("clipboard unavailable"));
        copyPromise.then(function () {
            showToast("Đã sao chép mã " + code + ".", false);
        }).catch(function () {
            var helper = document.createElement("textarea");
            helper.value = code;
            helper.setAttribute("readonly", "readonly");
            helper.style.position = "fixed";
            helper.style.opacity = "0";
            document.body.appendChild(helper);
            helper.select();
            var copied = document.execCommand("copy");
            document.body.removeChild(helper);
            showToast(copied ? "Đã sao chép mã " + code + "." : "Không thể sao chép mã. Hãy chọn và sao chép thủ công.", !copied);
        });
    });
})();
