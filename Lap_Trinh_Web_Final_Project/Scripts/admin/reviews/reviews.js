(function () {
    "use strict";

    var root = document.querySelector("[data-admin-reviews]");
    if (!root) return;

    var modal = root.querySelector("[data-reply-modal]");
    var replyText = modal.querySelector("#adminReplyText");
    var toast = root.querySelector("[data-admin-toast]");
    var tokenInput = root.querySelector('input[name="__RequestVerificationToken"]');
    var currentReviewId = 0;
    var currentReplyButton = null;
    var toastTimer = null;

    function notify(message, isError) {
        window.AdminToast.show(isError ? "error" : "success", message || "Đã có lỗi xảy ra.");
    }

    function closeModal() {
        modal.hidden = true;
        currentReviewId = 0;
        currentReplyButton = null;
    }

    function buildImageUrl(value) {
        var imageUrl = (value || "").trim();
        if (!imageUrl) return "";
        if (imageUrl.indexOf("~/") === 0) {
            imageUrl = imageUrl.substring(1);
        }
        if (imageUrl.indexOf("/") !== 0 &&
            imageUrl.indexOf("https://") !== 0 &&
            imageUrl.indexOf("http://") !== 0) {
            return "";
        }
        return imageUrl;
    }

    function renderReviewImages(rawUrls) {
        var container = modal.querySelector("[data-modal-images]");
        container.innerHTML = "";

        var urls = (rawUrls || "").split(";");
        var visibleCount = 0;
        for (var i = 0; i < urls.length; i++) {
            var imageUrl = buildImageUrl(urls[i]);
            if (!imageUrl) continue;

            var link = document.createElement("a");
            link.href = imageUrl;
            link.target = "_blank";
            link.rel = "noopener";

            var image = document.createElement("img");
            image.src = imageUrl;
            image.alt = "Ảnh khách hàng đính kèm đánh giá";
            image.loading = "lazy";
            link.appendChild(image);
            container.appendChild(link);
            visibleCount++;
        }

        container.hidden = visibleCount === 0;
    }

    function openModal(button) {
        currentReviewId = Number(button.dataset.reviewId || 0);
        currentReplyButton = button;
        modal.querySelector("[data-modal-customer]").textContent =
            button.dataset.customerName || "Khách hàng";
        modal.querySelector("[data-modal-comment]").textContent =
            button.dataset.comment || "Khách hàng không để lại nhận xét.";

        var rating = Number(button.dataset.rating || 0);
        var ratingText = "";
        for (var star = 1; star <= 5; star++) {
            if (star <= rating) ratingText += "★";
            else ratingText += "☆";
        }
        modal.querySelector("[data-modal-rating]").textContent = ratingText + "  " + rating + "/5";

        replyText.value = button.dataset.adminReply || "";
        modal.querySelector("[data-modal-error]").textContent = "";
        renderReviewImages(button.dataset.imageUrls || "");
        modal.hidden = false;
        replyText.focus();
    }

    function sendPost(url, values) {
        var body = new URLSearchParams();
        for (var key in values) {
            if (Object.prototype.hasOwnProperty.call(values, key)) {
                body.set(key, values[key]);
            }
        }
        if (tokenInput) body.set("__RequestVerificationToken", tokenInput.value);

        return fetch(url, {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                "X-Requested-With": "XMLHttpRequest"
            },
            credentials: "same-origin",
            body: body.toString()
        }).then(function (response) {
            return response.json().then(function (result) {
                if (!response.ok || !result.success) {
                    throw new Error(result.message || "Yêu cầu không thành công.");
                }
                return result;
            });
        });
    }

    root.addEventListener("click", function (event) {
        var openButton = event.target.closest("[data-open-reply]");
        if (openButton) {
            openModal(openButton);
            return;
        }

        var closeButton = event.target.closest("[data-close-modal]");
        if (closeButton) {
            closeModal();
            return;
        }

        var saveButton = event.target.closest("[data-save-reply]");
        if (saveButton) {
            var value = replyText.value.trim();
            if (!value || value.length > 500) {
                modal.querySelector("[data-modal-error]").textContent =
                    "Phản hồi cần có từ 1 đến 500 ký tự.";
                return;
            }

            saveButton.disabled = true;
            sendPost(root.dataset.replyUrl, {
                reviewId: String(currentReviewId),
                adminReply: value
            }).then(function (result) {
                var row = root.querySelector('[data-review-row="' + currentReviewId + '"]');
                var blockquote = row.querySelector("[data-admin-reply-block]");
                if (!blockquote) {
                    blockquote = document.createElement("blockquote");
                    blockquote.setAttribute("data-admin-reply-block", "");
                    row.querySelector(".ar-comment").appendChild(blockquote);
                }
                blockquote.textContent = "Phản hồi của Shop: " + value;
                currentReplyButton.dataset.adminReply = value;
                currentReplyButton.textContent = "Sửa phản hồi";
                closeModal();
                notify(result.message, false);
            }).catch(function (error) {
                modal.querySelector("[data-modal-error]").textContent = error.message;
            }).finally(function () {
                saveButton.disabled = false;
            });
            return;
        }

        var toggleButton = event.target.closest("[data-toggle-review]");
        if (toggleButton) {
            toggleButton.disabled = true;
            sendPost(root.dataset.toggleUrl, {
                reviewId: toggleButton.dataset.reviewId || "0"
            }).then(function (result) {
                var row = toggleButton.closest("[data-review-row]");
                row.dataset.reviewStatus = result.status;
                var badge = row.querySelector(".ar-status");
                var visible = result.status === "approved";
                badge.textContent = visible ? "Hiển thị" : "Đã ẩn";
                badge.classList.toggle("is-visible", visible);
                badge.classList.toggle("is-hidden", !visible);
                toggleButton.textContent = visible ? "Ẩn" : "Hiện";

                var activeFilter = root.querySelector(".ar-filters a.active");
                if (activeFilter && activeFilter.dataset.status !== "all" &&
                    activeFilter.dataset.status !== result.status) {
                    row.remove();
                }
                notify(result.message, false);
            }).catch(function (error) {
                notify(error.message, true);
            }).finally(function () {
                toggleButton.disabled = false;
            });
        }
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && !modal.hidden) {
            closeModal();
        }
    });
})();
