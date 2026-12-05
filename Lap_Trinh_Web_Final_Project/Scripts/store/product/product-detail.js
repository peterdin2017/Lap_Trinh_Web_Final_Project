(function () {
    "use strict";

    var root = document.querySelector("[data-product-detail]");
    if (!root) return;

    var form = document.getElementById("productPurchaseForm");
    if (!form) return;

    var guestCartStorageKey = "STORE_GUEST_CART";
    var hasVariants = root.getAttribute("data-has-variants") === "true";
    var isAuthenticated =
        root.getAttribute("data-user-authenticated") === "true";

    var variantButtons = Array.prototype.slice.call(
        root.querySelectorAll("[data-variant-choice]")
    );

    var galleryButtons = Array.prototype.slice.call(
        root.querySelectorAll("[data-gallery-image]")
    );

    var mainImage = root.querySelector("[data-main-image]");
    var priceElement = root.querySelector("[data-product-price]");
    var originalPriceElement = root.querySelector("[data-product-original-price]");
    var discountBadgeElement = root.querySelector("[data-product-discount]");
    var stockCount = root.querySelector("[data-stock-count]");
    var stockStatus = root.querySelector("[data-stock-status]");
    var quantityInput = root.querySelector("[data-quantity-input]");
    var quantityField = root.querySelector("[data-quantity-field]");
    var variantIdField = root.querySelector("[data-variant-id-field]");
    var buyNowField = root.querySelector("[data-buy-now-field]");
    var cartSubmit = root.querySelector("[data-cart-submit]");
    var buySubmit = root.querySelector("[data-buy-submit]");
    var selectHint = root.querySelector("[data-select-hint]");

    var selectedVariant = null;
    var lastSubmitButton = null;
    var cartRequestPending = false;

    function showToast(message, type) {
        if (typeof window.showFlash !== "function") {
            console.error(
                "Không tìm thấy showFlash. Kiểm tra Scripts/store/flash.js trong layout."
            );
            return;
        }

        var flashType = type === "success" ? "success" : "error";

        window.showFlash(
            flashType,
            message || "Đã thêm sản phẩm vào giỏ hàng."
        );
    }

    function saveGuestCartItem(productId, variantId, quantity) {
        if (isAuthenticated || !productId || quantity < 1) {
            return;
        }

        try {
            var items = JSON.parse(
                window.sessionStorage.getItem(guestCartStorageKey) || "[]"
            );

            if (!Array.isArray(items)) {
                items = [];
            }

            var normalizedProductId = String(productId);
            var normalizedVariantId = variantId
                ? String(variantId)
                : "";

            var existingItem = items.find(function (item) {
                return String(item.productId) === normalizedProductId &&
                    String(item.variantId || "") === normalizedVariantId;
            });

            if (existingItem) {
                existingItem.quantity =
                    (parseInt(existingItem.quantity, 10) || 0) + quantity;
            } else {
                items.push({
                    productId: Number(productId),
                    variantId: normalizedVariantId
                        ? Number(normalizedVariantId)
                        : null,
                    quantity: quantity
                });
            }

            window.sessionStorage.setItem(
                guestCartStorageKey,
                JSON.stringify(items)
            );
        } catch (error) {
            // sessionStorage có thể bị trình duyệt chặn; thao tác server vẫn thành công.
            console.error(
                "Không thể lưu giỏ hàng vào sessionStorage.",
                error
            );
        }
    }

    function formatPrice(value) {
        var number = Number(value);
        if (!isFinite(number)) return "";

        return new Intl.NumberFormat("vi-VN", {
            maximumFractionDigits: 0
        }).format(number) + " ₫";
    }

    function updateCartBadge(totalItems) {
        var badges = document.querySelectorAll("[data-cart-count]");
        var count = Math.max(0, parseInt(totalItems, 10) || 0);

        Array.prototype.forEach.call(badges, function (badge) {
            badge.textContent = String(count);
            badge.hidden = count <= 0;
            badge.classList.remove("is-bouncing");

            window.requestAnimationFrame(function () {
                badge.classList.add("is-bouncing");
            });

            window.setTimeout(function () {
                badge.classList.remove("is-bouncing");
            }, 500);
        });
    }

    function setButtonLoading(button, isLoading) {
        if (!button) return;

        if (isLoading) {
            if (!button.hasAttribute("data-original-html")) {
                button.setAttribute("data-original-html", button.innerHTML);
            }

            button.disabled = true;
            button.classList.add("is-loading");
            button.innerHTML =
                '<span class="store-detail__button-spinner" aria-hidden="true"></span>' +
                "<span>Đang thêm...</span>";
            return;
        }

        var originalHtml = button.getAttribute("data-original-html");

        if (originalHtml !== null) {
            button.innerHTML = originalHtml;
            button.removeAttribute("data-original-html");
        }

        button.classList.remove("is-loading");

        var stock = getCurrentStock();
        button.disabled = stock <= 0 || (hasVariants && !selectedVariant);
    }

    function getCurrentStock() {
        if (selectedVariant) {
            return Math.max(
                0,
                parseInt(
                    selectedVariant.getAttribute("data-variant-stock"),
                    10
                ) || 0
            );
        }

        if (hasVariants) return 0;

        return Math.max(
            0,
            parseInt(quantityInput ? quantityInput.max : "0", 10) || 0
        );
    }

    function updateMainImage(url) {
        if (!mainImage || !url) return;

        var fallback = mainImage.nextElementSibling;
        mainImage.classList.add("is-changing");

        mainImage.onload = function () {
            mainImage.hidden = false;

            if (fallback) {
                fallback.hidden = true;
            }

            window.requestAnimationFrame(function () {
                mainImage.classList.remove("is-changing");
            });
        };

        mainImage.onerror = function () {
            mainImage.hidden = true;

            if (fallback) {
                fallback.hidden = false;
            }

            mainImage.classList.remove("is-changing");
        };

        mainImage.src = url;
    }

    function activateThumbnail(url, variantId) {
        galleryButtons.forEach(function (button) {
            var active =
                button.getAttribute("data-gallery-image") === url;

            button.classList.toggle("is-active", active);
            button.setAttribute(
                "aria-pressed",
                active ? "true" : "false"
            );
        });

        if (variantId) {
            var matchingVariant = variantButtons.find(function (button) {
                return button.getAttribute("data-variant-id") === variantId;
            });

            if (matchingVariant && !matchingVariant.disabled) {
                selectVariant(matchingVariant, false);
            }
        }

        updateMainImage(url);
    }

    function setStock(stock) {
        var available = Math.max(0, parseInt(stock, 10) || 0);

        if (stockCount) {
            stockCount.textContent =
                new Intl.NumberFormat("vi-VN").format(available) +
                " sản phẩm";
        }

        if (stockStatus) {
            stockStatus.textContent =
                available > 0 ? "Còn hàng" : "Tạm hết hàng";

            stockStatus.classList.toggle("is-out", available <= 0);
        }

        if (quantityInput) {
            quantityInput.max = String(Math.max(1, available));

            if (available <= 0) {
                quantityInput.value = "1";
            } else {
                var currentQuantity =
                    parseInt(quantityInput.value, 10) || 1;

                if (currentQuantity > available) {
                    quantityInput.value = String(available);
                }
            }
        }

        if (cartSubmit) {
            cartSubmit.disabled = available <= 0;
        }

        if (buySubmit) {
            buySubmit.disabled = available <= 0;
        }

        return available;
    }

    function selectVariant(button, useVariantImage) {
        if (!button || button.disabled) return;

        selectedVariant = button;

        variantButtons.forEach(function (item) {
            var active = item === button;

            item.classList.toggle("is-selected", active);
            item.setAttribute(
                "aria-pressed",
                active ? "true" : "false"
            );

            var check = item.querySelector("i");

            if (active && !check) {
                check = document.createElement("i");
                check.className = "bi bi-check-circle-fill";
                check.setAttribute("aria-hidden", "true");
                item.appendChild(check);
            } else if (!active && check) {
                check.parentNode.removeChild(check);
            }
        });

        if (variantIdField) {
            variantIdField.value =
                button.getAttribute("data-variant-id");
        }

        if (priceElement) {
            priceElement.textContent = formatPrice(
                button.getAttribute("data-variant-price")
            );
            var selectedDiscount = parseInt(button.getAttribute("data-variant-discount"), 10) || 0;
            priceElement.classList.toggle("is-discounted", selectedDiscount > 0);
        }
        var variantDiscount = parseInt(button.getAttribute("data-variant-discount"), 10) || 0;
        if (originalPriceElement) {
            originalPriceElement.textContent = formatPrice(button.getAttribute("data-variant-original-price"));
            originalPriceElement.style.display = variantDiscount > 0 ? "" : "none";
        }
        if (discountBadgeElement) {
            discountBadgeElement.textContent = variantDiscount > 0 ? "Giảm " + variantDiscount + "%" : "";
            discountBadgeElement.style.display = variantDiscount > 0 ? "" : "none";
        }

        var available = setStock(
            button.getAttribute("data-variant-stock")
        );

        if (selectHint) {
            selectHint.hidden = available > 0;
        }

        var variantImage =
            button.getAttribute("data-variant-image");

        if (useVariantImage !== false && variantImage) {
            updateMainImage(variantImage);
            activateThumbnail(variantImage, "");
        }
    }

    variantButtons.forEach(function (button) {
        button.addEventListener("click", function () {
            selectVariant(button, true);
        });
    });

    galleryButtons.forEach(function (button) {
        button.addEventListener("click", function () {
            activateThumbnail(
                button.getAttribute("data-gallery-image"),
                button.getAttribute("data-gallery-variant-id")
            );
        });
    });

    var initialVariant = variantButtons.find(function (button) {
        return button.classList.contains("is-selected");
    });

    if (initialVariant) {
        selectVariant(initialVariant, false);
    } else if (!hasVariants && quantityInput) {
        setStock(quantityInput.max);
    } else if (hasVariants) {
        if (cartSubmit) cartSubmit.disabled = true;
        if (buySubmit) buySubmit.disabled = true;
        if (selectHint) selectHint.hidden = false;
    }

    if (quantityInput) {
        quantityInput.addEventListener("input", function () {
            var max = Math.max(
                1,
                parseInt(quantityInput.max, 10) || 1
            );

            var value = parseInt(quantityInput.value, 10);
            if (!isFinite(value)) return;

            quantityInput.value = String(
                Math.max(1, Math.min(max, value))
            );
        });

        var minusButton =
            root.querySelector("[data-quantity-minus]");

        if (minusButton) {
            minusButton.addEventListener("click", function () {
                quantityInput.value = String(
                    Math.max(
                        1,
                        (parseInt(quantityInput.value, 10) || 1) - 1
                    )
                );
            });
        }

        var plusButton =
            root.querySelector("[data-quantity-plus]");

        if (plusButton) {
            plusButton.addEventListener("click", function () {
                var max = Math.max(
                    1,
                    parseInt(quantityInput.max, 10) || 1
                );

                quantityInput.value = String(
                    Math.min(
                        max,
                        (parseInt(quantityInput.value, 10) || 1) + 1
                    )
                );
            });
        }
    }

    form.addEventListener("click", function (event) {
        var target = event.target;
        var button = target && target.closest
            ? target.closest("button[type='submit']")
            : null;

        if (!button) return;

        lastSubmitButton = button;

        if (buyNowField) {
            buyNowField.value =
                button.hasAttribute("data-buy-submit")
                    ? "true"
                    : "false";
        }
    });

    form.addEventListener("submit", function (event) {
        var submitButton = event.submitter || lastSubmitButton;
        var isCartAction = submitButton &&
            submitButton.hasAttribute("data-cart-submit");

        var stock = getCurrentStock();
        var quantity = parseInt(
            quantityInput ? quantityInput.value : "1",
            10
        ) || 0;

        if (hasVariants && !selectedVariant) {
            event.preventDefault();

            if (selectHint) {
                selectHint.hidden = false;
            }

            showToast("Vui lòng chọn phiên bản sản phẩm.", "error");
            return;
        }

        if (quantity < 1 || quantity > stock) {
            event.preventDefault();
            showToast(
                "Số lượng vượt quá tồn kho hiện tại.",
                "error"
            );
            return;
        }

        if (quantityField) {
            quantityField.value = String(quantity);
        }

        if (buyNowField) {
            buyNowField.value = isCartAction ? "false" : "true";
        }

        // Mua ngay gửi form thường để chuyển sang giỏ hàng.
        if (!isCartAction) return;

        // Thêm vào giỏ gửi AJAX, không tải lại trang.
        event.preventDefault();

        if (cartRequestPending) return;

        var ajaxUrl = form.getAttribute("data-ajax-url");

        if (!ajaxUrl) {
            showToast(
                "Chưa cấu hình địa chỉ xử lý thêm giỏ hàng.",
                "error"
            );
            return;
        }

        cartRequestPending = true;
        setButtonLoading(cartSubmit, true);

        var formData = new FormData(form);

        fetch(ajaxUrl, {
            method: "POST",
            body: formData,
            credentials: "same-origin",
            headers: {
                "Accept": "application/json",
                "X-Requested-With": "XMLHttpRequest"
            }
        })
            .then(function (response) {
                return response.json().then(function (data) {
                    return {
                        ok: response.ok,
                        data: data
                    };
                });
            })
            .then(function (result) {
                var data = result.data || {};

                if (data.loginUrl) {
                    window.location.href = data.loginUrl;
                    return;
                }

                if (!result.ok || data.success !== true) {
                    showToast(
                        data.message ||
                        "Không thể thêm sản phẩm vào giỏ hàng.",
                        "error"
                    );
                    return;
                }

                var productIdField =
                    form.querySelector('[name="productId"]');

                var productId = productIdField
                    ? productIdField.value
                    : root.getAttribute("data-product-id");

                var variantId = variantIdField
                    ? variantIdField.value
                    : null;

                saveGuestCartItem(
                    productId,
                    variantId,
                    quantity
                );

                if (typeof data.totalItems !== "undefined") {
                    updateCartBadge(data.totalItems);
                }

                showToast(
                    data.message ||
                    "Đã thêm sản phẩm vào giỏ hàng.",
                    "success"
                );
            })
            .catch(function () {
                showToast("Có lỗi kết nối. Vui lòng thử lại.", "error");
            })
            .finally(function () {
                cartRequestPending = false;
                setButtonLoading(cartSubmit, false);
            });
    });

    var description =
        root.querySelector("[data-description-text]");

    var descriptionToggle =
        root.querySelector("[data-description-toggle]");

    if (description && descriptionToggle) {
        window.requestAnimationFrame(function () {
            if (description.scrollHeight > description.clientHeight + 4) {
                descriptionToggle.hidden = false;
            }
        });

        descriptionToggle.addEventListener("click", function () {
            var expanded =
                description.classList.toggle("is-expanded");

            descriptionToggle.textContent =
                expanded ? "Thu gọn" : "Xem thêm";

            descriptionToggle.setAttribute(
                "aria-expanded",
                expanded ? "true" : "false"
            );
        });
    }
})();
