// Notification panel & helpers
(function () {
    let panelLoaded = false;

    const ICON_MAP = {
        1: { icon: "calendar", color: "text-brand-400" },
        2: { icon: "clock", color: "text-amber-400" },
        3: { icon: "x-circle", color: "text-red-400" },
        4: { icon: "calendar", color: "text-blue-400" },
        5: { icon: "phone-off", color: "text-slate-400" },
        10: { icon: "user-plus", color: "text-emerald-400" },
        11: { icon: "video", color: "text-emerald-400" },
        12: { icon: "mail", color: "text-brand-400" },
        13: { icon: "mail-x", color: "text-slate-400" },
        14: { icon: "user-check", color: "text-emerald-400" },
        15: { icon: "user-x", color: "text-red-400" },
        20: { icon: "mic-2", color: "text-violet-400" },
        21: { icon: "sparkles", color: "text-violet-400" },
        22: { icon: "check-square", color: "text-emerald-400" },
        30: { icon: "check-square", color: "text-brand-400" },
        31: { icon: "clock", color: "text-amber-400" },
        32: { icon: "alert-circle", color: "text-red-400" },
        33: { icon: "refresh-cw", color: "text-slate-400" },
        40: { icon: "notebook-pen", color: "text-blue-400" },
        50: { icon: "flag", color: "text-amber-400" },
        51: { icon: "alert-triangle", color: "text-red-400" },
    };

    function escHtml(str) {
        if (!str) return "";
        return String(str)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function timeAgo(date) {
        const diffSec = Math.floor((Date.now() - date.getTime()) / 1000);
        if (diffSec < 60) return "just now";
        const diffMin = Math.floor(diffSec / 60);
        if (diffMin < 60) return `${diffMin}m ago`;
        const diffHr = Math.floor(diffMin / 60);
        if (diffHr < 24) return `${diffHr}h ago`;
        const diffDay = Math.floor(diffHr / 24);
        if (diffDay < 7) return `${diffDay}d ago`;
        return date.toLocaleDateString('en-US', { month: "short", day: "numeric" });
    }

    function getCsrfToken() {
        return document.querySelector("#notif-wrapper input[name='__RequestVerificationToken']")?.value
            ?? document.querySelector("input[name='__RequestVerificationToken']")?.value
            ?? "";
    }

    function updateNotifBadge(count) {
        const badge = document.getElementById("notif-badge");
        if (!badge) return;
        if (count <= 0) {
            badge.classList.add("hidden");
            badge.textContent = "0";
            return;
        }
        badge.textContent = count > 99 ? "99+" : String(count);
        badge.classList.remove("hidden");
    }

    function decrementNotifBadge() {
        const badge = document.getElementById("notif-badge");
        if (!badge || badge.classList.contains("hidden")) return;
        const current = parseInt(badge.textContent, 10) || 0;
        updateNotifBadge(Math.max(0, current - 1));
    }

    function renderItem(n) {
        const { icon, color } = ICON_MAP[n.type] ?? { icon: "bell", color: "text-slate-400" };
        const unread = !n.isRead;
        const created = n.createdAt ? timeAgo(new Date(n.createdAt)) : "";

        return `
            <div class="notif-item flex items-start gap-3 px-4 py-3.5 cursor-pointer
                        ${unread ? "bg-brand-600/5" : ""}
                        hover:bg-surface-hover transition-colors
                        border-b border-surface-border last:border-0"
                 data-id="${escHtml(n.id)}"
                 data-url="${escHtml(n.actionUrl ?? "")}">
                <div class="w-7 h-7 rounded-lg bg-surface border border-surface-border
                            flex items-center justify-center shrink-0 mt-0.5">
                    <i data-lucide="${icon}" class="w-3.5 h-3.5 ${color}"></i>
                </div>
                <div class="flex-1 min-w-0">
                    <p class="text-xs font-semibold text-white leading-snug">${escHtml(n.title)}</p>
                    <p class="text-xs text-slate-500 mt-0.5 leading-relaxed">${escHtml(n.message)}</p>
                    <p class="text-[10px] text-slate-600 mt-1">${escHtml(created)}</p>
                </div>
                ${unread ? `<span class="notif-unread-dot w-1.5 h-1.5 rounded-full bg-brand-500 shrink-0 mt-2"></span>` : ""}
            </div>`;
    }

    function renderList(items) {
        const list = document.getElementById("notif-list");
        if (!list) return;
        const loading = document.getElementById("notif-loading");
        if (loading) loading.remove();

        if (!items?.length) {
            list.innerHTML = `
                <div class="flex flex-col items-center justify-center py-10 text-center px-4">
                    <i data-lucide="bell-off" class="w-8 h-8 text-slate-700 mb-2"></i>
                    <p class="text-slate-600 text-xs">No notifications yet</p>
                </div>`;
            if (window.lucide) lucide.createIcons();
            return;
        }

        list.innerHTML = items.map(renderItem).join("");
        if (window.lucide) lucide.createIcons();
    }

    async function loadNotifications() {
        try {
            const res = await fetch("/Notifications/Panel", {
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            if (!res.ok || res.redirected) {
                throw new Error(`HTTP ${res.status}`);
            }
            const data = await res.json();
            renderList(data);
            panelLoaded = true;
        } catch {
            const list = document.getElementById("notif-list");
            const loading = document.getElementById("notif-loading");
            if (loading) {
                loading.textContent = "Failed to load notifications.";
            } else if (list) {
                list.innerHTML = `<div class="py-8 text-center text-xs text-slate-500">Failed to load notifications.</div>`;
            }
        }
    }

    window.toggleNotifPanel = function () {
        const panel = document.getElementById("notif-panel");
        if (!panel) return;

        const isHidden = panel.classList.contains("hidden");
        panel.classList.toggle("hidden", !isHidden);

        if (isHidden && !panelLoaded) {
            loadNotifications();
        }
    };

    window.markAllRead = async function () {
        try {
            const res = await fetch("/Notifications/MarkAllAsRead", {
                method: "POST",
                headers: { "RequestVerificationToken": getCsrfToken() }
            });
            if (!res.ok) return;

            document.querySelectorAll("#notif-list .notif-item.bg-brand-600\\/5").forEach(el => {
                el.classList.remove("bg-brand-600/5");
                el.querySelector(".notif-unread-dot")?.remove();
            });
            updateNotifBadge(0);
        } catch (err) {
            console.warn("[Notifications] Failed to mark all as read:", err);
        }
    };

    window.prependNotifToPanel = function (n) {
        if (!panelLoaded) return;
        const list = document.getElementById("notif-list");
        if (!list) return;

        // Clear empty state if present
        if (!list.querySelector(".notif-item")) {
            list.innerHTML = "";
        }

        const wrapper = document.createElement("div");
        wrapper.innerHTML = renderItem(n);
        if (wrapper.firstElementChild) {
            list.prepend(wrapper.firstElementChild);
            if (window.lucide) lucide.createIcons();
        }
    };

    window.updateNotifBadge = updateNotifBadge;

    document.addEventListener("click", async (e) => {
        const wrapper = document.getElementById("notif-wrapper");
        if (wrapper && !wrapper.contains(e.target)) {
            document.getElementById("notif-panel")?.classList.add("hidden");
            return;
        }

        const item = e.target.closest("#notif-list .notif-item");
        if (!item) return;

        const id = item.dataset.id;
        const url = item.dataset.url;

        if (item.classList.contains("bg-brand-600/5") && id) {
            item.classList.remove("bg-brand-600/5");
            item.querySelector(".notif-unread-dot")?.remove();
            decrementNotifBadge();

            try {
                await fetch(`/Notifications/MarkAsRead/${encodeURIComponent(id)}`, {
                    method: "POST",
                    headers: { "RequestVerificationToken": getCsrfToken() }
                });
            } catch (err) {
                console.warn("[Notifications] Failed to mark as read:", err);
            }
        }

        if (url) {
            window.location.href = url;
        }
    });

    document.addEventListener("keydown", (e) => {
        if (e.key === "Escape") {
            document.getElementById("notif-panel")?.classList.add("hidden");
        }
    });
})();

// Delegated confirmation handler for POST forms with data-confirm-* attributes
(function () {
    document.addEventListener("submit", async function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) return;

        const title = form.dataset.confirmTitle;
        const text = form.dataset.confirmText;
        if (!title && !text) return;

        event.preventDefault();

        if (form.dataset.confirmSubmitting === "true") return;

        const confirmed = typeof window.MeetIQConfirm === "function"
            ? await window.MeetIQConfirm({
                title: title || "Are you sure?",
                text: text || "",
                icon: form.dataset.confirmIcon || "warning",
                confirmText: form.dataset.confirmOk || "Confirm",
                cancelText: form.dataset.confirmCancel || "Cancel",
                confirmColor: form.dataset.confirmColor || "#3366ff"
            })
            : window.confirm(text || title || "Are you sure?");

        if (!confirmed) return;

        form.dataset.confirmSubmitting = "true";
        HTMLFormElement.prototype.submit.call(form);
    });
})();
