(function () {
    "use strict";

    // ===== Phần tử dùng chung =====
    var modal = document.querySelector("[data-share-modal]");
    var modalImage = null;
    var modalImageFallback = null;
    var modalName = null;
    var modalPrice = null;
    var modalOriginalPrice = null;
    var modalLinkInput = null;
    var modalCopyButton = null;
    var modalCloseButton = null;

    if (modal) {
        modalImage = modal.querySelector("[data-share-preview-image]");
        modalImageFallback = modal.querySelector("[data-share-preview-noimage]");
        modalName = modal.querySelector("[data-share-preview-name]");
        modalPrice = modal.querySelector("[data-share-preview-price]");
        modalOriginalPrice = modal.querySelector("[data-share-preview-original]");
        modalLinkInput = modal.querySelector("[data-share-link-input]");
        modalCopyButton = modal.querySelector("[data-share-modal-copy]");
        modalCloseButton = modal.querySelector(".share-modal__close");
    }

    // Sản phẩm đang được mở trong modal và nút đã mở modal (để trả lại focus khi đóng)
    var currentShare = null;
    var lastFocusedElement = null;

    // ===== Hàm tiện ích =====

    function toAbsoluteUrl(url) {
        try {
            return new URL(url, window.location.href).href;
        } catch (error) {
            return url;
        }
    }

    function cleanText(text) {
        return (text || "").replace(/\s+/g, " ").trim();
    }

    function showMessage(type, text) {
        // Dùng chung hệ thống thông báo flash của Storefront
        if (typeof window.showFlash === "function") {
            window.showFlash(type, text);
        }
    }

    function isMobileDevice() {
        var userAgent = navigator.userAgent || "";

        if (/Android|iPhone|iPad|iPod/i.test(userAgent)) {
            return true;
        }

        // iPad mới báo là Macintosh nhưng có cảm ứng
        if (/Macintosh/i.test(userAgent) && navigator.maxTouchPoints > 1) {
            return true;
        }

        return false;
    }

    // Cách sao chép dự phòng cho trình duyệt cũ hoặc trang không có HTTPS
    function fallbackCopy(text) {
        var textarea = document.createElement("textarea");
        var copied = false;

        textarea.value = text;
        textarea.setAttribute("readonly", "");
        textarea.style.position = "fixed";
        textarea.style.top = "-1000px";
        document.body.appendChild(textarea);
        textarea.select();

        try {
            copied = document.execCommand("copy");
        } catch (error) {
            copied = false;
        }

        document.body.removeChild(textarea);
        return copied;
    }

    // Trả về Promise: true nếu sao chép thành công
    function copyText(text) {
        if (navigator.clipboard && window.isSecureContext) {
            return navigator.clipboard.writeText(text).then(
                function () { return true; },
                function () { return fallbackCopy(text); }
            );
        }

        return Promise.resolve(fallbackCopy(text));
    }

    // Đổi nút sang trạng thái "Đã sao chép" trong 2 giây
    function markCopied(button) {
        if (!button) {
            return;
        }

        var label = button.querySelector("[data-share-label]");

        if (button.shareResetTimer) {
            clearTimeout(button.shareResetTimer);
        }

        if (label && !button.hasAttribute("data-share-original-label")) {
            button.setAttribute("data-share-original-label", label.textContent);
        }

        button.classList.add("is-copied");

        if (label) {
            label.textContent = "✓ Đã sao chép";
        }

        button.shareResetTimer = setTimeout(function () {
            button.classList.remove("is-copied");

            if (label && button.hasAttribute("data-share-original-label")) {
                label.textContent = button.getAttribute("data-share-original-label");
            }
        }, 2000);
    }

    // ===== Lấy thông tin sản phẩm từ nút bấm =====

    function readProduct(button) {
        var product = {
            productId: parseInt(button.getAttribute("data-product-id"), 10) || 0,
            url: toAbsoluteUrl(button.getAttribute("data-share-url") || window.location.href),
            name: button.getAttribute("data-share-name") || document.title,
            price: button.getAttribute("data-share-price") || "",
            originalPrice: button.getAttribute("data-share-original") || "",
            image: button.getAttribute("data-share-image") || ""
        };

        // Trang chi tiết: giá và ảnh thay đổi theo phiên bản đang chọn nên đọc trực tiếp từ trang
        if (button.hasAttribute("data-share-live")) {
            var priceElement = document.querySelector("[data-product-price]");
            var originalElement = document.querySelector("[data-product-original-price]");
            var imageElement = document.querySelector("[data-main-image]");

            if (priceElement) {
                product.price = cleanText(priceElement.textContent);
            }

            product.originalPrice = "";
            if (originalElement && window.getComputedStyle(originalElement).display !== "none") {
                product.originalPrice = cleanText(originalElement.textContent);
            }

            if (imageElement && imageElement.getAttribute("src")) {
                product.image = imageElement.src;
            }
        }

        return product;
    }

    // Nút nằm trong modal dùng sản phẩm đang mở, nút ngoài trang đọc từ data-*
    function getProduct(button) {
        if (modal && modal.contains(button) && currentShare) {
            return currentShare;
        }

        return readProduct(button);
    }

    // ===== Các kênh chia sẻ =====

    function copyLink(button) {
        var product = getProduct(button);

        if (!product.url) {
            return;
        }

        copyText(product.url).then(function (copied) {
            if (copied) {
                markCopied(button);
                showMessage("success", "Đã sao chép liên kết sản phẩm.");
            } else {
                showMessage("error", "Không thể sao chép tự động. Vui lòng sao chép thủ công.");
            }
        });
    }

    function shareFacebook(button) {
        var product = getProduct(button);
        var width = 600;
        var height = 450;
        var left = Math.max(0, Math.round((window.screen.width - width) / 2));
        var top = Math.max(0, Math.round((window.screen.height - height) / 2));
        var shareUrl = "https://www.facebook.com/sharer/sharer.php?u=" +
            encodeURIComponent(product.url);

        window.open(
            shareUrl,
            "facebook-share",
            "width=" + width + ",height=" + height + ",left=" + left + ",top=" + top +
            ",menubar=no,toolbar=no,location=no,status=no,scrollbars=yes,resizable=yes"
        );

    }

    // Zalo không có địa chỉ chia sẻ công khai cho website, nên mở Zalo Web và đã chép sẵn link để dán
    function shareZalo(button) {
        var product = getProduct(button);

        window.open("https://chat.zalo.me/", "_blank", "noopener");

        copyText(product.url).then(function (copied) {
            if (copied) {
                showMessage("success", "Đã sao chép liên kết. Hãy dán vào Zalo để gửi.");
            } else {
                showMessage("info", "Hãy sao chép liên kết và dán vào Zalo để gửi.");
            }
        });

    }

    function shareEmail(button) {
        var product = getProduct(button);
        var subject = product.name;
        var body = product.name;

        if (product.price) {
            body += " - " + product.price;
        }

        body += "\n" + product.url;

        window.location.href = "mailto:?subject=" + encodeURIComponent(subject) +
            "&body=" + encodeURIComponent(body);

    }

    // Điện thoại: mở hộp thoại chia sẻ của máy. Máy tính: mở modal.
    function openShare(button) {
        var product = readProduct(button);

        if (isMobileDevice() && navigator.share) {
            var text = product.name;

            if (product.price) {
                text += " - " + product.price;
            }

            navigator.share({
                title: product.name,
                text: text,
                url: product.url
            }).then(function () {
            }).catch(function (error) {
                // Khách tự đóng hộp thoại thì không làm gì thêm
                if (error && error.name === "AbortError") {
                    return;
                }

                openModal(product, button);
            });

            return;
        }

        openModal(product, button);
    }

    // ===== Modal chia sẻ =====

    function openModal(product, trigger) {
        if (!modal) {
            return;
        }

        currentShare = product;
        lastFocusedElement = trigger || document.activeElement;

        modalName.textContent = product.name;
        modalPrice.textContent = product.price;

        if (product.originalPrice) {
            modalOriginalPrice.textContent = product.originalPrice;
            modalOriginalPrice.hidden = false;
        } else {
            modalOriginalPrice.textContent = "";
            modalOriginalPrice.hidden = true;
        }

        if (product.image) {
            modalImage.src = product.image;
            modalImage.alt = product.name;
            modalImage.hidden = false;
            modalImageFallback.hidden = true;
        } else {
            modalImage.removeAttribute("src");
            modalImage.hidden = true;
            modalImageFallback.hidden = false;
        }

        modalLinkInput.value = product.url;
        modalCopyButton.classList.remove("is-copied");

        modal.hidden = false;
        document.body.classList.add("share-modal-open");

        if (modalCloseButton) {
            modalCloseButton.focus();
        }
    }

    function closeModal() {
        if (!modal || modal.hidden) {
            return;
        }

        modal.hidden = true;
        document.body.classList.remove("share-modal-open");
        currentShare = null;

        if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
            lastFocusedElement.focus();
        }
    }

    // Giữ phím Tab xoay vòng trong modal
    function keepFocusInModal(event) {
        var focusable = modal.querySelectorAll(
            "button:not([disabled]), input:not([disabled]), a[href]"
        );

        if (focusable.length === 0) {
            return;
        }

        var first = focusable[0];
        var last = focusable[focusable.length - 1];

        if (event.shiftKey && document.activeElement === first) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
            event.preventDefault();
            first.focus();
        }
    }

    // Nút chia sẻ nhanh trên thẻ sản phẩm (gọi từ onclick trong _ProductCardPartial)
    window.quickShareProduct = function (button) {
        if (!button) {
            return;
        }

        var url = toAbsoluteUrl(button.getAttribute("data-share-url") || window.location.href);

        copyText(url).then(function (copied) {
            if (copied) {
                markCopied(button);
                showMessage("success", "✓ Đã sao chép liên kết sản phẩm");
            } else {
                showMessage("error", "Không thể sao chép tự động. Vui lòng sao chép thủ công.");
            }
        });
    };

    // ===== Lắng nghe sự kiện =====

    document.addEventListener("click", function (event) {
        var target = event.target;

        if (!target || !target.closest) {
            return;
        }

        var copyButton = target.closest("[data-share-copy]");
        if (copyButton) {
            event.preventDefault();
            copyLink(copyButton);
            return;
        }

        var facebookButton = target.closest("[data-share-facebook]");
        if (facebookButton) {
            event.preventDefault();
            shareFacebook(facebookButton);
            return;
        }

        var zaloButton = target.closest("[data-share-zalo]");
        if (zaloButton) {
            event.preventDefault();
            shareZalo(zaloButton);
            return;
        }

        var emailButton = target.closest("[data-share-email]");
        if (emailButton) {
            event.preventDefault();
            shareEmail(emailButton);
            return;
        }

        var openButton = target.closest("[data-share-open]");
        if (openButton) {
            event.preventDefault();
            openShare(openButton);
            return;
        }

        // Nút "Sao chép" cạnh ô đường dẫn trong modal
        var modalCopy = target.closest("[data-share-modal-copy]");
        if (modalCopy) {
            event.preventDefault();

            if (currentShare) {
                copyText(currentShare.url).then(function (copied) {
                    if (copied) {
                        markCopied(modalCopy);
                        showMessage("success", "Đã sao chép liên kết sản phẩm.");
                    } else {
                        modalLinkInput.select();
                        showMessage("error", "Không thể sao chép tự động. Vui lòng nhấn Ctrl + C.");
                    }
                });
            }

            return;
        }

        if (target.closest("[data-share-close]")) {
            event.preventDefault();
            closeModal();
        }
    });

    document.addEventListener("keydown", function (event) {
        if (!modal || modal.hidden) {
            return;
        }

        if (event.key === "Escape") {
            closeModal();
        } else if (event.key === "Tab") {
            keepFocusInModal(event);
        }
    });

    if (modalLinkInput) {
        modalLinkInput.addEventListener("focus", function () {
            modalLinkInput.select();
        });
    }
})();