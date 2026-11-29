(function () {
    "use strict";

    var root = document.getElementById("notificationBell");
    if (!root) return;

    var badge = document.getElementById("notificationBadge");
    var list = document.getElementById("notificationItems");
    var token = document.querySelector("#notificationTokenForm input[name='__RequestVerificationToken']");
    var timer = null;

    function post(url, data) {
        var params = new URLSearchParams();
        params.append("__RequestVerificationToken", token ? token.value : "");
        Object.keys(data || {}).forEach(function (key) { params.append(key, data[key]); });
        return fetch(url, {
            method: "POST",
            credentials: "same-origin",
            headers: { "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8" },
            body: params.toString()
        }).then(function (response) { return response.json(); });
    }

    function renderItems(items) {
        while (list.firstChild) list.removeChild(list.firstChild);
        if (!items || !items.length) {
            var empty = document.createElement("div");
            empty.className = "list-group-item small text-muted";
            empty.textContent = "Bạn chưa có thông báo.";
            list.appendChild(empty);
            return;
        }
        items.forEach(function (item) {
            var row = document.createElement("div");
            row.className = "list-group-item" + (item.isRead ? "" : " list-group-item-light fw-semibold");
            var link = document.createElement("a");
            link.className = "d-block text-decoration-none text-reset";
            link.href = item.link && item.link.charAt(0) === "/" && item.link.indexOf("//") !== 0 ? item.link : "#";
            var title = document.createElement("span");
            title.className = "d-block";
            title.textContent = item.title || "Thông báo";
            var body = document.createElement("span");
            body.className = "d-block small text-muted text-truncate";
            body.textContent = item.body || "";
            var date = document.createElement("span");
            date.className = "d-block small text-muted";
            date.textContent = item.createdAt || "";
            link.appendChild(title);
            link.appendChild(body);
            link.appendChild(date);
            link.addEventListener("click", function (event) {
                if (!item.link || link.getAttribute("href") === "#") { event.preventDefault(); return; }
                event.preventDefault();
                post(root.getAttribute("data-mark-read-url"), { id: item.id }).finally(function () {
                    window.location.assign(link.href);
                });
            });
            row.appendChild(link);
            list.appendChild(row);
        });
    }

    function refresh() {
        if (document.visibilityState !== "visible") return;
        fetch(root.getAttribute("data-summary-url"), { credentials: "same-origin", cache: "no-store" })
            .then(function (response) { if (!response.ok) throw new Error("Request failed"); return response.json(); })
            .then(function (data) {
                var count = Number(data.unread) || 0;
                badge.textContent = count > 9 ? "9+" : String(count);
                badge.hidden = count === 0;
                renderItems(data.items);
            })
            .catch(function () { });
    }

    function startPolling() {
        if (timer) return;
        refresh();
        timer = window.setInterval(refresh, 60000);
    }

    function stopPolling() {
        if (!timer) return;
        window.clearInterval(timer);
        timer = null;
    }

    document.getElementById("notificationMarkAll").addEventListener("click", function () {
        post(root.getAttribute("data-mark-all-url"), {}).then(refresh).catch(function () { });
    });
    document.addEventListener("visibilitychange", function () {
        if (document.visibilityState === "visible") startPolling(); else stopPolling();
    });
    if (document.visibilityState === "visible") startPolling();
}());
