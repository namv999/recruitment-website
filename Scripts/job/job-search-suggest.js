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

        function renderSkeleton() {
            while (list.firstChild) list.removeChild(list.firstChild);
            for (var i = 0; i < 3; i++) {
                var skItem = document.createElement("div");
                skItem.className = "job-suggest-item job-suggest-skeleton";
                var left = document.createElement("div");
                left.className = "job-suggest-main";
                var skTitle = document.createElement("div");
                skTitle.className = "job-suggest-sk-line job-suggest-sk-title";
                var skMeta = document.createElement("div");
                skMeta.className = "job-suggest-sk-line job-suggest-sk-meta";
                left.appendChild(skTitle);
                left.appendChild(skMeta);
                var skSalary = document.createElement("div");
                skSalary.className = "job-suggest-sk-line job-suggest-sk-salary";
                skItem.appendChild(left);
                skItem.appendChild(skSalary);
                list.appendChild(skItem);
            }
            list.hidden = false;
            input.setAttribute("aria-expanded", "true");
        }

        function render(items, keyword) {
            while (list.firstChild) list.removeChild(list.firstChild);
            results = (items || []).slice(0, 5).filter(function (item) { return isLocalUrl(item.url); });
            activeIndex = -1;

            if (results.length === 0) {
                if (keyword && keyword.length >= 2) {
                    var empty = document.createElement("div");
                    empty.className = "job-suggest-empty";
                    empty.textContent = "Không có kết quả phù hợp";
                    list.appendChild(empty);
                    list.hidden = false;
                    input.setAttribute("aria-expanded", "true");
                } else {
                    list.hidden = true;
                    input.setAttribute("aria-expanded", "false");
                }
                return;
            }

            results.forEach(function (item, index) {
                var option = document.createElement("a");
                option.className = "job-suggest-item";
                option.id = list.id + "Option" + index;
                option.href = item.url;
                option.setAttribute("role", "option");
                option.setAttribute("aria-selected", "false");

                var main = document.createElement("div");
                main.className = "job-suggest-main";

                var title = document.createElement("span");
                title.className = "job-suggest-title";
                title.textContent = item.title || "Tin tuyển dụng";

                var meta = document.createElement("span");
                meta.className = "job-suggest-meta";
                meta.textContent = [item.company, item.city].filter(Boolean).join(" · ");

                main.appendChild(title);
                main.appendChild(meta);
                option.appendChild(main);

                if (item.salary) {
                    var salary = document.createElement("span");
                    salary.className = "job-suggest-salary";
                    salary.textContent = item.salary;
                    option.appendChild(salary);
                }

                option.addEventListener("mouseenter", function () { setActive(index); });
                list.appendChild(option);
            });

            list.hidden = false;
            input.setAttribute("aria-expanded", "true");
        }

        function fetchResults() {
            var keyword = input.value.trim();
            if (request) request.abort();
            request = null;
            if (keyword.length < 2 || keyword.length > 60) { render([], keyword); return; }

            renderSkeleton();
            request = new AbortController();
            var url = new URL(endpoint, window.location.origin);
            url.searchParams.set("q", keyword);
            fetch(url.toString(), { credentials: "same-origin", cache: "no-store", signal: request.signal })
                .then(function (response) { if (!response.ok) throw new Error("Suggestion request failed"); return response.json(); })
                .then(function (items) { render(items, keyword); })
                .catch(function (error) { if (error.name !== "AbortError") render([], keyword); });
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
