(function () {
    "use strict";
    var root = document.querySelector("[data-analytics]");
    if (!root) return;
    var tabs = root.querySelectorAll("[data-tab-target]");
    var panels = root.querySelectorAll("[data-tab-panel]");
    for (var i = 0; i < tabs.length; i++) {
        tabs[i].addEventListener("click", function () {
            var target = this.getAttribute("data-tab-target");
            for (var j = 0; j < tabs.length; j++) {
                var active = tabs[j] === this;
                tabs[j].classList.toggle("is-active", active);
                tabs[j].setAttribute("aria-selected", active ? "true" : "false");
            }
            for (var k = 0; k < panels.length; k++) {
                panels[k].hidden = panels[k].getAttribute("data-tab-panel") !== target;
            }
        });
    }
})();
