(function () {
    "use strict";

    var form = document.getElementById("checkoutForm");
    var input = document.getElementById("voucherCodeInput");
    var applyButton = document.getElementById("applyVoucherButton");
    var message = document.getElementById("voucherMessage");
    var modal = document.getElementById("voucherWalletModal");
    var walletList = document.getElementById("voucherWalletList");
    var hiddenCode = document.getElementById("VoucherCode");
    var hiddenId = document.getElementById("VoucherId");
    var openWallet = document.getElementById("openVoucherWallet");
    var appliedCard = document.getElementById("checkoutVoucherApplied");
    var appliedCode = document.getElementById("checkoutVoucherAppliedCode");
    var appliedDiscount = document.getElementById("checkoutVoucherAppliedDiscount");
    var removeVoucher = document.getElementById("removeCheckoutVoucher");
    var subtotalElement = document.getElementById("checkoutSubtotal");
    var subtotalRow = document.getElementById("checkoutSubtotalRow");
    var modalCodeInput = document.getElementById("voucherModalCodeInput");
    var modalApplyForm = document.getElementById("voucherModalApplyForm");
    var modalApplyButton = document.getElementById("applyVoucherModalButton");
    var confirmButton = document.getElementById("confirmVoucherSelection");
    var selectionSummary = document.getElementById("voucherSelectionSummary");
    var selectedVoucher = null;

    if (!form || !input || !applyButton || !modal) return;

    function money(value) {
        return Number(value || 0).toLocaleString("vi-VN") + "đ";
    }

    function escapeHtml(value) {
        return String(value == null ? "" : value).replace(/[&<>"']/g, function (character) {
            return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[character];
        });
    }

    function appendCheckoutFields(data) {
        ["Source", "SelectedItems", "BuyNowProductId", "BuyNowVariantId", "BuyNowQuantity"].forEach(function (id) {
            var field = document.getElementById(id);
            if (!field) return;
            var key = ({ BuyNowProductId: "productId", BuyNowVariantId: "variantId", BuyNowQuantity: "quantity" })[id] || id.charAt(0).toLowerCase() + id.slice(1);
            data.append(key, field.value || "");
        });
    }

    function setMessage(text, isError) {
        if (!message) return;
        message.textContent = text || "";
        message.style.color = isError ? "#dc2626" : "#047857";
    }

    function closeModal() {
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        document.body.classList.remove("checkout-modal-open");
    }

    function openModal() {
        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        document.body.classList.add("checkout-modal-open");
    }

    function applyCode(code, onSuccess) {
        code = (code || "").trim().toUpperCase();
        if (!code) {
            setMessage("Vui lòng nhập mã voucher.", true);
            return Promise.resolve(false);
        }
        var token = form.querySelector("input[name='__RequestVerificationToken']");
        var data = new URLSearchParams();
        if (token) data.append("__RequestVerificationToken", token.value);
        data.append("code", code);
        appendCheckoutFields(data);
        applyButton.disabled = true;
        if (modalApplyButton) modalApplyButton.disabled = true;

        return fetch(applyButton.getAttribute("data-url"), {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                "X-Requested-With": "XMLHttpRequest"
            },
            body: data.toString()
        }).then(function (response) {
            return response.json().then(function (result) {
                if (!response.ok) throw new Error(result.message || "Không thể áp dụng voucher.");
                return result;
            });
        }).then(function (result) {
            if (result.loginUrl) {
                window.location.href = result.loginUrl;
                return false;
            }
            if (!result.success) {
                setMessage(result.message || "Voucher chưa thể áp dụng.", true);
                return false;
            }

            hiddenCode.value = result.code;
            if (hiddenId) hiddenId.value = result.voucherId || "";
            input.value = result.code;
            if (modalCodeInput) modalCodeInput.value = result.code;
            subtotalElement.textContent = money(result.subtotal);
            document.getElementById("checkoutDiscount").textContent = "-" + money(result.discount);
            document.getElementById("checkoutAppliedVoucher").textContent = result.code;
            document.getElementById("checkoutDiscountRow").style.display = "";
            document.getElementById("checkoutTotal").textContent = money(result.total);
            if (appliedCard) appliedCard.style.display = "";
            if (appliedCode) appliedCode.textContent = result.code;
            if (appliedDiscount) appliedDiscount.textContent = "(-" + money(result.discount) + ")";
            setMessage(result.message, false);
            if (typeof onSuccess === "function") onSuccess(result);
            return true;
        }).catch(function (error) {
            setMessage(error.message || "Không thể kiểm tra voucher. Vui lòng thử lại.", true);
            return false;
        }).finally(function () {
            applyButton.disabled = false;
            if (modalApplyButton) modalApplyButton.disabled = false;
        });
    }

    function formatDate(value) {
        var match = /\/Date\((\d+)\)\//.exec(String(value || ""));
        var date = match ? new Date(Number(match[1])) : new Date(value);
        if (isNaN(date.getTime())) return "";
        return String(date.getDate()).padStart(2, "0") + "/" +
            String(date.getMonth() + 1).padStart(2, "0") + "/" + date.getFullYear();
    }

    function discountLabel(voucher) {
        var value = Number(voucher.DiscountValue || 0);
        return String(voucher.DiscountType).toUpperCase() === "PERCENT"
            ? value + "%"
            : (value >= 1000 ? (value / 1000).toLocaleString("vi-VN") + "K" : money(value));
    }

    function updateSelectionSummary() {
        var selected = walletList.querySelector("input[name='checkoutVoucherChoice']:checked");
        selectedVoucher = selected ? {
            id: selected.value,
            code: selected.dataset.code,
            discount: Number(selected.dataset.discount || 0)
        } : null;
        if (selectionSummary) {
            selectionSummary.textContent = selectedVoucher
                ? "Đã chọn 1 voucher · Giảm " + money(selectedVoucher.discount)
                : "Chưa chọn voucher";
        }
        if (confirmButton) confirmButton.disabled = !selectedVoucher;
        walletList.querySelectorAll(".checkout-voucher-option").forEach(function (card) {
            card.classList.toggle("is-selected", !!card.querySelector("input:checked"));
        });
    }

    function renderVouchers(vouchers) {
        if (!vouchers || !vouchers.length) {
            walletList.innerHTML = '<div class="checkout-voucher-empty"><i class="bi bi-ticket-perforated"></i><span>Hiện chưa có voucher phù hợp.</span></div>';
            return;
        }
        var currentCode = hiddenCode.value;
        walletList.innerHTML = vouchers.map(function (voucher) {
            var code = escapeHtml(voucher.Code);
            var id = escapeHtml(voucher.VoucherId);
            var title = escapeHtml(voucher.Title || "Ưu đãi của cửa hàng");
            var usable = !!voucher.IsUsable;
            var checked = currentCode && currentCode.toUpperCase() === String(voucher.Code).toUpperCase();
            var condition = Number(voucher.MinOrderAmount || 0) > 0
                ? "Đơn tối thiểu " + money(voucher.MinOrderAmount)
                : "Không yêu cầu giá trị đơn tối thiểu";
            var warning = usable
                ? ""
                : '<div class="checkout-voucher-option__warning">' +
                (Number(voucher.RemainingAmount || 0) > 0
                    ? "Mua thêm " + money(voucher.RemainingAmount) + " để áp dụng mã này"
                    : "Voucher hiện chưa thể sử dụng") +
                '</div>';
            var discount = Number(voucher.DiscountAmount || 0);
            return '<label class="checkout-voucher-option ' + (usable ? "" : "is-unavailable") + (checked ? " is-selected" : "") + '">' +
                '<span class="checkout-voucher-option__ticket"><small>ƯU ĐÃI</small><strong>' + escapeHtml(discountLabel(voucher)) + '</strong></span>' +
                '<span class="checkout-voucher-option__details"><strong>' + title + '</strong><span>' + condition + '</span><small>HSD: ' + escapeHtml(formatDate(voucher.EndDate)) + '</small></span>' +
                '<span class="checkout-voucher-option__radio"><input type="radio" name="checkoutVoucherChoice" value="' + id + '" data-code="' + code + '" data-discount="' + discount + '" ' + (usable ? "" : "disabled") + (checked && usable ? " checked" : "") + ' aria-label="Chọn mã ' + code + '"></span>' + warning +
                '</label>';
        }).join("");
        walletList.querySelectorAll("input[name='checkoutVoucherChoice']").forEach(function (radio) {
            radio.addEventListener("change", updateSelectionSummary);
        });
        updateSelectionSummary();
    }

    function loadVoucherList() {
        walletList.innerHTML = '<p class="checkout-voucher-loading">Đang tải voucher...</p>';
        var params = new URLSearchParams();
        appendCheckoutFields(params);
        fetch(openWallet.getAttribute("data-url") + "?" + params.toString(), { credentials: "same-origin" })
            .then(function (response) {
                if (!response.ok) throw new Error("Không thể tải danh sách voucher.");
                return response.json();
            })
            .then(function (result) {
                if (!result.success) throw new Error(result.message || "Không thể tải danh sách voucher.");
                renderVouchers(result.vouchers);
            })
            .catch(function (error) {
                walletList.innerHTML = '<p class="checkout-voucher-error">' + escapeHtml(error.message) + '</p>';
            });
    }

    applyButton.addEventListener("click", function () { applyCode(input.value); });
    input.addEventListener("keydown", function (event) {
        if (event.key === "Enter") { event.preventDefault(); applyCode(input.value); }
    });

    openWallet.addEventListener("click", function () { openModal(); loadVoucherList(); });
    document.getElementById("closeVoucherWallet").addEventListener("click", closeModal);
    modal.querySelectorAll("[data-voucher-modal-close]").forEach(function (button) {
        button.addEventListener("click", closeModal);
    });
    modal.addEventListener("click", function (event) { if (event.target === modal) closeModal(); });
    document.addEventListener("keydown", function (event) { if (event.key === "Escape") closeModal(); });

    if (modalApplyForm) modalApplyForm.addEventListener("submit", function (event) {
        event.preventDefault();
        applyCode(modalCodeInput.value, function () { closeModal(); });
    });

    if (confirmButton) confirmButton.addEventListener("click", function () {
        if (!selectedVoucher) return;
        confirmButton.disabled = true;
        applyCode(selectedVoucher.code, function () { closeModal(); });
    });

    if (removeVoucher) removeVoucher.addEventListener("click", function () {
        var subtotal = Number(subtotalElement.getAttribute("data-value") || 0);
        var shipping = Number(subtotalRow && subtotalRow.getAttribute("data-shipping") || 0);
        hiddenCode.value = "";
        if (hiddenId) hiddenId.value = "";
        input.value = "";
        if (modalCodeInput) modalCodeInput.value = "";
        if (appliedCard) appliedCard.style.display = "none";
        document.getElementById("checkoutDiscountRow").style.display = "none";
        document.getElementById("checkoutDiscount").textContent = "-" + money(0);
        document.getElementById("checkoutAppliedVoucher").textContent = "";
        document.getElementById("checkoutTotal").textContent = money(subtotal + shipping);
        setMessage("Đã gỡ mã giảm giá.", false);
    });
})();
