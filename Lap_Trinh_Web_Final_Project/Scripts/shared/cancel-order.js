(function () {
    "use strict";

    var modalElement = document.getElementById("cancelOrderModal");
    if (!modalElement || !window.bootstrap) return;

    var form = modalElement.querySelector("[data-cancel-order-form]");
    var idInput = modalElement.querySelector("[data-cancel-order-id]");
    var statusInput = modalElement.querySelector("[data-cancel-order-status]");
    var codeLabel = modalElement.querySelector("[data-cancel-order-code]");
    var reasonInput = modalElement.querySelector("[data-cancel-reason]");
    var detailWrap = modalElement.querySelector("[data-cancel-detail-wrap]");
    var detailInput = modalElement.querySelector("[data-cancel-detail]");
    var submitButton = modalElement.querySelector("[data-cancel-submit]");
    var toast = document.querySelector("[data-cancel-toast]");
    var modal = bootstrap.Modal.getOrCreateInstance(modalElement, { backdrop: true, keyboard: true });

    modalElement.addEventListener("show.bs.modal", function () {
        document.body.classList.add("cancel-order-modal-open");
    });
    modalElement.addEventListener("hidden.bs.modal", function () {
        document.body.classList.remove("cancel-order-modal-open");
    });

    function showToast(message, isError) {
        if (!toast) return;
        toast.textContent = message;
        toast.className = "cancel-order-toast is-visible" + (isError ? " is-error" : "");
        window.clearTimeout(showToast.timer);
        showToast.timer = window.setTimeout(function () {
            toast.classList.remove("is-visible");
        }, 4500);
    }

    function selectedChoice() {
        return modalElement.querySelector("input[name='reasonChoice']:checked");
    }

    function updateDetailVisibility() {
        var selected = selectedChoice();
        var showDetail = selected && selected.value === "Other";
        detailWrap.hidden = !showDetail;
        detailInput.required = !!showDetail;
        if (!showDetail) detailInput.value = "";
    }

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest("[data-open-cancel-order]");
        if (!trigger) return;

        form.reset();
        idInput.value = trigger.getAttribute("data-order-id") || "";
        statusInput.value = trigger.getAttribute("data-order-status") || "";
        codeLabel.textContent = "#" + (trigger.getAttribute("data-order-code") || "");
        detailWrap.hidden = true;
        detailInput.required = false;
        detailInput.style.height = "";
        modal.show();
    });

    modalElement.addEventListener("change", function (event) {
        if (event.target.name === "reasonChoice") updateDetailVisibility();
    });

    detailInput.addEventListener("input", function () {
        detailInput.style.height = "auto";
        detailInput.style.height = detailInput.scrollHeight + "px";
    });

    form.addEventListener("submit", function (event) {
        event.preventDefault();
        var choice = selectedChoice();
        if (!choice) {
            showToast("Vui lòng chọn lý do hủy đơn.", true);
            return;
        }

        var reason = choice.value === "Other" ? detailInput.value.trim() : choice.value;
        if (choice.value === "Other" && reason.length < 5) {
            detailInput.setCustomValidity("Lý do khác cần ít nhất 5 ký tự.");
            detailInput.reportValidity();
            detailInput.addEventListener("input", function clearValidity() {
                detailInput.setCustomValidity("");
                detailInput.removeEventListener("input", clearValidity);
            });
            return;
        }
        if (reason.length > 500) {
            showToast("Lý do hủy không được vượt quá 500 ký tự.", true);
            return;
        }

        reasonInput.value = reason;
        submitButton.disabled = true;

        fetch(form.action, {
            method: "POST",
            body: new FormData(form),
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).then(function (response) {
            return response.json().then(function (data) {
                if (!response.ok || !data.success) throw new Error(data.message || "Không thể hủy đơn hàng.");
                return data;
            });
        }).then(function (data) {
            Object.keys(data.counts || {}).forEach(function (key) {
                document.querySelectorAll('[data-status-count="' + key + '"]').forEach(function (node) {
                    node.textContent = data.counts[key];
                });
            });
            var pendingBadge = document.querySelector("[data-pending-orders]");
            if (pendingBadge && data.counts) pendingBadge.textContent = data.counts.Pending || 0;
            modal.hide();
            var message = data.message || "Đã hủy đơn hàng.";
            if (data.notificationWarning) message += " " + data.notificationWarning;
            showToast(message, !!data.notificationWarning);
            window.setTimeout(function () { window.location.reload(); }, data.notificationWarning ? 2200 : 700);
        }).catch(function (error) {
            showToast(error.message || "Không thể hủy đơn hàng.", true);
        }).finally(function () {
            submitButton.disabled = false;
        });
    });
})();
