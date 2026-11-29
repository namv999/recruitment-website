(function () {
    "use strict";

    var hoverEnabled = window.matchMedia && window.matchMedia("(hover: hover)").matches;
    if (!hoverEnabled) return;

    var cache = Object.create(null);
    var popover = document.createElement("div");
    popover.className = "job-preview-popover";
    popover.hidden = true;
    popover.setAttribute("role", "status");
    document.body.appendChild(popover);
    var timer = null;
    var closeTimer = null;

    function safeLocal(value) {
        if (!value || value.charAt(0) !== "/" || value.indexOf("//") === 0 || value.indexOf("/\\") === 0) return null;
        try { return new URL(value, window.location.origin).origin === window.location.origin ? value : null; }
        catch (_) { return null; }
    }

    function addText(className, value, parent) {
        var element = document.createElement("div");
        element.className = className;
        element.textContent = value || "";
        parent.appendChild(element);
        return element;
    }

    function label(value, map) { return map[value] || value || ""; }

    function render(item, anchor) {
        while (popover.firstChild) popover.removeChild(popover.firstChild);

        var arrow = document.createElement("div");
        arrow.className = "job-preview-arrow";
        popover.appendChild(arrow);

        if (safeLocal(item.coverUrl)) {
            var image = document.createElement("img");
            image.className = "job-preview-image";
            image.src = item.coverUrl;
            image.alt = "Ảnh bìa tin tuyển dụng";
            image.onerror = function () { image.hidden = true; };
            popover.appendChild(image);
        }

        addText("job-preview-title", item.title, popover);
        addText("job-preview-company", [item.company, item.city].filter(Boolean).join(" · "), popover);

        var levels = { intern: "Thực tập sinh", fresher: "Fresher", junior: "Junior", middle: "Middle", senior: "Senior", lead: "Trưởng nhóm", manager: "Quản lý" };
        var workModes = { onsite: "Tại văn phòng", remote: "Làm từ xa", hybrid: "Linh hoạt" };
        var employmentTypes = { full_time: "Toàn thời gian", part_time: "Bán thời gian", internship: "Thực tập", contract: "Hợp đồng", freelance: "Freelance" };

        var chipsContainer = document.createElement("div");
        chipsContainer.className = "job-preview-chips";

        if (item.salary) {
            var salChip = document.createElement("span");
            salChip.className = "job-preview-chip job-preview-chip-salary";
            salChip.textContent = item.salary;
            chipsContainer.appendChild(salChip);
        }
        if (item.level && levels[item.level]) {
            var lvlChip = document.createElement("span");
            lvlChip.className = "job-preview-chip";
            lvlChip.textContent = levels[item.level];
            chipsContainer.appendChild(lvlChip);
        }
        if (item.employmentType && employmentTypes[item.employmentType]) {
            var empChip = document.createElement("span");
            empChip.className = "job-preview-chip";
            empChip.textContent = employmentTypes[item.employmentType];
            chipsContainer.appendChild(empChip);
        }
        if (item.workMode && workModes[item.workMode]) {
            var wmChip = document.createElement("span");
            wmChip.className = "job-preview-chip";
            wmChip.textContent = workModes[item.workMode];
            chipsContainer.appendChild(wmChip);
        }
        if (chipsContainer.childNodes.length > 0) {
            popover.appendChild(chipsContainer);
        }

        if (item.summary) {
            addText("job-preview-summary", item.summary, popover);
        }

        if (Array.isArray(item.skills) && item.skills.length) {
            var skills = document.createElement("div");
            skills.className = "job-preview-skills";
            skills.textContent = "Kỹ năng: " + item.skills.slice(0, 5).join(", ");
            popover.appendChild(skills);
        }

        if (item.expiresAt) {
            addText("job-preview-meta small text-muted", "Hạn nộp: " + item.expiresAt, popover);
        }

        if (item.url && isLocalUrl(item.url)) {
            var ctaBtn = document.createElement("a");
            ctaBtn.className = "btn btn-primary btn-sm w-100 job-preview-cta mt-2";
            ctaBtn.href = item.url;
            ctaBtn.textContent = "Xem chi tiết";
            popover.appendChild(ctaBtn);
        }

        var rect = anchor.getBoundingClientRect();
        popover.hidden = false;
        var left = Math.max(12, Math.min(rect.left, window.innerWidth - popover.offsetWidth - 12));
        var top = rect.bottom + 8;
        if (top + popover.offsetHeight > window.innerHeight - 12) {
            top = Math.max(12, rect.top - popover.offsetHeight - 8);
            popover.classList.add("job-preview-above");
        } else {
            popover.classList.remove("job-preview-above");
        }
        popover.style.left = left + "px";
        popover.style.top = top + "px";
    }

    function isLocalUrl(value) {
        if (!value || value.charAt(0) !== "/" || value.indexOf("//") === 0 || value.indexOf("/\\") === 0) return false;
        try { return new URL(value, window.location.origin).origin === window.location.origin; }
        catch (_) { return false; }
    }

    function load(url, id) {
        if (cache[id]) return cache[id];
        cache[id] = fetch(url, { credentials: "same-origin", cache: "no-store" })
            .then(function (response) {
                if (!response.ok) throw new Error("Preview request failed");
                return response.json();
            })
            .catch(function (error) { delete cache[id]; throw error; });
        return cache[id];
    }

    function hide() {
        if (timer) window.clearTimeout(timer);
        if (closeTimer) window.clearTimeout(closeTimer);
        timer = null;
        closeTimer = null;
        popover.hidden = true;
    }

    popover.addEventListener("mouseenter", function () {
        if (closeTimer) window.clearTimeout(closeTimer);
    });
    popover.addEventListener("mouseleave", function () {
        closeTimer = window.setTimeout(hide, 150);
    });

    document.querySelectorAll("[data-job-preview][data-job-preview-url]").forEach(function (anchor) {
        anchor.addEventListener("mouseenter", function () {
            if (closeTimer) window.clearTimeout(closeTimer);
            var id = anchor.getAttribute("data-job-preview");
            var url = anchor.getAttribute("data-job-preview-url");
            timer = window.setTimeout(function () {
                load(url, id).then(function (item) { render(item, anchor); }).catch(function () { hide(); });
            }, 350);
        });
        anchor.addEventListener("mouseleave", function () {
            if (timer) window.clearTimeout(timer);
            timer = null;
            closeTimer = window.setTimeout(hide, 120);
        });
        anchor.addEventListener("focus", function () {
            var id = anchor.getAttribute("data-job-preview");
            load(anchor.getAttribute("data-job-preview-url"), id)
                .then(function (item) { render(item, anchor); }).catch(function () { hide(); });
        });
        anchor.addEventListener("blur", hide);
    });
}());
