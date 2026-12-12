(function () {
    "use strict";

    function findProductId(href) {
        if (!href) {
            return 0;
        }
        var match = href.match(/(?:Home|Products)\/Details\/(\d+)/i);
        if (!match) {
            match = href.match(/[?&]id=(\d+)/i);
        }
        if (!match) {
            return 0;
        }
        return parseInt(match[1], 10) || 0;
    }

    function sourcePage() {
        var path = (window.location.pathname || "").toLowerCase();
        var query = (window.location.search || "").toLowerCase();
        if (query.indexOf("q=") >= 0 || query.indexOf("search") >= 0) {
            return "Search";
        }
        if (path === "/" || path.indexOf("/home/index") === 0) {
            return "Home";
        }
        if (path.indexOf("/products") === 0 || path.indexOf("/home") === 0) {
            return "ProductList";
        }
        return "Storefront";
    }

    function send(productId) {
        var endpoint = window.productClickTrackingUrl;
        if (!endpoint || !productId) {
            return;
        }
        var payload = JSON.stringify({ productId: productId, sourcePage: sourcePage() });
        try {
            var sent = false;
            if (navigator.sendBeacon) {
                var blob = new Blob([payload], { type: "application/json" });
                sent = navigator.sendBeacon(endpoint, blob);
            }
            if (!sent && window.fetch) {
                window.fetch(endpoint, {
                    method: "POST",
                    credentials: "same-origin",
                    headers: { "Content-Type": "application/json" },
                    body: payload,
                    keepalive: true
                }).catch(function () { });
            }
        } catch (error) {
            // Analytics logging must not block navigation or checkout.
        }
    }

    document.addEventListener("click", function (event) {
        var target = event.target;
        if (!target || !target.closest) {
            return;
        }
        var link = target.closest(".store-home__product-card a[href], .product-card a[href]");
        if (!link) {
            return;
        }
        send(findProductId(link.getAttribute("href")));
    }, true);
})();
