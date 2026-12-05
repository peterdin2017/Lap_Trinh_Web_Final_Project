(function () {
    var form = document.getElementById("checkoutForm");
    var button = document.getElementById("placeOrderButton");
    var radios = document.querySelectorAll(".checkout-payment-radio");
    var bankInfo = document.getElementById("bankTransferInfo");

    function updatePayment() {
        var selected = document.querySelector(".checkout-payment-radio:checked");
        if (bankInfo) bankInfo.hidden = !selected || selected.value !== "BANK_TRANSFER";
    }
    radios.forEach(function (radio) { radio.addEventListener("change", updatePayment); });
    updatePayment();

    if (form) form.addEventListener("submit", function () {
        if (!form.checkValidity()) return;
        if (button) {
            button.disabled = true;
            var label = button.querySelector("span");
            if (label) label.textContent = "Đang xử lý...";
        }
    });

    var modal = document.getElementById("checkoutAddressModal");
    function closeModal() {
        if (!modal) return;
        modal.classList.remove("is-open");
        modal.setAttribute("aria-hidden", "true");
        document.body.classList.remove("checkout-modal-open");
    }
    document.querySelectorAll("[data-address-modal-open]").forEach(function (element) {
        element.addEventListener("click", function () {
            if (!modal) return;
            modal.classList.add("is-open");
            modal.setAttribute("aria-hidden", "false");
            document.body.classList.add("checkout-modal-open");
        });
    });
    document.querySelectorAll("[data-address-modal-close]").forEach(function (element) { element.addEventListener("click", closeModal); });
    document.addEventListener("keydown", function (event) { if (event.key === "Escape") closeModal(); });

    var applyAddress = document.getElementById("applyAddress");
    if (!applyAddress) return;
    applyAddress.addEventListener("click", function () {
        var choice = document.querySelector("input[name='checkoutAddressChoice']:checked");
        if (!choice) return;
        document.getElementById("SelectedAddressId").value = choice.value;
        document.getElementById("ReceiverName").value = choice.dataset.name || "";
        document.getElementById("ReceiverPhone").value = choice.dataset.phone || "";
        document.getElementById("StreetAddress").value = choice.dataset.street || "";
        document.getElementById("Province").value = choice.dataset.province || "";
        document.getElementById("District").value = choice.dataset.district || "";
        document.getElementById("Ward").value = choice.dataset.ward || "";
        document.getElementById("previewName").textContent = choice.dataset.name || "";
        document.getElementById("previewPhone").textContent = choice.dataset.phone || "";
        document.getElementById("previewAddress").textContent = [choice.dataset.street, choice.dataset.ward, choice.dataset.district, choice.dataset.province].filter(Boolean).join(", ");
        var badge = document.getElementById("previewDefault");
        if (badge) badge.style.display = choice.dataset.default === "true" ? "" : "none";
        closeModal();
    });
})();
