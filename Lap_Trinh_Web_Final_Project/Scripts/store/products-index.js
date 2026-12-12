(function () {
    "use strict";

    var page = document.querySelector("[data-products-index]");
    if (!page) {
        return;
    }

    var filterForm = page.querySelector("[data-products-filter]");
    var grid = page.querySelector("[data-product-grid]");
    var loading = page.querySelector("[data-products-loading]");
    if (!filterForm || !grid || !loading) {
        return;
    }

    var indexUrl = page.getAttribute("data-index-url");
    var keywordInput = filterForm.querySelector('[name="keyword"]');
    var debounceTimer = null;
    var activeRequest = null;
    var requestId = 0;

    function removeEmptyParameters(parameters) {
        var keys = [];
        parameters.forEach(function (value, key) {
            if (!value || key === "page") {
                keys.push(key);
            }
        });
        for (var i = 0; i < keys.length; i++) {
            parameters.delete(keys[i]);
        }
    }

    function createUrl(parameters) {
        var query = parameters.toString();
        if (query.length > 0) {
            return indexUrl + "?" + query;
        }
        return indexUrl;
    }

    function setLoading(isLoading) {
        page.classList.toggle("is-loading", isLoading);
        grid.setAttribute("aria-busy", isLoading ? "true" : "false");
        loading.hidden = !isLoading;
    }

    function syncFilters(url) {
        var parameters = new URL(url, window.location.origin).searchParams;
        var categoryId = parameters.get("categoryId") || "";
        var brand = parameters.get("brand") || "";
        var keyword = parameters.get("keyword") || "";
        var minPrice = parameters.get("minPrice") || "";
        var maxPrice = parameters.get("maxPrice") || "";
        var onlyDiscount = parameters.get("onlyDiscount") === "true";
        var sort = parameters.get("sort") || "featured";

        var categoryInput = filterForm.querySelector('[name="categoryId"]');
        var sortInput = filterForm.querySelector('[name="sort"]');
        if (categoryInput) categoryInput.value = categoryId;
        if (sortInput) sortInput.value = sort;
        if (keywordInput) keywordInput.value = keyword;
        var headerSearchInput = document.querySelector(".store-search input[name='keyword']");
        if (headerSearchInput) {
            headerSearchInput.value = keyword;
            var headerClearButton = document.querySelector("[data-search-clear]");
            if (headerClearButton) {
                headerClearButton.hidden = keyword.length === 0;
            }
        }
        filterForm.querySelector('[name="minPrice"]').value = minPrice;
        filterForm.querySelector('[name="maxPrice"]').value = maxPrice;
        filterForm.querySelector('[name="onlyDiscount"]').checked = onlyDiscount;

        var brands = filterForm.querySelectorAll('input[name="brand"]');
        for (var i = 0; i < brands.length; i++) {
            brands[i].checked = brands[i].value === brand;
        }

        var categoryLinks = filterForm.querySelectorAll("[data-products-category]");
        for (var categoryIndex = 0; categoryIndex < categoryLinks.length; categoryIndex++) {
            var linkCategoryId = categoryLinks[categoryIndex].getAttribute("data-category-id") || "";
            categoryLinks[categoryIndex].classList.toggle("is-selected", linkCategoryId === categoryId);
        }
    }

    function loadGrid(url, updateAddress) {
        requestId++;
        var thisRequestId = requestId;
        if (activeRequest) {
            activeRequest.abort();
            activeRequest = null;
        }

        var controller = window.AbortController ? new AbortController() : null;
        activeRequest = controller;
        var options = {
            method: "GET",
            credentials: "same-origin",
            headers: {
                "X-Requested-With": "XMLHttpRequest",
                "Accept": "text/html"
            }
        };
        if (controller) {
            options.signal = controller.signal;
        }

        setLoading(true);
        fetch(url, options)
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("Không thể tải danh sách sản phẩm.");
                }
                return response.text();
            })
            .then(function (html) {
                if (thisRequestId !== requestId) {
                    return;
                }
                grid.innerHTML = html;
                syncFilters(url);
                if (updateAddress) {
                    window.history.pushState({ products: true }, "", url);
                }
            })
            .catch(function (error) {
                if (error.name === "AbortError" || thisRequestId !== requestId) {
                    return;
                }
                window.location.href = url;
            })
            .then(function () {
                if (thisRequestId === requestId) {
                    setLoading(false);
                    activeRequest = null;
                }
            });
    }

    function applyFilterForm() {
        var parameters = new URLSearchParams(new FormData(filterForm));
        removeEmptyParameters(parameters);
        loadGrid(createUrl(parameters), true);
    }

    filterForm.addEventListener("submit", function (event) {
        event.preventDefault();
        applyFilterForm();
    });

    filterForm.addEventListener("change", function (event) {
        var target = event.target;
        if (target.matches('input[type="radio"], input[name="onlyDiscount"]')) {
            applyFilterForm();
        }
    });

    if (keywordInput) {
        keywordInput.addEventListener("input", function () {
            window.clearTimeout(debounceTimer);
            debounceTimer = window.setTimeout(applyFilterForm, 350);
        });
    }

    var quickPriceButtons = filterForm.querySelectorAll("[data-min][data-max]");
    for (var i = 0; i < quickPriceButtons.length; i++) {
        quickPriceButtons[i].addEventListener("click", function () {
            filterForm.querySelector('[name="minPrice"]').value = this.getAttribute("data-min");
            filterForm.querySelector('[name="maxPrice"]').value = this.getAttribute("data-max");
            applyFilterForm();
        });
    }

    page.addEventListener("click", function (event) {
        var categoryLink = event.target.closest("[data-products-category]");
        if (categoryLink) {
            event.preventDefault();
            var categoryParameters = new URLSearchParams(window.location.search);
            var categoryId = categoryLink.getAttribute("data-category-id");
            if (categoryId) {
                categoryParameters.set("categoryId", categoryId);
            } else {
                categoryParameters.delete("categoryId");
            }
            categoryParameters.delete("page");
            loadGrid(createUrl(categoryParameters), true);
            return;
        }

        var pageLink = event.target.closest("[data-products-page]");
        if (pageLink) {
            event.preventDefault();
            loadGrid(pageLink.href, true);
            return;
        }

        var clearLink = event.target.closest("[data-products-clear]");
        if (clearLink) {
            event.preventDefault();
            loadGrid(clearLink.href, true);
        }
    });

    grid.addEventListener("change", function (event) {
        if (event.target.matches("[data-products-sort]")) {
            var parameters = new URLSearchParams(window.location.search);
            parameters.set("sort", event.target.value);
            parameters.delete("page");
            loadGrid(createUrl(parameters), true);
        }
    });

    document.addEventListener("submit", function (event) {
        var headerForm = event.target.closest(".store-search");
        if (!headerForm) {
            return;
        }
        event.preventDefault();
        var searchDropdown = document.querySelector("[data-search-dropdown]");
        if (searchDropdown) searchDropdown.hidden = true;
        var searchInput = headerForm.querySelector("input[name='keyword']");
        if (searchInput) searchInput.setAttribute("aria-expanded", "false");
        var headerKeyword = headerForm.querySelector('[name="keyword"]');
        var parameters = new URLSearchParams();
        if (headerKeyword && headerKeyword.value.trim()) {
            parameters.set("keyword", headerKeyword.value.trim());
        }
        loadGrid(createUrl(parameters), true);
    });

    document.addEventListener("click", function (event) {
        var allResultsLink = event.target.closest("[data-live-search-all]");
        if (allResultsLink) {
            event.preventDefault();
            var searchDropdown = document.querySelector("[data-search-dropdown]");
            if (searchDropdown) searchDropdown.hidden = true;
            var searchInput = document.querySelector(".store-search input[name='keyword']");
            if (searchInput) searchInput.setAttribute("aria-expanded", "false");
            var parameters = new URLSearchParams();
            var headerSearch = document.querySelector(".store-search input[name='keyword']");
            if (headerSearch && headerSearch.value.trim()) {
                parameters.set("keyword", headerSearch.value.trim());
            }
            loadGrid(createUrl(parameters), true);
        }
    });

    window.addEventListener("popstate", function () {
        syncFilters(window.location.href);
        loadGrid(window.location.href, false);
    });
})();
