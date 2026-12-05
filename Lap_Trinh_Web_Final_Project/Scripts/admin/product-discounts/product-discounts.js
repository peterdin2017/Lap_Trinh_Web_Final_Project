(function () {
    "use strict";
    var root = document.querySelector("[data-product-discounts]");
    if (!root) return;

    var tokenInput = root.querySelector("input[name='__RequestVerificationToken']");
    var modalElement = document.getElementById("productDiscountModal");
    var form = modalElement.querySelector("[data-bulk-form]");
    var modal = window.bootstrap
        ? bootstrap.Modal.getOrCreateInstance(modalElement)
        : null;
    var editingProductId = null;

    function flash(type, message) {
        if (window.AdminToast && typeof window.AdminToast.show === "function") {
            window.AdminToast.show(type, message);
        } else if (typeof window.showFlash === "function") {
            window.showFlash(type, message);
        }
    }

    function post(url, fields) {
        var body = new URLSearchParams();
        Object.keys(fields).forEach(function (key) {
            if (fields[key] !== null && fields[key] !== undefined) {
                body.append(key, fields[key]);
            }
        });
        body.append("__RequestVerificationToken", tokenInput ? tokenInput.value : "");
        return fetch(url, {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                "X-Requested-With": "XMLHttpRequest"
            },
            body: body.toString()
        }).then(function (response) {
            return response.json().catch(function () { return {}; }).then(function (data) {
                if (!response.ok || !data.success) {
                    throw new Error(data.message || "Không thể cập nhật giảm giá.");
                }
                return data;
            });
        });
    }

    function selectedProductInputs() {
        return Array.prototype.slice.call(
            modalElement.querySelectorAll("[data-select-product]:checked")
        );
    }

    function setProductSelection(productId) {
        var inputs = modalElement.querySelectorAll("[data-select-product]");
        for (var i = 0; i < inputs.length; i++) {
            inputs[i].checked = String(inputs[i].value) === String(productId);
        }
        var selectAll = modalElement.querySelector("[data-select-all]");
        if (selectAll) selectAll.checked = false;
    }

    function setModalValues(percent, start, end, productId) {
        modalElement.querySelector("[data-bulk-percent]").value = percent || 10;
        modalElement.querySelector("[data-bulk-start]").value = start || "";
        modalElement.querySelector("[data-bulk-end]").value = end || "";
        editingProductId = productId || null;
        if (editingProductId) setProductSelection(editingProductId);
        else {
            var allInputs = modalElement.querySelectorAll("[data-select-product]");
            for (var i = 0; i < allInputs.length; i++) allInputs[i].checked = false;
        }
    }

    root.addEventListener("click", function (event) {
        var quick = event.target.closest("[data-quick-apply]");
        if (quick) {
            var card = quick.closest(".pd-suggestion");
            var percent = card.querySelector("[data-quick-percent]").value;
            quick.disabled = true;
            post(root.getAttribute("data-quick-url"), {
                productId: quick.getAttribute("data-product-id"),
                discountPercent: percent
            }).then(function (data) {
                flash("success", data.message);
                window.setTimeout(function () { window.location.reload(); }, 4200);
            }).catch(function (error) {
                flash("error", error.message);
                quick.disabled = false;
            });
            return;
        }

        var edit = event.target.closest("[data-edit-discount]");
        if (edit && modal) {
            setModalValues(
                edit.getAttribute("data-percent"),
                edit.getAttribute("data-start"),
                edit.getAttribute("data-end"),
                edit.getAttribute("data-product-id")
            );
            modal.show();
            return;
        }

        var remove = event.target.closest("[data-remove-discount]");
        if (remove && window.confirm("Gỡ mức giảm giá của sản phẩm này?")) {
            remove.disabled = true;
            post(root.getAttribute("data-remove-url"), {
                id: remove.getAttribute("data-product-id")
            }).then(function (data) {
                flash("success", data.message);
                window.setTimeout(function () { window.location.reload(); }, 4200);
            }).catch(function (error) {
                flash("error", error.message);
                remove.disabled = false;
            });
        }
    });

    root.querySelector("[data-open-bulk]").addEventListener("click", function () {
        if (!modal) return;
        setModalValues(10, "", "", null);
        modal.show();
    });

    var selectAll = modalElement.querySelector("[data-select-all]");
    selectAll.addEventListener("change", function () {
        var inputs = modalElement.querySelectorAll("[data-select-product]");
        for (var i = 0; i < inputs.length; i++) inputs[i].checked = selectAll.checked;
    });

    modalElement.addEventListener("change", function (event) {
        if (event.target.matches("[data-select-product]")) {
            if (editingProductId) editingProductId = null;
            var inputs = modalElement.querySelectorAll("[data-select-product]");
            var checked = modalElement.querySelectorAll("[data-select-product]:checked");
            selectAll.checked = inputs.length > 0 && checked.length === inputs.length;
        }
    });

    form.addEventListener("submit", function (event) {
        event.preventDefault();
        var selected = selectedProductInputs();
        if (selected.length === 0) {
            flash("warning", "Hãy chọn ít nhất một sản phẩm.");
            return;
        }
        var percent = parseInt(modalElement.querySelector("[data-bulk-percent]").value, 10);
        var start = modalElement.querySelector("[data-bulk-start]").value;
        var end = modalElement.querySelector("[data-bulk-end]").value;
        if (!percent || percent < 1 || percent > 90) {
            flash("warning", "Mức giảm phải từ 1% đến 90%.");
            return;
        }
        if (start && end && new Date(end) < new Date(start)) {
            flash("warning", "Ngày kết thúc phải sau ngày bắt đầu.");
            return;
        }

        var ids = selected.map(function (item) { return item.value; }).join(",");
        var fields = {
            discountPercent: percent,
            discountStartDate: start,
            discountEndDate: end
        };
        var url = root.getAttribute("data-bulk-url");
        if (editingProductId && selected.length === 1) {
            fields.productId = editingProductId;
            url = root.getAttribute("data-quick-url");
        } else {
            fields.productIds = ids;
        }

        var submit = form.querySelector("button[type='submit']");
        submit.disabled = true;
        post(url, fields).then(function (data) {
            modal.hide();
            flash("success", data.message);
            window.setTimeout(function () { window.location.reload(); }, 4200);
        }).catch(function (error) {
            flash("error", error.message);
            submit.disabled = false;
        });
    });
})();
