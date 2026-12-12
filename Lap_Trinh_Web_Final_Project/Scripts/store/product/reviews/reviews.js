(function () {
    "use strict";

    var root = document.querySelector("[data-review-section]");
    if (!root) return;

    var form = root.querySelector("[data-review-form]");
    var toast = root.querySelector("[data-review-toast]");
    var imageFilter = root.querySelector("[data-review-filter-images]");
    var lightbox = root.querySelector("[data-review-lightbox]");
    var selectedRating = 5;
    var selectedFiles = [];
    var toastTimer;

    function showToast(message, isError) {
        window.showFlash(isError ? "error" : "success", message || "Đã có lỗi xảy ra.");
    }

    function paintRating(rating) {
        selectedRating = rating;
        if (!form) return;
        var input = form.querySelector("[data-rating-input]");
        input.value = String(rating);
        var buttons = form.querySelectorAll("[data-rating]");
        for (var i = 0; i < buttons.length; i++) {
            buttons[i].classList.toggle("is-selected", Number(buttons[i].dataset.rating) <= rating);
        }
    }

    function renderPreviews() {
        if (!form) return;
        var preview = form.querySelector("[data-review-preview]");
        var oldPreviews = preview.querySelectorAll("[data-preview-url]");
        for (var oldIndex = 0; oldIndex < oldPreviews.length; oldIndex++) {
            URL.revokeObjectURL(oldPreviews[oldIndex].dataset.previewUrl);
        }
        preview.innerHTML = "";

        for (var i = 0; i < selectedFiles.length; i++) {
            var wrapper = document.createElement("div");
            wrapper.className = "pr-preview__item";
            wrapper.dataset.previewIndex = String(i);
            var image = document.createElement("img");
            var previewUrl = URL.createObjectURL(selectedFiles[i]);
            image.src = previewUrl;
            image.dataset.previewUrl = previewUrl;
            image.alt = "Ảnh xem trước";
            var removeButton = document.createElement("button");
            removeButton.type = "button";
            removeButton.className = "pr-preview__remove";
            removeButton.dataset.removePreview = "";
            removeButton.setAttribute("aria-label", "Bỏ ảnh đã chọn");
            removeButton.textContent = "×";
            wrapper.append(image, removeButton);
            preview.appendChild(wrapper);
        }
    }

    function appendReviewImages(container, imageUrls) {
        if (!imageUrls || imageUrls.length === 0) return;
        var imageRow = document.createElement("div");
        imageRow.className = "pr-review-images";
        for (var i = 0; i < imageUrls.length; i++) {
            var url = String(imageUrls[i] || "").trim();
            if (!url) continue;
            var button = document.createElement("button");
            button.type = "button";
            button.className = "pr-review-image";
            button.dataset.lightboxImage = url;
            button.setAttribute("aria-label", "Phóng to ảnh đánh giá");
            var image = document.createElement("img");
            image.src = url;
            image.alt = "Ảnh khách hàng gửi kèm đánh giá";
            image.loading = "lazy";
            button.appendChild(image);
            imageRow.appendChild(button);
        }
        if (imageRow.childElementCount > 0) container.appendChild(imageRow);
    }

    if (form) {
        var ratingButtons = form.querySelectorAll("[data-rating]");
        for (var ratingIndex = 0; ratingIndex < ratingButtons.length; ratingIndex++) {
            ratingButtons[ratingIndex].addEventListener("click", function () {
                paintRating(Number(this.dataset.rating));
            });
        }

        var fileInput = form.querySelector("[data-review-files]");
        fileInput.addEventListener("change", function () {
            var files = Array.prototype.slice.call(fileInput.files || []);
            var allowed = [".jpg", ".jpeg", ".png", ".webp"];
            var invalidFiles = 0;
            var tooManyFiles = false;
            for (var i = 0; i < files.length; i++) {
                var file = files[i];
                var extension = file.name.substring(file.name.lastIndexOf(".")).toLowerCase();
                var validType = allowed.indexOf(extension) >= 0;
                var validSize = file.size <= 5 * 1024 * 1024;
                if (!validType || !validSize) {
                    invalidFiles++;
                } else if (selectedFiles.length < 4) {
                    selectedFiles.push(file);
                } else {
                    tooManyFiles = true;
                }
            }
            if (invalidFiles > 0) {
                showToast("Có ảnh không hợp lệ. Chỉ nhận JPG, JPEG, PNG hoặc WEBP tối đa 5MB mỗi ảnh.", true);
            } else if (tooManyFiles) {
                showToast("Mỗi đánh giá chỉ được chọn tối đa 4 ảnh.", true);
            }
            renderPreviews();
            fileInput.value = "";
        });

        form.querySelector("[data-review-preview]").addEventListener("click", function (event) {
            var removeButton = event.target.closest("[data-remove-preview]");
            if (!removeButton) return;
            var wrapper = removeButton.closest("[data-preview-index]");
            selectedFiles.splice(Number(wrapper.dataset.previewIndex), 1);
            renderPreviews();
        });

        form.addEventListener("submit", function (event) {
            event.preventDefault();
            var commentInput = form.querySelector('textarea[name="comment"]');
            if (!commentInput || !commentInput.value.trim()) {
                showToast("Vui lòng nhập nhận xét trước khi gửi.", true);
                if (commentInput) commentInput.focus();
                return;
            }

            var submitButton = form.querySelector('button[type="submit"]');
            submitButton.disabled = true;
            var body = new FormData();
            var hiddenInputs = form.querySelectorAll('input[type="hidden"]');
            for (var inputIndex = 0; inputIndex < hiddenInputs.length; inputIndex++) {
                if (hiddenInputs[inputIndex].name) {
                    body.append(hiddenInputs[inputIndex].name, hiddenInputs[inputIndex].value);
                }
            }
            body.set("rating", String(selectedRating));
            body.set("comment", commentInput.value.trim());
            for (var selectedIndex = 0; selectedIndex < selectedFiles.length; selectedIndex++) {
                body.append("reviewImages", selectedFiles[selectedIndex], selectedFiles[selectedIndex].name);
            }

            fetch(root.dataset.submitUrl, {
                method: "POST",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                body: body,
                credentials: "same-origin"
            }).then(function (response) {
                return response.json().then(function (result) {
                    if (!response.ok || !result.success) {
                        throw new Error(result.message || "Không gửi được đánh giá.");
                    }
                    return result;
                });
            }).then(function (result) {
                var empty = root.querySelector("[data-review-empty]");
                if (empty) empty.remove();

                var item = document.createElement("article");
                item.className = "pr-item";
                item.dataset.reviewItem = "";
                item.dataset.ratingValue = String(result.rating);
                item.dataset.hasImages = result.imageUrls && result.imageUrls.length > 0 ? "true" : "false";

                var avatar = document.createElement("div");
                avatar.className = "pr-avatar";
                avatar.textContent = (result.customerName || "K").trim().charAt(0).toUpperCase();
                var content = document.createElement("div");
                content.className = "pr-item-body";
                var meta = document.createElement("div");
                meta.className = "pr-meta";
                var name = document.createElement("strong");
                name.textContent = result.customerName || "Khách hàng";
                var verified = document.createElement("span");
                verified.className = "pr-verified";
                verified.textContent = "✓ Đã mua hàng";
                var time = document.createElement("time");
                time.textContent = result.createdAt;
                meta.append(name, verified, time);
                var stars = document.createElement("div");
                stars.className = "pr-item-stars";
                stars.textContent = "★".repeat(result.rating) + "☆".repeat(5 - result.rating);
                var comment = document.createElement("p");
                comment.className = "pr-comment";
                comment.textContent = result.comment;
                content.append(meta, stars);
                if (result.variantName) {
                    var variant = document.createElement("div");
                    variant.className = "pr-variant";
                    variant.textContent = "Phân loại: " + result.variantName;
                    content.appendChild(variant);
                }
                content.appendChild(comment);
                appendReviewImages(content, result.imageUrls || []);
                item.append(avatar, content);
                root.querySelector("[data-review-list]").prepend(item);
                root.querySelector("[data-review-average]").textContent = Number(result.averageRating).toFixed(1).replace(".", ",");
                root.querySelector("[data-review-total]").textContent = result.totalReviews;
                root.querySelector("[data-review-count]").textContent = result.totalReviews + " đánh giá";
                if (imageFilter) imageFilter.textContent = "Có hình ảnh (" + result.imageReviewCount + ")";

                var counter = root.querySelector('[data-star-count="' + result.rating + '"]');
                counter.textContent = String(Number(counter.textContent) + 1);
                var rows = root.querySelectorAll(".pr-progress-row");
                for (var rowIndex = 0; rowIndex < rows.length; rowIndex++) {
                    var count = Number(rows[rowIndex].querySelector("small").textContent);
                    rows[rowIndex].querySelector(".pr-track i").style.width =
                        (result.totalReviews ? Math.round(count * 100 / result.totalReviews) : 0) + "%";
                }
                form.remove();
                showToast(result.message, false);
            }).catch(function (error) {
                showToast(error.message, true);
            }).finally(function () {
                if (submitButton.isConnected) submitButton.disabled = false;
            });
        });
    }

    var filterButtons = root.querySelectorAll("[data-review-filter]");
    for (var filterIndex = 0; filterIndex < filterButtons.length; filterIndex++) {
        filterButtons[filterIndex].addEventListener("click", function () {
            var selected = Number(this.dataset.reviewFilter);
            var allFilters = root.querySelectorAll("[data-review-filter], [data-review-filter-images]");
            for (var i = 0; i < allFilters.length; i++) allFilters[i].classList.toggle("is-active", allFilters[i] === this);
            var items = root.querySelectorAll("[data-review-item]");
            for (var itemIndex = 0; itemIndex < items.length; itemIndex++) {
                items[itemIndex].hidden = selected !== 0 && Number(items[itemIndex].dataset.ratingValue) !== selected;
            }
        });
    }

    if (imageFilter) {
        imageFilter.addEventListener("click", function () {
            var allFilters = root.querySelectorAll("[data-review-filter], [data-review-filter-images]");
            for (var i = 0; i < allFilters.length; i++) allFilters[i].classList.toggle("is-active", allFilters[i] === imageFilter);
            var items = root.querySelectorAll("[data-review-item]");
            for (var itemIndex = 0; itemIndex < items.length; itemIndex++) {
                items[itemIndex].hidden = items[itemIndex].dataset.hasImages !== "true";
            }
        });
    }

    root.addEventListener("click", function (event) {
        var imageButton = event.target.closest("[data-lightbox-image]");
        if (imageButton) {
            lightbox.querySelector("[data-lightbox-full]").src = imageButton.dataset.lightboxImage;
            lightbox.hidden = false;
            return;
        }
        if (event.target.closest("[data-lightbox-close]")) lightbox.hidden = true;
    });

    lightbox.addEventListener("click", function (event) {
        if (event.target === lightbox) lightbox.hidden = true;
    });
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && !lightbox.hidden) lightbox.hidden = true;
    });
})();
