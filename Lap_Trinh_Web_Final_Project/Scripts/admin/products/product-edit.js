(function () {
    'use strict';

    var form = document.getElementById('productEditForm');
    if (!form) return;

    var maxGallery = 8;
    var maxBytes = 5 * 1024 * 1024;
    var allowed = ['image/jpeg', 'image/png', 'image/webp'];
    var newGallery = [];

    var mainInput = document.getElementById('editMainImage');
    var mainPreview = document.getElementById('editMainPreview');
    var removeMainCheck = document.getElementById('RemoveMainImage');

    var existingThumbsWrap = document.getElementById('existingExtraThumbs');
    var extraPicker = document.getElementById('editExtraPicker');
    var extraFilesInput = document.getElementById('editExtraImages');
    var btnPickExtra = document.getElementById('btnEditPickExtra');
    var newThumbsWrap = document.getElementById('newExtraThumbs');
    var extraCountEl = document.getElementById('editExtraCount');

    var variantList = document.getElementById('editVariantList');
    var addVariantBtn = document.getElementById('addEditVariant');
    var variantTemplate = document.getElementById('editVariantTemplate');
    var variantEmpty = document.getElementById('editVariantEmpty');
    var dupWarning = document.getElementById('editVariantDuplicateWarning');

    var priceInput = form.elements['Price'];
    var stockInput = form.elements['StockQuantity'];
    var autoCalcHint = document.getElementById('editPriceStockHint');

    var nextVariantIdx = parseInt(variantList ? (variantList.getAttribute('data-next-index') || '0') : '0', 10) || 0;

    function $(s, root) { return (root || document).querySelector(s); }
    function $$(s, root) { return Array.prototype.slice.call((root || document).querySelectorAll(s)); }
    function toast(type, msg) { if (window.AdminToast) window.AdminToast.show(type, msg); }

    function imageError(file) {
        if (allowed.indexOf(file.type) < 0) return 'Chỉ nhận ảnh JPG, PNG hoặc WEBP.';
        if (file.size > maxBytes) return 'Mỗi ảnh tối đa 5 MB.';
        return '';
    }

    /* ---------- 1. Ảnh đại diện chính ---------- */
    if (mainInput && mainPreview) {
        mainInput.addEventListener('change', function () {
            var file = mainInput.files && mainInput.files[0];
            if (!file) return;

            var err = imageError(file);
            if (err) {
                mainInput.value = '';
                toast('error', err);
                return;
            }

            if (removeMainCheck) removeMainCheck.checked = false;

            if (mainPreview.dataset.previewUrl) {
                URL.revokeObjectURL(mainPreview.dataset.previewUrl);
            }

            var url = URL.createObjectURL(file);
            mainPreview.dataset.previewUrl = url;
            mainPreview.innerHTML = '';

            var image = document.createElement('img');
            image.src = url;
            image.alt = 'Ảnh mới xem trước';
            mainPreview.appendChild(image);
        });
    }

    if (removeMainCheck && mainPreview) {
        removeMainCheck.addEventListener('change', function () {
            if (removeMainCheck.checked && mainInput) {
                mainInput.value = '';
            }
            mainPreview.style.opacity = removeMainCheck.checked ? '0.35' : '1';
        });
    }

    /* ---------- 2. Ảnh phụ hiện có + Ảnh phụ tải mới ---------- */
    function getKeptExistingExtraCards() {
        if (!existingThumbsWrap) return [];
        return $$('[data-existing-extra]', existingThumbsWrap).filter(function (card) {
            var delInp = $('[data-extra-deleted]', card);
            return !delInp || delInp.value !== 'true';
        });
    }

    function refreshExtraOrdersAndCount() {
        var keptOld = getKeptExistingExtraCards();
        keptOld.forEach(function (card, idx) {
            var sortInp = $('[data-extra-sort]', card);
            if (sortInp) sortInp.value = String(idx);
            var badge = $('.pf-thumb-order', card);
            if (badge) badge.textContent = String(idx + 1);
        });

        if (newThumbsWrap) {
            $$('.pf-thumb-order', newThumbsWrap).forEach(function (badge, idx) {
                badge.textContent = String(keptOld.length + idx + 1);
            });
        }

        var total = keptOld.length + newGallery.length;
        if (extraCountEl) {
            extraCountEl.textContent = total + '/' + maxGallery + ' ảnh phụ';
        }
    }

    function syncNewExtraFiles() {
        if (!extraFilesInput) return;
        var dt = new DataTransfer();
        newGallery.forEach(function (f) { dt.items.add(f); });
        extraFilesInput.files = dt.files;
        refreshExtraOrdersAndCount();
    }

    function renderNewGallery() {
        if (!newThumbsWrap) return;
        $$('.pf-thumb', newThumbsWrap).forEach(function (card) {
            var img = $('img', card);
            if (img && img.src.indexOf('blob:') === 0) URL.revokeObjectURL(img.src);
            card.remove();
        });

        newGallery.forEach(function (file, index) {
            var card = document.createElement('div');
            card.className = 'pf-thumb';
            card.dataset.newIndex = String(index);
            card.innerHTML =
                '<div class="pf-thumb-img">' +
                    '<img alt="Ảnh phụ mới">' +
                    '<span class="pf-thumb-order"></span>' +
                '</div>' +
                '<div class="pf-thumb-tools">' +
                    '<button type="button" data-new-move="up" title="Chuyển lên trước"><i class="bi bi-chevron-left"></i></button>' +
                    '<button type="button" data-new-move="down" title="Chuyển ra sau"><i class="bi bi-chevron-right"></i></button>' +
                    '<button type="button" class="pf-del" data-new-remove title="Bỏ ảnh này"><i class="bi bi-trash3"></i></button>' +
                '</div>';
            $('img', card).src = URL.createObjectURL(file);
            newThumbsWrap.appendChild(card);
        });

        syncNewExtraFiles();
    }

    if (existingThumbsWrap) {
        existingThumbsWrap.addEventListener('click', function (e) {
            var card = e.target.closest('[data-existing-extra]');
            if (!card) return;

            if (e.target.closest('[data-extra-toggle-del]')) {
                var delInp = $('[data-extra-deleted]', card);
                var toggleBtn = e.target.closest('[data-extra-toggle-del]');
                if (!delInp) return;

                var willDelete = delInp.value !== 'true';
                if (!willDelete && (getKeptExistingExtraCards().length + newGallery.length) >= maxGallery) {
                    toast('warning', 'Đã đủ tối đa ' + maxGallery + ' ảnh phụ.');
                    return;
                }

                delInp.value = willDelete ? 'true' : 'false';
                card.classList.toggle('is-marked-delete', willDelete);
                if (toggleBtn) {
                    toggleBtn.innerHTML = willDelete
                        ? '<i class="bi bi-arrow-counterclockwise"></i>'
                        : '<i class="bi bi-trash3"></i>';
                    toggleBtn.title = willDelete ? 'Hoàn tác xóa ảnh' : 'Xóa ảnh phụ này';
                }
                refreshExtraOrdersAndCount();
                return;
            }

            var moveBtn = e.target.closest('[data-extra-move]');
            if (moveBtn) {
                var dir = moveBtn.getAttribute('data-extra-move');
                if (dir === 'up' && card.previousElementSibling) {
                    existingThumbsWrap.insertBefore(card, card.previousElementSibling);
                } else if (dir === 'down' && card.nextElementSibling) {
                    existingThumbsWrap.insertBefore(card.nextElementSibling, card);
                }
                refreshExtraOrdersAndCount();
            }
        });
    }

    if (btnPickExtra && extraPicker) {
        btnPickExtra.addEventListener('click', function () { extraPicker.click(); });
        extraPicker.addEventListener('change', function () {
            var currentCount = getKeptExistingExtraCards().length + newGallery.length;
            Array.prototype.slice.call(extraPicker.files || []).forEach(function (file) {
                if (currentCount >= maxGallery) {
                    toast('warning', 'Tối đa ' + maxGallery + ' ảnh phụ.');
                    return;
                }
                var err = imageError(file);
                if (err) {
                    toast('error', file.name + ': ' + err);
                    return;
                }
                newGallery.push(file);
                currentCount++;
            });
            extraPicker.value = '';
            renderNewGallery();
        });
    }

    if (newThumbsWrap) {
        newThumbsWrap.addEventListener('click', function (e) {
            var card = e.target.closest('.pf-thumb');
            if (!card) return;
            var idx = parseInt(card.dataset.newIndex, 10);
            if (e.target.closest('[data-new-remove]')) {
                newGallery.splice(idx, 1);
                renderNewGallery();
            } else {
                var move = e.target.closest('[data-new-move]');
                if (!move) return;
                var to = move.getAttribute('data-new-move') === 'up' ? idx - 1 : idx + 1;
                if (to < 0 || to >= newGallery.length) return;
                var tmp = newGallery[idx];
                newGallery[idx] = newGallery[to];
                newGallery[to] = tmp;
                renderNewGallery();
            }
        });
    }

    /* ---------- 3. Biến thể: kiểm tra trùng tên & đồng bộ giá / tồn kho ---------- */
    function getVariantRows() {
        if (!variantList) return [];
        return $$('[data-variant-row]', variantList);
    }

    function isVariantRowDeleted(row) {
        var delBox = $('[data-variant-deleted]', row);
        return Boolean(delBox && delBox.checked);
    }

    function isNewVariantRowBlank(row) {
        var idInp = $('input[name$=".VariantId"]', row);
        var hasExistingId = idInp && idInp.value && idInp.value !== '';
        if (hasExistingId) return false;

        var n = ($('[data-variant-name]', row).value || '').trim();
        var p = ($('[data-variant-price]', row).value || '').trim();
        var s = ($('[data-variant-stock]', row).value || '').trim();
        var fInp = $('[data-variant-image]', row);
        var f = fInp && fInp.files && fInp.files[0];
        return !n && !p && (!s || s === '0') && !f;
    }

    function evaluateVariants() {
        var allRows = getVariantRows();
        var visibleRows = allRows.filter(function (r) { return !isVariantRowDeleted(r); });

        if (variantEmpty) {
            variantEmpty.style.display = visibleRows.length > 0 ? 'none' : '';
        }

        var activeRows = visibleRows.filter(function (r) { return !isNewVariantRowBlank(r); });
        var seen = Object.create(null);
        var hasDup = false;

        allRows.forEach(function (r) { r.classList.remove('pf-dup'); });

        activeRows.forEach(function (row) {
            var nameField = $('[data-variant-name]', row);
            if (!nameField) return;
            var key = (nameField.value || '').trim().toLocaleLowerCase('vi-VN');
            if (!key) return;
            if (seen[key]) {
                seen[key].classList.add('pf-dup');
                row.classList.add('pf-dup');
                hasDup = true;
            } else {
                seen[key] = row;
            }
        });

        if (dupWarning) {
            dupWarning.hidden = !hasDup;
        }

        if (activeRows.length > 0) {
            var sumStock = 0;
            var minPrice = null;

            activeRows.forEach(function (row) {
                var pInp = $('[data-variant-price]', row);
                var sInp = $('[data-variant-stock]', row);
                var pVal = pInp ? parseFloat(pInp.value) : NaN;
                var sVal = sInp ? parseInt(sInp.value || '0', 10) : 0;

                if (!isNaN(sVal) && sVal > 0) sumStock += sVal;
                if (!isNaN(pVal) && pVal >= 0 && (minPrice === null || pVal < minPrice)) {
                    minPrice = pVal;
                }
            });

            if (stockInput) {
                stockInput.value = String(sumStock);
                stockInput.readOnly = true;
            }
            if (priceInput && minPrice !== null) {
                priceInput.value = String(Math.round(minPrice));
                priceInput.readOnly = true;
            }
            if (autoCalcHint) {
                autoCalcHint.hidden = false;
            }
        } else {
            if (stockInput) stockInput.readOnly = false;
            if (priceInput) priceInput.readOnly = false;
            if (autoCalcHint) autoCalcHint.hidden = true;
        }

        return hasDup;
    }

    if (addVariantBtn && variantList && variantTemplate) {
        addVariantBtn.addEventListener('click', function () {
            var key = 'new_' + (nextVariantIdx++);
            var html = variantTemplate.innerHTML.split('__index__').join(key);
            variantList.insertAdjacentHTML('beforeend', html);
            evaluateVariants();
            var lastRow = variantList.lastElementChild;
            var nameInp = lastRow ? $('[data-variant-name]', lastRow) : null;
            if (nameInp) nameInp.focus();
        });

        variantList.addEventListener('input', function () { evaluateVariants(); });
        variantList.addEventListener('change', function () { evaluateVariants(); });

        variantList.addEventListener('click', function (event) {
            var removeBtn = event.target.closest('[data-remove-variant]');
            if (!removeBtn) return;

            var row = removeBtn.closest('[data-variant-row]');
            if (!row) return;

            var idInp = $('input[name$=".VariantId"]', row);
            var isExisting = Boolean(idInp && idInp.value && idInp.value !== '');

            if (!isExisting) {
                row.remove();
            } else {
                var delBox = $('[data-variant-deleted]', row);
                var nowDeleted = !(delBox && delBox.checked);
                if (delBox) delBox.checked = nowDeleted;
                row.classList.toggle('is-marked-delete', nowDeleted);
                removeBtn.innerHTML = nowDeleted
                    ? '<i class="bi bi-arrow-counterclockwise"></i>'
                    : '<i class="bi bi-trash"></i>';
                removeBtn.title = nowDeleted ? 'Hoàn tác xóa biến thể' : 'Xóa biến thể';
            }

            evaluateVariants();
        });
    }

    form.addEventListener('submit', function (event) {
        var hasDup = evaluateVariants();
        var errors = [];

        var prodName = (form.elements['ProductName'].value || '').trim();
        var catVal = form.elements['CategoryId'].value;
        if (!prodName) errors.push('Vui lòng nhập tên sản phẩm.');
        if (!catVal) errors.push('Vui lòng chọn danh mục.');
        if (hasDup) errors.push('Tên biến thể không được trùng nhau trong cùng sản phẩm.');

        var activeRows = getVariantRows().filter(function (r) {
            return !isVariantRowDeleted(r) && !isNewVariantRowBlank(r);
        });

        activeRows.forEach(function (row) {
            var n = ($('[data-variant-name]', row).value || '').trim();
            var p = ($('[data-variant-price]', row).value || '').trim();
            var s = ($('[data-variant-stock]', row).value || '').trim();
            var imgInp = $('[data-variant-image]', row);
            var f = imgInp && imgInp.files && imgInp.files[0];

            if (!n) errors.push('Tên biến thể không được để trống.');
            if (p === '' || Number(p) < 0) errors.push('Giá biến thể phải từ 0 trở lên.');
            if (s === '' || !/^\d+$/.test(s)) errors.push('Tồn kho biến thể phải là số nguyên không âm.');
            if (f) {
                var err = imageError(f);
                if (err) errors.push(err);
            }
        });

        if (errors.length > 0) {
            event.preventDefault();
            toast('error', errors.slice(0, 4).join('\n'));
        }
    });

    refreshExtraOrdersAndCount();
    evaluateVariants();
})();
