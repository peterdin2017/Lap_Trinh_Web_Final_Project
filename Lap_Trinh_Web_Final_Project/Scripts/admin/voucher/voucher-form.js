(function () {
    var code = document.getElementById("Code");
    var type = document.getElementById("discountType");
    var maxDiscount = document.getElementById("maxDiscountField");
    if (code) code.addEventListener("input", function () { code.value = code.value.toUpperCase(); });
    function updateMaxDiscount() {
        if (maxDiscount) maxDiscount.style.display = type && type.value === "PERCENT" ? "grid" : "none";
    }
    if (type) type.addEventListener("change", updateMaxDiscount);
    updateMaxDiscount();
})();
