(function () {
    "use strict";

    var checkoutForm = document.getElementById("checkoutForm");
    var submitButton = document.getElementById("placeOrderButton");
    var paymentRadios = document.querySelectorAll(".checkout-payment-radio");
    var bankInfo = document.getElementById("bankTransferInfo");

    function updatePayment() {
        var selectedPayment = document.querySelector(".checkout-payment-radio:checked");
        if (bankInfo) bankInfo.hidden = !selectedPayment || selectedPayment.value !== "BANK_TRANSFER";
    }
    paymentRadios.forEach(function (radio) { radio.addEventListener("change", updatePayment); });
    updatePayment();

    if (checkoutForm) checkoutForm.addEventListener("submit", function () {
        if (!checkoutForm.checkValidity() || !submitButton) return;
        submitButton.disabled = true;
        var label = submitButton.querySelector("span");
        if (label) label.textContent = "Đang xử lý...";
    });

    var modal = document.getElementById("checkoutAddressModal");
    var list = document.getElementById("checkoutAddressList");
    var addAction = document.querySelector(".checkout-address-modal__add-action");
    var quickForm = document.getElementById("quickAddressForm");
    var footer = document.getElementById("checkoutAddressFooter");
    var toast = document.getElementById("checkoutAddressToast");
    var toastTimer;

    function closeModal() {
        if (!modal) return;
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        document.body.classList.remove("checkout-modal-open");
        showAddressList();
    }

    function openModal() {
        if (!modal) return;
        modal.classList.add("is-open");
        modal.setAttribute("aria-hidden", "false");
        document.body.classList.add("checkout-modal-open");
    }

    function showToast(text) {
        if (!toast) return;
        toast.textContent = text;
        toast.classList.add("is-visible");
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(function () { toast.classList.remove("is-visible"); }, 2600);
    }

    function showAddressList() {
        if (list) list.hidden = false;
        if (addAction) addAction.hidden = false;
        if (footer) footer.hidden = false;
        if (quickForm) quickForm.hidden = true;
    }

    function showQuickForm() {
        if (!quickForm) return;
        if (list) list.hidden = true;
        if (addAction) addAction.hidden = true;
        if (footer) footer.hidden = true;
        quickForm.hidden = false;
        var firstInput = quickForm.querySelector("input[name='ReceiverName']");
        if (firstInput) firstInput.focus();
    }

    document.querySelectorAll("[data-address-modal-open]").forEach(function (button) {
        button.addEventListener("click", openModal);
    });
    document.querySelectorAll("[data-address-modal-close]").forEach(function (button) {
        button.addEventListener("click", closeModal);
    });
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && modal && modal.classList.contains("is-open")) closeModal();
    });

    var showAddButton = document.getElementById("showQuickAddressForm");
    var cancelAddButton = document.getElementById("cancelQuickAddress");
    if (showAddButton) showAddButton.addEventListener("click", showQuickForm);
    if (cancelAddButton) cancelAddButton.addEventListener("click", showAddressList);

    function setField(id, value) {
        var field = document.getElementById(id);
        if (field) field.value = value || "";
    }

    function ensureAddressPreview() {
        var preview = document.getElementById("checkoutAddressPreview");
        if (preview) return preview;
        var empty = document.querySelector(".checkout-address-empty");
        var card = document.querySelector(".checkout-address-card");
        var heading = card && card.querySelector(".checkout-card-heading");
        preview = document.createElement("div");
        preview.className = "checkout-address-preview";
        preview.id = "checkoutAddressPreview";
        preview.innerHTML = '<div class="checkout-address-preview__person"><strong id="previewName"></strong><span class="checkout-address-preview__separator" aria-hidden="true">|</span><span id="previewPhone"></span><span class="checkout-address-badge" id="previewDefault" hidden>Mặc định</span></div><p id="previewAddress"></p>';
        if (empty) empty.parentNode.insertBefore(preview, empty);
        else if (heading) card.insertBefore(preview, heading);
        return preview;
    }

    function applySelectedAddress(choice, showNotice) {
        if (!choice) return false;
        var data = choice.dataset;
        setField("SelectedAddressId", choice.value);
        setField("ReceiverName", data.name);
        setField("ReceiverPhone", data.phone);
        setField("StreetAddress", data.street);
        setField("Province", data.province);
        setField("District", data.district);
        setField("Ward", data.ward);

        var preview = ensureAddressPreview();
        preview.hidden = false;
        document.getElementById("previewName").textContent = data.name || "";
        document.getElementById("previewPhone").textContent = data.phone || "";
        document.getElementById("previewAddress").textContent = [data.street, data.ward, data.district, data.province].filter(Boolean).join(", ");
        var badge = document.getElementById("previewDefault");
        if (badge) badge.hidden = data.default !== "true";
        var emptyNotice = document.querySelector(".checkout-address-empty");
        if (emptyNotice) emptyNotice.hidden = true;
        if (showNotice) showToast("Đã cập nhật địa chỉ nhận hàng");
        return true;
    }

    var applyAddressButton = document.getElementById("applyAddress");
    if (applyAddressButton) applyAddressButton.addEventListener("click", function () {
        var choice = document.querySelector("input[name='checkoutAddressChoice']:checked");
        if (!choice) {
            showToast("Vui lòng chọn một địa chỉ nhận hàng");
            return;
        }
        if (applySelectedAddress(choice, true)) closeModal();
    });

    function appendAddressChoice(address) {
        if (!list) return null;
        var emptyNotice = list.querySelector(".checkout-address-empty-modal");
        if (emptyNotice) emptyNotice.remove();
        var label = document.createElement("label");
        label.className = "checkout-address-choice";
        var radio = document.createElement("input");
        radio.type = "radio";
        radio.name = "checkoutAddressChoice";
        radio.value = address.addressId;
        radio.checked = true;
        radio.dataset.name = address.receiverName || "";
        radio.dataset.phone = address.phone || "";
        radio.dataset.street = address.streetAddress || "";
        radio.dataset.province = address.province || "";
        radio.dataset.district = address.district || "";
        radio.dataset.ward = address.ward || "";
        radio.dataset.default = address.isDefault ? "true" : "false";

        var copy = document.createElement("span");
        copy.className = "checkout-address-choice__copy";
        var person = document.createElement("span");
        person.className = "checkout-address-choice__person";
        var name = document.createElement("strong");
        name.textContent = address.receiverName || "";
        var divider = document.createElement("i");
        divider.setAttribute("aria-hidden", "true");
        divider.textContent = "|";
        var phone = document.createElement("span");
        phone.textContent = address.phone || "";
        person.appendChild(name);
        person.appendChild(divider);
        person.appendChild(phone);
        if (address.isDefault) {
            var badge = document.createElement("em");
            badge.textContent = "Mặc định";
            person.appendChild(badge);
        }
        var fullAddress = document.createElement("small");
        fullAddress.textContent = address.fullAddress || "";
        copy.appendChild(person);
        copy.appendChild(fullAddress);
        label.appendChild(radio);
        label.appendChild(copy);
        list.insertBefore(label, list.firstChild);
        return radio;
    }

    if (quickForm) quickForm.addEventListener("submit", function (event) {
        event.preventDefault();
        if (!quickForm.reportValidity()) return;
        var saveButton = document.getElementById("saveQuickAddress");
        var token = quickForm.querySelector("input[name='__RequestVerificationToken']");
        var payload = new URLSearchParams();
        new FormData(quickForm).forEach(function (value, key) { payload.append(key, value); });
        if (saveButton) { saveButton.disabled = true; saveButton.textContent = "Đang lưu..."; }
        fetch(quickForm.getAttribute("data-url"), {
            method: "POST",
            credentials: "same-origin",
            headers: { "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8", "X-Requested-With": "XMLHttpRequest" },
            body: payload.toString()
        }).then(function (response) {
            return response.json().then(function (result) {
                if (!response.ok) throw new Error(result.message || "Không thể lưu địa chỉ.");
                return result;
            });
        }).then(function (result) {
            if (!result.success) throw new Error(result.message || "Không thể lưu địa chỉ.");
            var radio = appendAddressChoice(result.address);
            if (radio) radio.checked = true;
            quickForm.reset();
            showAddressList();
            showToast(result.message || "Đã thêm địa chỉ nhận hàng");
        }).catch(function (error) {
            showToast(error.message || "Không thể lưu địa chỉ. Vui lòng thử lại.");
        }).finally(function () {
            if (saveButton) { saveButton.disabled = false; saveButton.textContent = "Lưu địa chỉ"; }
        });
    });
})();
