(function () {
    'use strict';
    var form = document.getElementById('productForm');
    if (!form) return;
    var maxGallery = 8, maxBytes = 5 * 1024 * 1024, seq = 0, gallery = [];
    var allowed = ['image/jpeg', 'image/png', 'image/webp'];
    var main = document.getElementById('MainImage'), preview = document.getElementById('mainPreview');
    var picker = document.getElementById('extraPicker'), extraInput = document.getElementById('ExtraImages');
    var list = document.getElementById('extraThumbs'), variantList = document.getElementById('variantList');
    var variantEmpty = document.getElementById('variantEmpty');
    var template = document.getElementById('variantTemplate');
    var priceInput = form.elements['Price'], stockInput = form.elements['StockQuantity'];

    function $(s, root) { return (root || document).querySelector(s); }
    function $$(s, root) { return Array.prototype.slice.call((root || document).querySelectorAll(s)); }
    function toast(type, msg) { if (window.AdminToast) window.AdminToast.show(type, msg); }
    function imageError(file) {
        if (allowed.indexOf(file.type) < 0) return 'Chỉ nhận JPG, PNG hoặc WEBP.';
        if (file.size > maxBytes) return 'Mỗi ảnh tối đa 5 MB.';
        return '';
    }

    main.addEventListener('change', function () {
        var file = main.files[0]; if (!file) return;
        var error = imageError(file); if (error) { main.value = ''; toast('error', error); return; }
        preview.innerHTML = '';
        var img = document.createElement('img'); img.alt = 'Ảnh đại diện xem trước'; img.src = URL.createObjectURL(file); preview.appendChild(img);
    });

    function syncGallery() {
        var dt = new DataTransfer(); gallery.forEach(function (f) { dt.items.add(f); }); extraInput.files = dt.files;
        $$('.pf-thumb-order', list).forEach(function (e, i) { e.textContent = i + 1; });
        var count = document.getElementById('extraCount'); if (count) count.textContent = gallery.length + '/' + maxGallery + ' ảnh';
    }

    function renderGallery() {
        $$('.pf-thumb', list).forEach(function (card) { var img = $('img', card); if (img && img.src.indexOf('blob:') === 0) URL.revokeObjectURL(img.src); card.remove(); });
        gallery.forEach(function (file, index) {
            var card = document.createElement('div'); card.className = 'pf-thumb'; card.dataset.index = index;
            card.innerHTML = '<div class="pf-thumb-img"><img alt="Ảnh phụ"><span class="pf-thumb-order"></span></div><div class="pf-thumb-tools"><button type="button" data-move="up" aria-label="Chuyển lên trước"><i class="bi bi-chevron-left"></i></button><button type="button" data-move="down" aria-label="Chuyển ra sau"><i class="bi bi-chevron-right"></i></button><button type="button" class="pf-del" data-remove aria-label="Xóa ảnh"><i class="bi bi-trash3"></i></button></div>';
            $('img', card).src = URL.createObjectURL(file); list.appendChild(card);
        });
        syncGallery();
    }

    document.getElementById('btnPickExtra').addEventListener('click', function () { picker.click(); });
    picker.addEventListener('change', function () {
        Array.prototype.slice.call(picker.files || []).forEach(function (file) {
            if (gallery.length >= maxGallery) { toast('warning', 'Tối đa 8 ảnh phụ.'); return; }
            var error = imageError(file); if (error) { toast('error', file.name + ': ' + error); return; }
            gallery.push(file);
        });
        picker.value = ''; renderGallery();
    });

    list.addEventListener('click', function (event) {
        var card = event.target.closest('.pf-thumb'); if (!card) return;
        var index = parseInt(card.dataset.index, 10);
        if (event.target.closest('[data-remove]')) gallery.splice(index, 1);
        else {
            var move = event.target.closest('[data-move]'); if (!move) return;
            var to = move.dataset.move === 'up' ? index - 1 : index + 1;
            if (to < 0 || to >= gallery.length) return;
            var item = gallery[index]; gallery[index] = gallery[to]; gallery[to] = item;
        }
        renderGallery();
    });

    function rows() { return $$('[data-variant-row]', variantList); }

    function isRowEmpty(row) {
        var n = ($('[data-vfield="name"]', row).value || '').trim();
        var p = ($('[data-vfield="price"]', row).value || '').trim();
        var s = ($('[data-vfield="stock"]', row).value || '').trim();
        var imgInp = $('[data-vfield="image"]', row);
        var f = imgInp && imgInp.files && imgInp.files[0];
        return !n && !p && (!s || s === '0') && !f;
    }

    function syncVariantSummary() {
        var allRows = rows();
        if (variantEmpty) {
            variantEmpty.style.display = allRows.length > 0 ? 'none' : '';
        }

        var filledRows = allRows.filter(function (r) { return !isRowEmpty(r); });
        if (filledRows.length > 0) {
            var totalStock = 0;
            var minPrice = null;
            filledRows.forEach(function (r) {
                var pVal = parseFloat($('[data-vfield="price"]', r).value);
                var sVal = parseInt($('[data-vfield="stock"]', r).value || '0', 10);
                if (!isNaN(sVal) && sVal > 0) totalStock += sVal;
                if (!isNaN(pVal) && pVal >= 0 && (minPrice === null || pVal < minPrice)) minPrice = pVal;
            });
            if (stockInput) {
                stockInput.value = String(totalStock);
                stockInput.readOnly = true;
            }
            if (priceInput && minPrice !== null) {
                priceInput.value = String(Math.round(minPrice));
                priceInput.readOnly = true;
            }
        } else {
            if (stockInput) stockInput.readOnly = false;
            if (priceInput) priceInput.readOnly = false;
        }
    }

    function checkDuplicates() {
        var names = Object.create(null), duplicate = false;
        rows().forEach(function (row) { row.classList.remove('pf-dup'); });
        rows().forEach(function (row) {
            var field = $('[data-vfield="name"]', row), value = field.value.trim().toLocaleLowerCase('vi-VN');
            if (!value) return;
            if (names[value]) { names[value].classList.add('pf-dup'); row.classList.add('pf-dup'); duplicate = true; } else names[value] = row;
        });
        var warning = document.getElementById('variantDuplicateWarning'); if (warning) warning.hidden = !duplicate;
        syncVariantSummary();
        return duplicate;
    }

    document.getElementById('btnAddVariant').addEventListener('click', function () {
        var wrap = document.createElement('div'), index = 'new_' + (++seq) + '_' + rows().length;
        wrap.innerHTML = template.innerHTML.replace(/__i__/g, String(index)); variantList.appendChild(wrap.firstElementChild);
        syncVariantSummary();
        var name = $('[data-vfield="name"]', variantList.lastElementChild); if (name) name.focus();
    });

    variantList.addEventListener('input', function () { checkDuplicates(); });
    variantList.addEventListener('change', function () { syncVariantSummary(); });
    variantList.addEventListener('click', function (event) {
        var button = event.target.closest('[data-remove-variant]'); if (!button) return;
        button.closest('[data-variant-row]').remove(); checkDuplicates();
    });

    form.querySelectorAll('[data-submit]').forEach(function (button) {
        button.addEventListener('click', function () { document.getElementById('submitAction').value = button.value; });
    });

    form.addEventListener('submit', function (event) {
        syncVariantSummary();
        var errors = [], name = form.elements['ProductName'].value.trim();
        var category = form.elements['CategoryId'].value, price = form.elements['Price'].value.trim();
        var stock = form.elements['StockQuantity'].value.trim(), weight = form.elements['WeightGram'].value.trim();
        var filledRows = rows().filter(function (r) { return !isRowEmpty(r); });

        if (!name) errors.push('Vui lòng nhập tên sản phẩm.');
        if (!category) errors.push('Vui lòng chọn danh mục.');
        if (filledRows.length === 0) {
            if (!/^\d+$/.test(price)) errors.push('Giá bán phải là số nguyên không âm.');
            if (stock === '' || !/^\d+$/.test(stock)) errors.push('Tồn kho phải là số nguyên không âm.');
        }
        if (weight !== '' && !/^\d+$/.test(weight)) errors.push('Khối lượng phải là số nguyên không âm.');
        if (checkDuplicates()) errors.push('Tên biến thể không được trùng nhau.');

        filledRows.forEach(function (row) {
            var n = $('[data-vfield="name"]', row).value.trim(), p = $('[data-vfield="price"]', row).value.trim();
            var s = $('[data-vfield="stock"]', row).value.trim(), f = $('[data-vfield="image"]', row).files[0];
            if (!n) errors.push('Mỗi biến thể cần có tên.');
            if (!/^\d+$/.test(p)) errors.push('Giá biến thể phải là số nguyên không âm.');
            if (s === '' || !/^\d+$/.test(s)) errors.push('Tồn kho biến thể phải là số nguyên không âm.');
            if (f) { var e = imageError(f); if (e) errors.push(e); }
        });

        if (main.files[0]) { var mainErr = imageError(main.files[0]); if (mainErr) errors.push(mainErr); }
        if (errors.length) { event.preventDefault(); toast('error', errors.slice(0, 5).join('\n')); return; }
        $$('.pf-actionbar button').forEach(function (b) { b.disabled = true; });
    });

    syncGallery();
    checkDuplicates();
})();
