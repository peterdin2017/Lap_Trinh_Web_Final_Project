(function () {
    "use strict";

    var root = document.querySelector("[data-live-search]");
    if (!root) {
        return;
    }

    var form = root.querySelector(".store-search");
    var input = form ? form.querySelector('[name="keyword"]') : null;
    var clearButton = root.querySelector("[data-search-clear]");
    var dropdown = root.querySelector("[data-search-dropdown]");
    if (!form || !input || !clearButton || !dropdown) {
        return;
    }

    var timer = null;
    var activeRequest = null;
    var requestId = 0;

    function setDropdownVisible(visible) {
        dropdown.hidden = !visible;
        input.setAttribute("aria-expanded", visible ? "true" : "false");
    }

    function createMessage(message) {
        var element = document.createElement("div");
        element.className = "store-search__message";
        element.textContent = message;
        return element;
    }

    function highlightText(container, text, keyword) {
        var source = text || "";
        var normalizedSource = source.toLocaleLowerCase("vi-VN");
        var normalizedKeyword = keyword.toLocaleLowerCase("vi-VN");
        var matchIndex = normalizedSource.indexOf(normalizedKeyword);
        if (matchIndex < 0) {
            container.textContent = source;
            return;
        }

        container.appendChild(document.createTextNode(source.substring(0, matchIndex)));
        var match = document.createElement("mark");
        match.textContent = source.substring(matchIndex, matchIndex + keyword.length);
        container.appendChild(match);
        container.appendChild(document.createTextNode(source.substring(matchIndex + keyword.length)));
    }

    function formatCurrency(value) {
        return Number(value || 0).toLocaleString("vi-VN") + " ₫";
    }

    function createProductRow(product, keyword) {
        var item = document.createElement("a");
        item.className = "store-search__item";
        item.setAttribute("role", "option");
        var template = root.getAttribute("data-details-template") || "";
        item.href = template.replace("__productId__", encodeURIComponent(product.productId));

        var imageBox = document.createElement("span");
        imageBox.className = "store-search__item-image";
        var image = document.createElement("img");
        image.src = product.imageUrl || "";
        image.alt = "";
        image.loading = "lazy";
        image.addEventListener("error", function () {
            imageBox.hidden = true;
        });
        imageBox.appendChild(image);

        var copy = document.createElement("span");
        copy.className = "store-search__item-copy";
        var name = document.createElement("span");
        name.className = "store-search__item-name";
        highlightText(name, product.productName, keyword);
        var brand = document.createElement("small");
        brand.className = "store-search__item-brand";
        brand.textContent = product.brand || "Thiết bị điện tử";
        copy.appendChild(name);
        copy.appendChild(brand);

        var price = document.createElement("span");
        price.className = "store-search__item-price";
        var priceText = document.createElement("strong");
        priceText.textContent = formatCurrency(product.price);
        price.appendChild(priceText);
        if (product.isDiscountActive && product.discountPercent > 0) {
            var discount = document.createElement("small");
            discount.className = "store-search__discount";
            discount.textContent = "-" + product.discountPercent + "%";
            price.appendChild(discount);
            var originalPrice = document.createElement("del");
            originalPrice.className = "store-search__original-price";
            originalPrice.textContent = formatCurrency(product.originalPrice);
            price.appendChild(originalPrice);
        }

        item.appendChild(imageBox);
        item.appendChild(copy);
        item.appendChild(price);
        return item;
    }

    function renderResults(products, keyword) {
        while (dropdown.firstChild) {
            dropdown.removeChild(dropdown.firstChild);
        }

        if (!products || products.length === 0) {
            dropdown.appendChild(createMessage("Không tìm thấy sản phẩm phù hợp với ‘" + keyword + "’."));
        } else {
            var resultList = document.createElement("div");
            resultList.className = "store-search__results";
            resultList.setAttribute("role", "group");
            for (var i = 0; i < products.length; i++) {
                resultList.appendChild(createProductRow(products[i], keyword));
            }
            dropdown.appendChild(resultList);
        }

        var allResults = document.createElement("a");
        allResults.className = "store-search__all";
        allResults.setAttribute("data-live-search-all", "true");
        allResults.textContent = "Xem tất cả kết quả cho ‘" + keyword + "’ →";
        var url = new URL(root.getAttribute("data-products-url"), window.location.origin);
        url.searchParams.set("keyword", keyword);
        allResults.href = url.pathname + url.search;
        dropdown.appendChild(allResults);
        setDropdownVisible(true);
    }

    function search(keyword) {
        requestId++;
        var thisRequestId = requestId;
        if (activeRequest) {
            activeRequest.abort();
            activeRequest = null;
        }

        if (keyword.length < 2) {
            setDropdownVisible(false);
            return;
        }

        dropdown.replaceChildren(createMessage("Đang tìm sản phẩm..."));
        setDropdownVisible(true);

        var controller = window.AbortController ? new AbortController() : null;
        activeRequest = controller;
        var endpoint = new URL(root.getAttribute("data-live-search-url"), window.location.origin);
        endpoint.searchParams.set("keyword", keyword);
        var options = {
            method: "GET",
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" }
        };
        if (controller) {
            options.signal = controller.signal;
        }

        fetch(endpoint.toString(), options)
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("Không thể tải gợi ý tìm kiếm.");
                }
                return response.json();
            })
            .then(function (products) {
                if (thisRequestId !== requestId) return;
                renderResults(products, keyword);
            })
            .catch(function (error) {
                if (error.name === "AbortError" || thisRequestId !== requestId) return;
                dropdown.replaceChildren(createMessage(error.message || "Không thể tải gợi ý tìm kiếm."));
                setDropdownVisible(true);
            });
    }

    input.addEventListener("input", function () {
        var keyword = input.value.trim();
        clearButton.hidden = keyword.length === 0;
        window.clearTimeout(timer);
        timer = window.setTimeout(function () {
            search(keyword);
        }, 300);
    });

    input.addEventListener("focus", function () {
        if (input.value.trim().length >= 2 && dropdown.childElementCount > 0) {
            setDropdownVisible(true);
        }
    });

    clearButton.addEventListener("click", function () {
        input.value = "";
        clearButton.hidden = true;
        search("");
        input.focus();
    });

    document.addEventListener("click", function (event) {
        if (!root.contains(event.target)) {
            setDropdownVisible(false);
        }
    });

    input.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            setDropdownVisible(false);
        }
    });

    clearButton.hidden = input.value.trim().length === 0;
})();
