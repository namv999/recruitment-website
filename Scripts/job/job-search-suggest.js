(function () {
    "use strict";

    function isLocalUrl(value) {
        if (!value || value.charAt(0) !== "/" || value.indexOf("//") === 0 || value.indexOf("/\\") === 0) return false;
        try { return new URL(value, window.location.origin).origin === window.location.origin; }
        catch (_) { return false; }
    }

    document.querySelectorAll("[data-job-suggest]").forEach(function (control, controlIndex) {
        var input = control.querySelector("input[name='Keyword']");
        var endpoint = control.getAttribute("data-suggest-url");
        if (!input || !endpoint) return;

        var list = document.createElement("div");
        list.className = "job-suggest-list";
        list.id = "jobSuggestList" + controlIndex;
        list.setAttribute("role", "listbox");
        list.hidden = true;
        control.appendChild(list);
        input.setAttribute("aria-controls", list.id);
        input.setAttribute("aria-expanded", "false");

        var timer = null;
        var request = null;
        var results = [];
        var activeIndex = -1;

        function close() {
            if (timer) window.clearTimeout(timer);
            timer = null;
            if (request) request.abort();
            request = null;
            list.hidden = true;
            input.setAttribute("aria-expanded", "false");
            input.removeAttribute("aria-activedescendant");
            activeIndex = -1;
        }

        function setActive(index) {
            var options = list.querySelectorAll("[role='option']");
            if (!options.length) return;
            activeIndex = (index + options.length) % options.length;
            options.forEach(function (option, optionIndex) {
                var selected = optionIndex === activeIndex;
                option.classList.toggle("is-active", selected);
                option.setAttribute("aria-selected", selected ? "true" : "false");
            });
            input.setAttribute("aria-activedescendant", options[activeIndex].id);
        }

        function render(items) {
            while (list.firstChild) list.removeChild(list.firstChild);
            results = (items || []).slice(0, 5).filter(function (item) { return isLocalUrl(item.url); });
            activeIndex = -1;
            results.forEach(function (item, index) {
                var option = document.createElement("a");
                option.className = "job-suggest-item";
                option.id = list.id + "Option" + index;
                option.href = item.url;
                option.setAttribute("role", "option");
                option.setAttribute("aria-selected", "false");

                var title = document.createElement("span");
                title.className = "job-suggest-title";
                title.textContent = item.title || "Tin tuyển dụng";
                var meta = document.createElement("span");
                meta.className = "job-suggest-meta";
                meta.textContent = [item.company, item.city, item.salary].filter(Boolean).join(" · ");
                option.appendChild(title);
                option.appendChild(meta);
                option.addEventListener("mouseenter", function () { setActive(index); });
                list.appendChild(option);
            });

            list.hidden = results.length === 0;
            input.setAttribute("aria-expanded", results.length ? "true" : "false");
        }

        function fetchResults() {
            var keyword = input.value.trim();
            if (request) request.abort();
            request = null;
            if (keyword.length < 2 || keyword.length > 60) { render([]); return; }

            request = new AbortController();
            var url = new URL(endpoint, window.location.origin);
            url.searchParams.set("q", keyword);
            fetch(url.toString(), { credentials: "same-origin", cache: "no-store", signal: request.signal })
                .then(function (response) { if (!response.ok) throw new Error("Suggestion request failed"); return response.json(); })
                .then(render)
                .catch(function (error) { if (error.name !== "AbortError") render([]); });
        }

        input.addEventListener("input", function () {
            if (timer) window.clearTimeout(timer);
            if (request) request.abort();
            timer = window.setTimeout(fetchResults, 300);
        });
        input.addEventListener("keydown", function (event) {
            if (event.key === "ArrowDown" && results.length) { event.preventDefault(); setActive(activeIndex + 1); }
            else if (event.key === "ArrowUp" && results.length) { event.preventDefault(); setActive(activeIndex < 0 ? results.length - 1 : activeIndex - 1); }
            else if (event.key === "Enter" && activeIndex >= 0 && results[activeIndex]) {
                event.preventDefault();
                window.location.assign(results[activeIndex].url);
            }
            else if (event.key === "Escape") close();
        });
        document.addEventListener("click", function (event) {
            if (!control.contains(event.target)) close();
        });
        input.addEventListener("blur", function () { window.setTimeout(function () {
            if (!control.contains(document.activeElement)) close();
        }, 0); });
    });
}());
