(function () {
    "use strict";

    var root = document.querySelector("[data-cart-root]");
    if (!root) return;

    var storageKey = "STORE_GUEST_CART";
    var isAuthenticated =
        root.getAttribute("data-user-authenticated") === "true";

    var currency = new Intl.NumberFormat("vi-VN", {
        maximumFractionDigits: 0
    });

    function money(value) {
        return currency.format(Number(value) || 0) + " ₫";
    }

    function toast(message, isError) {
        if (typeof window.showFlash === "function") {
            window.showFlash(
                isError ? "error" : "success",
                message || "Đã cập nhật giỏ hàng."
            );
        }
    }

    function readStorage() {
        try {
            var data = JSON.parse(
                window.sessionStorage.getItem(storageKey) || "[]"
            );
            return Array.isArray(data) ? data : [];
        } catch (error) {
            return [];
        }
    }

    function writeStorage(items) {
        if (isAuthenticated) return;

        try {
            window.sessionStorage.setItem(storageKey, JSON.stringify(items));
        } catch (error) {
            console.error("Không thể lưu giỏ vào sessionStorage.", error);
        }
    }

    function rowKey(row) {
        return String(row.dataset.productId) + "|" +
            String(row.dataset.variantId || "");
    }

    function rowToItem(row) {
        return {
            productId: Number(row.dataset.productId),
            variantId: row.dataset.variantId
                ? Number(row.dataset.variantId)
                : null,
            quantity: parseInt(
                row.querySelector("[data-cart-quantity]").value,
                10
            ) || 1
        };
    }

    function saveRowsToStorage() {
        if (isAuthenticated) return;

        var items = [];
        document.querySelectorAll("[data-cart-row]").forEach(function (row) {
            var input = row.querySelector("[data-cart-quantity]");
            if (input) items.push(rowToItem(row));
        });
        writeStorage(items);
    }

    function updateBadge(count) {
        var badge = document.querySelector("[data-cart-count]");
        if (!badge || typeof count !== "number") return;

        badge.textContent = String(count);
        badge.hidden = count <= 0;
        badge.classList.remove("is-bouncing");
        void badge.offsetWidth;
        badge.classList.add("is-bouncing");
    }

    function updateSelectionSummary() {
        var rows = Array.prototype.slice.call(
            document.querySelectorAll("[data-cart-row]")
        );
        var eligibleRows = rows.filter(function (row) {
            var checkbox = row.querySelector("[data-item-select]");
            return checkbox && !checkbox.disabled &&
                row.dataset.unavailable !== "true";
        });
        var selectedRows = eligibleRows.filter(function (row) {
            var checkbox = row.querySelector("[data-item-select]");
            return checkbox.checked;
        });

        var selectedItems = 0;
        var subtotal = 0;

        selectedRows.forEach(function (row) {
            var quantity = parseInt(
                row.querySelector("[data-cart-quantity]").value,
                10
            ) || 0;
            var price = parseFloat(row.dataset.unitPrice) || 0;

            selectedItems += quantity;
            subtotal += quantity * price;
        });

        var selectedSummary =
            document.querySelector("[data-selected-summary]");
        var subtotalElement =
            document.querySelector("[data-selected-subtotal]");
        var totalElement =
            document.querySelector("[data-selected-total]");
        var checkoutButton =
            document.querySelector("[data-checkout]");
        var selectAll =
            document.querySelector("[data-select-all]");
        var removeSelected =
            document.querySelector("[data-remove-selected]");
        var selectAllLabel =
            document.querySelector("[data-select-all-label]");

        if (selectedSummary) {
            selectedSummary.textContent =
                selectedRows.length + " sản phẩm được chọn · " +
                selectedItems + " món";
        }

        if (subtotalElement) subtotalElement.textContent = money(subtotal);
        if (totalElement) totalElement.textContent = money(subtotal);

        if (checkoutButton) {
            checkoutButton.disabled = selectedRows.length === 0;
        }

        if (removeSelected) {
            removeSelected.disabled = selectedRows.length === 0;
        }

        if (selectAll) {
            selectAll.disabled = eligibleRows.length === 0;
            selectAll.checked =
                eligibleRows.length > 0 &&
                selectedRows.length === eligibleRows.length;
            selectAll.indeterminate =
                selectedRows.length > 0 &&
                selectedRows.length < eligibleRows.length;
        }

        if (selectAllLabel) {
            selectAllLabel.textContent =
                "Chọn tất cả (" + eligibleRows.length + " sản phẩm · " +
                eligibleRows.reduce(function (sum, row) {
                    return sum + (parseInt(
                        row.querySelector("[data-cart-quantity]").value,
                        10
                    ) || 0);
                }, 0) + " món)";
        }
    }

    function antiforgeryToken(row) {
        var input = row
            ? row.querySelector('input[name="__RequestVerificationToken"]')
            : null;

        if (!input) {
            input = document.querySelector(
                '[data-cart-sync-form] input[name="__RequestVerificationToken"]'
            );
        }

        return input ? input.value : null;
    }

    function postForm(url, formData) {
        return fetch(url, {
            method: "POST",
            body: formData,
            credentials: "same-origin",
            headers: {
                "X-Requested-With": "XMLHttpRequest",
                "Accept": "application/json"
            }
        }).then(function (response) {
            if (!response.ok) {
                throw new Error("Yêu cầu không thành công.");
            }
            return response.json();
        });
    }

    function updateRowLoading(row, loading) {
        row.classList.toggle("is-loading", loading);
        row.querySelectorAll(
            "[data-quantity-change], [data-cart-quantity], [data-remove-item]"
        ).forEach(function (control) {
            control.disabled = loading;
        });
    }

    function updateQuantity(row, input, quantity) {
        var form = row.querySelector("form[data-cart-update-form]");
        var url = row.dataset.updateAjaxUrl;
        var token = antiforgeryToken(row);

        if (!form || !url || !token) {
            toast("Thiếu thông tin gửi yêu cầu cập nhật giỏ.", true);
            return;
        }

        var previous = parseInt(input.dataset.lastSaved, 10) || 1;
        var min = parseInt(input.min, 10) || 1;
        var max = parseInt(input.max, 10) || 1;
        quantity = Math.max(min, Math.min(parseInt(quantity, 10) || min, max));

        if (quantity === previous || input.dataset.saving === "true") return;

        input.value = String(quantity);
        input.dataset.saving = "true";

        var data = new FormData(form);
        data.set("quantity", quantity);
        updateRowLoading(row, true);

        postForm(url, data)
            .then(function (result) {
                if (!result || result.success !== true) {
                    input.value = String(previous);
                    toast(
                        result && result.message
                            ? result.message
                            : "Không thể cập nhật số lượng.",
                        true
                    );
                    return;
                }

                if (typeof result.quantity === "number") {
                    input.value = String(result.quantity);
                }

                input.dataset.lastSaved = input.value;
                saveRowsToStorage();
                updateSelectionSummary();
                updateBadge(result.totalItems);
                toast(result.message || "Đã cập nhật giỏ hàng.", false);
            })
            .catch(function () {
                input.value = String(previous);
                toast("Có lỗi kết nối. Vui lòng thử lại.", true);
            })
            .finally(function () {
                input.dataset.saving = "false";
                updateRowLoading(row, false);
            });
    }

    function removeRow(row) {
        var form = row.querySelector("form[data-cart-remove-form]");
        var url = row.dataset.removeAjaxUrl;

        if (!form || !url) {
            toast("Không tìm thấy yêu cầu xóa sản phẩm.", true);
            return Promise.resolve(false);
        }

        var data = new FormData(form);
        updateRowLoading(row, true);

        return postForm(url, data)
            .then(function (result) {
                if (!result || result.success !== true) {
                    updateRowLoading(row, false);
                    toast(
                        result && result.message
                            ? result.message
                            : "Không thể xóa sản phẩm.",
                        true
                    );
                    return false;
                }

                row.remove();
                saveRowsToStorage();
                updateSelectionSummary();
                updateBadge(result.totalItems);

                var items = document.querySelectorAll("[data-cart-row]");
                if (!items.length) {
                    window.location.reload();
                    return true;
                }

                toast(result.message || "Đã xóa sản phẩm khỏi giỏ hàng.", false);
                return true;
            })
            .catch(function () {
                updateRowLoading(row, false);
                toast("Có lỗi kết nối. Vui lòng thử lại.", true);
                return false;
            });
    }

    function syncGuestStorage() {
        if (isAuthenticated) {
            try {
                window.sessionStorage.removeItem(storageKey);
            } catch (error) {
                // Bỏ qua nếu storage không khả dụng.
            }
            return;
        }

        var syncForm = document.querySelector("[data-cart-sync-form]");
        var syncUrl = root.dataset.syncUrl;
        if (!syncForm || !syncUrl) return;

        var storedItems;

        try {
            var raw = window.sessionStorage.getItem(storageKey);

            if (raw === null) {
                saveRowsToStorage();
                return;
            }

            storedItems = JSON.parse(raw);
            if (!Array.isArray(storedItems)) storedItems = [];
        } catch (error) {
            return;
        }

        var renderedItems = [];
        document.querySelectorAll("[data-cart-row]").forEach(function (row) {
            renderedItems.push(rowToItem(row));
        });

        function normalize(list) {
            return list.map(function (item) {
                return {
                    productId: Number(item.productId),
                    variantId: item.variantId
                        ? Number(item.variantId)
                        : null,
                    quantity: Number(item.quantity)
                };
            }).sort(function (a, b) {
                return a.productId - b.productId ||
                    (a.variantId || 0) - (b.variantId || 0);
            });
        }

        if (JSON.stringify(normalize(storedItems)) ===
            JSON.stringify(normalize(renderedItems))) {
            return;
        }

        var token = antiforgeryToken(null);
        if (!token) return;

        var data = new FormData();
        data.append("__RequestVerificationToken", token);
        data.append("cartJson", JSON.stringify(storedItems));

        postForm(syncUrl, data)
            .then(function (result) {
                if (!result || result.success !== true) {
                    toast(
                        result && result.message
                            ? result.message
                            : "Không thể đồng bộ giỏ hàng.",
                        true
                    );
                    return;
                }

                if (typeof result.cartJson === "string") {
                    window.sessionStorage.setItem(storageKey, result.cartJson);
                }

                updateBadge(result.totalItems);

                var accepted = JSON.parse(
                    window.sessionStorage.getItem(storageKey) || "[]"
                );

                if (JSON.stringify(normalize(accepted)) !==
                    JSON.stringify(normalize(renderedItems))) {
                    window.location.reload();
                }
            })
            .catch(function () {
                toast("Chưa đồng bộ được giỏ hàng. Vui lòng thử lại.", true);
            });
    }

    document.querySelectorAll("[data-cart-quantity]").forEach(function (input) {
        input.dataset.lastSaved = input.value;
    });

    syncGuestStorage();
    updateSelectionSummary();

    document.addEventListener("click", function (event) {
        var quantityButton = event.target.closest("[data-quantity-change]");

        if (quantityButton) {
            var row = quantityButton.closest("[data-cart-row]");
            var input = row && row.querySelector("[data-cart-quantity]");
            if (!row || !input || input.disabled) return;

            var current = parseInt(input.dataset.lastSaved, 10) || 1;
            var delta = parseInt(quantityButton.dataset.quantityChange, 10) || 0;
            updateQuantity(row, input, current + delta);
            return;
        }

        var removeButton = event.target.closest("[data-remove-item]");
        if (removeButton) {
            event.preventDefault();

            if (!window.confirm("Bạn có chắc muốn xóa sản phẩm này khỏi giỏ hàng?")) {
                return;
            }

            var removeRowElement =
                removeButton.closest("[data-cart-row]");
            if (removeRowElement) removeRow(removeRowElement);
            return;
        }

        var removeSelectedButton =
            event.target.closest("[data-remove-selected]");

        if (removeSelectedButton && !removeSelectedButton.disabled) {
            var selectedRows = Array.prototype.slice.call(
                document.querySelectorAll("[data-cart-row]")
            ).filter(function (row) {
                var checkbox = row.querySelector("[data-item-select]");
                return checkbox && checkbox.checked && !checkbox.disabled &&
                    row.dataset.unavailable !== "true";
            });

            if (!selectedRows.length) return;

            if (!window.confirm("Xóa các sản phẩm đã chọn khỏi giỏ hàng?")) {
                return;
            }

            selectedRows.reduce(function (promise, row) {
                return promise.then(function (continueRemoving) {
                    return continueRemoving
                        ? removeRow(row)
                        : false;
                });
            }, Promise.resolve(true));
        }

        var checkoutButton = event.target.closest("[data-checkout]");
        if (checkoutButton && !checkoutButton.disabled) {
            var selected = Array.prototype.slice.call(
                document.querySelectorAll("[data-cart-row]")
            ).filter(function (row) {
                var checkbox = row.querySelector("[data-item-select]");
                return checkbox && checkbox.checked && !checkbox.disabled &&
                    row.dataset.unavailable !== "true";
            }).map(function (row) {
                return row.dataset.productId + ":" +
                    (row.dataset.variantId || "") + ":" +
                    row.querySelector("[data-cart-quantity]").value;
            });

            if (!selected.length) {
                toast("Hãy chọn ít nhất một sản phẩm để thanh toán.", true);
                return;
            }

            var checkoutUrl = root.dataset.checkoutUrl;
            if (!checkoutUrl) {
                toast("Chưa cấu hình trang thanh toán.", true);
                return;
            }

            window.location.href = checkoutUrl +
                (checkoutUrl.indexOf("?") >= 0 ? "&" : "?") +
                "items=" + encodeURIComponent(selected.join(","));
        }
    });

    document.addEventListener("change", function (event) {
        var selectAll = event.target.closest("[data-select-all]");

        if (selectAll) {
            document.querySelectorAll("[data-item-select]").forEach(function (checkbox) {
                if (!checkbox.disabled) checkbox.checked = selectAll.checked;
            });
            updateSelectionSummary();
            return;
        }

        var itemCheckbox = event.target.closest("[data-item-select]");
        if (itemCheckbox) {
            updateSelectionSummary();
            return;
        }

        var input = event.target.closest("[data-cart-quantity]");
        if (input) {
            var row = input.closest("[data-cart-row]");
            if (row) updateQuantity(row, input, input.value);
        }
    });

    document.addEventListener("submit", function (event) {
        var removeForm = event.target.closest("form[data-cart-remove-form]");
        if (removeForm) {
            event.preventDefault();

            if (!window.confirm("Bạn có chắc muốn xóa sản phẩm này khỏi giỏ hàng?")) {
                return;
            }

            var row = removeForm.closest("[data-cart-row]");
            if (row) removeRow(row);
        }

        var updateForm = event.target.closest("form[data-cart-update-form]");
        if (updateForm) {
            event.preventDefault();

            var updateRowElement = updateForm.closest("[data-cart-row]");
            var input = updateForm.querySelector("[data-cart-quantity]");

            if (updateRowElement && input) {
                updateQuantity(updateRowElement, input, input.value);
            }
        }
    });
})();
