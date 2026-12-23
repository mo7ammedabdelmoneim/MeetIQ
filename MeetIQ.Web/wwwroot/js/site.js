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
        disableFormSubmitButtons(form);
        saveFormDraft(form);
        HTMLFormElement.prototype.submit.call(form);
    });

    function disableFormSubmitButtons(form) {
        form.querySelectorAll('button[type="submit"], input[type="submit"]').forEach(btn => {
            btn.disabled = true;
            btn.classList.add('opacity-50', 'pointer-events-none');
        });
    }

    const DRAFT_KEY = 'meetiq_form_draft';

    function isExcludedDraftPath(path) {
        const p = (path || '').toLowerCase();
        return p.startsWith('/auth') || p.startsWith('/profile/changepassword');
    }

    function shouldSkipDraft(form) {
        if (isExcludedDraftPath(window.location.pathname)) return true;
        if (!form) return false;
        try {
            const action = form.getAttribute('action') || window.location.pathname;
            const actionPath = new URL(action, window.location.origin).pathname;
            return isExcludedDraftPath(actionPath);
        } catch {
            return true;
        }
    }

    function isBlockedInput(el) {
        if (!el || !el.name || el.name === '__RequestVerificationToken') return true;
        if (/password/i.test(el.name)) return true;
        const type = (el.type || '').toLowerCase();
        return type === 'password' || type === 'file' || type === 'hidden';
    }

    function saveFormDraft(form) {
        if (!form || !/^post$/i.test(form.method || '')) return;
        if (shouldSkipDraft(form)) return;
        try {
            const entries = [];
            form.querySelectorAll('input, textarea, select').forEach(el => {
                if (isBlockedInput(el)) return;
                const type = (el.type || '').toLowerCase();

                if (type === 'checkbox' || type === 'radio') {
                    entries.push({ name: el.name, type, value: el.value, checked: el.checked });
                } else if (el.tagName === 'SELECT' && el.multiple) {
                    const selected = Array.from(el.selectedOptions).map(o => o.value);
                    entries.push({ name: el.name, type: 'select-multiple', values: selected });
                } else {
                    entries.push({ name: el.name, type, value: el.value });
                }
            });

            const rteEditor = form.querySelector('#rte-editor');
            const quillEditor = form.querySelector('#quill-editor .ql-editor');
            sessionStorage.setItem(DRAFT_KEY, JSON.stringify({
                path: window.location.pathname,
                entries,
                rteHtml: rteEditor ? rteEditor.innerHTML : null,
                quillHtml: quillEditor ? quillEditor.innerHTML : null,
                ts: Date.now()
            }));
        } catch { }
    }

    function restoreFormDraft() {
        let raw = null;
        try {
            raw = sessionStorage.getItem(DRAFT_KEY);
            sessionStorage.removeItem(DRAFT_KEY);
        } catch {
            return;
        }

        if (!window.__meetiqRestoreForm || !raw || shouldSkipDraft(null)) {
            return;
        }

        try {
            const draft = JSON.parse(raw);
            if (!draft || draft.path !== window.location.pathname || !Array.isArray(draft.entries) || Date.now() - (draft.ts || 0) > 5 * 60 * 1000) {
                return;
            }

            const forms = Array.from(document.querySelectorAll('form[method="post" i]'));
            const form = forms.find(f => f.querySelector('input[name="__RequestVerificationToken"]') && !shouldSkipDraft(f))
                || forms.find(f => !shouldSkipDraft(f));
            if (!form || shouldSkipDraft(form)) return;

            for (const item of draft.entries) {
                if (!item.name || item.name === '__RequestVerificationToken') continue;
                const itemType = (item.type || '').toLowerCase();
                if (itemType === 'password' || itemType === 'file' || itemType === 'hidden') continue;

                if (itemType === 'checkbox' || itemType === 'radio') {
                    form.querySelectorAll(`[name="${CSS.escape(item.name)}"]:not([type="hidden"]):not([type="password"]):not([type="file"])`).forEach(el => {
                        if (el.value === item.value) {
                            el.checked = Boolean(item.checked);
                        }
                    });
                } else if (itemType === 'select-multiple') {
                    const el = form.querySelector(`select[name="${CSS.escape(item.name)}"]`);
                    if (el) {
                        Array.from(el.options).forEach(opt => {
                            opt.selected = Array.isArray(item.values) && item.values.includes(opt.value);
                        });
                        el.dispatchEvent(new Event('change', { bubbles: true }));
                    }
                } else {
                    const el = form.querySelector(`[name="${CSS.escape(item.name)}"]:not([type="hidden"]):not([type="password"]):not([type="file"])`);
                    if (el) {
                        el.value = item.value ?? '';
                        el.dispatchEvent(new Event('input', { bubbles: true }));
                        el.dispatchEvent(new Event('change', { bubbles: true }));
                    }
                }
            }

            if (typeof draft.rteHtml === 'string') {
                const rteEditor = form.querySelector('#rte-editor');
                if (rteEditor) {
                    rteEditor.innerHTML = draft.rteHtml;
                    rteEditor.dispatchEvent(new Event('input', { bubbles: true }));
                }
            }

            if (typeof draft.quillHtml === 'string') {
                document.addEventListener('DOMContentLoaded', () => {
                    const quillEditor = form.querySelector('#quill-editor .ql-editor');
                    if (quillEditor) {
                        quillEditor.innerHTML = draft.quillHtml;
                    }
                }, { once: true });
            }
        } catch { }
    }

    document.addEventListener('submit', function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) return;
        if (event.defaultPrevented) return;
        if (/^post$/i.test(form.method || '')) {
            saveFormDraft(form);
            if (form.dataset.disableOnSubmit === 'true') {
                disableFormSubmitButtons(form);
            }
        }
    });

    restoreFormDraft();
})();

// Central HTML5 constraint-validation handler: replaces native browser bubbles with MeetIQToast
(function () {
    'use strict';

    const INVALID_CLASS = 'meetiq-invalid-field';
    const activeInvalidForms = new WeakSet();

    function ensureInvalidStyles() {
        if (document.getElementById('meetiq-invalid-styles')) return;
        const style = document.createElement('style');
        style.id = 'meetiq-invalid-styles';
        style.textContent = `
            .${INVALID_CLASS} {
                border-color: #ef4444 !important;
                box-shadow: 0 0 0 3px rgba(239, 68, 68, 0.15) !important;
            }
        `;
        document.head.appendChild(style);
    }

    function cleanLabelText(text) {
        if (!text) return '';
        return text
            .replace(/\*/g, '')
            .replace(/\brequired\b/gi, '')
            .replace(/\s+/g, ' ')
            .trim();
    }

    function humanizeName(name) {
        if (!name) return '';
        const cleaned = name.replace(/^[a-z0-9_]+\./i, '');
        const spaced = cleaned
            .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
            .replace(/[_-]+/g, ' ')
            .trim();
        if (!spaced) return '';
        return spaced.charAt(0).toUpperCase() + spaced.slice(1).toLowerCase();
    }

    function getFieldLabel(el) {
        if (!el) return 'This field';

        const explicit = el.dataset?.label || el.getAttribute('aria-label');
        if (explicit && explicit.trim()) return cleanLabelText(explicit);

        if (el.id) {
            const forLabel = document.querySelector(`label[for="${CSS.escape(el.id)}"]`);
            if (forLabel) {
                const txt = cleanLabelText(forLabel.textContent);
                if (txt) return txt;
            }
        }

        const wrappingLabel = el.closest('label');
        if (wrappingLabel) {
            const clone = wrappingLabel.cloneNode(true);
            clone.querySelectorAll('input, select, textarea, span.val-msg, .manual-error').forEach(n => n.remove());
            const txt = cleanLabelText(clone.textContent);
            if (txt) return txt;
        }

        const container = el.closest('.space-y-1\\.5, .mb-6, .mb-5, .mb-4, div');
        if (container) {
            const siblingLabel = container.querySelector('label');
            if (siblingLabel) {
                const txt = cleanLabelText(siblingLabel.textContent);
                if (txt) return txt;
            }
        }

        if (el.name) {
            if (/^scheduledat$/i.test(el.name)) return 'Scheduled time';
            const humanized = humanizeName(el.name);
            if (humanized) return humanized;
        }

        if (el.placeholder) {
            const ph = el.placeholder.replace(/[…\.]+$/g, '').trim();
            if (ph) return ph;
        }

        return 'This field';
    }

    function formatConstraintValue(el, rawValue) {
        if (!rawValue) return '';
        const type = (el.type || '').toLowerCase();
        if (type === 'datetime-local') {
            const parsed = new Date(rawValue);
            if (!Number.isNaN(parsed.getTime())) {
                return parsed.toLocaleString('en-US', {
                    month: 'short',
                    day: 'numeric',
                    year: 'numeric',
                    hour: 'numeric',
                    minute: '2-digit'
                });
            }
        }
        return rawValue;
    }

    function isFutureDateConstraint(el) {
        const type = (el.type || '').toLowerCase();
        if (type !== 'datetime-local' && type !== 'date') return false;
        if (/scheduled/i.test(el.name || '') || /scheduled/i.test(el.id || '')) return true;
        if (!el.min) return false;
        const minTime = new Date(el.min).getTime();
        return !Number.isNaN(minTime) && Math.abs(minTime - Date.now()) < 24 * 60 * 60 * 1000;
    }

    function getValidationMessage(el) {
        const v = el.validity;
        const label = getFieldLabel(el);

        if (v.customError) {
            return el.dataset?.customError || `${label} is invalid.`;
        }

        if (v.valueMissing) {
            if (el.id === 'terms') return 'You must agree to the Privacy Policy.';
            if (el.tagName === 'SELECT' || el.type === 'checkbox' || el.type === 'radio') {
                return `Please select ${label}.`;
            }
            return `${label} is required.`;
        }

        if (v.typeMismatch) {
            const type = (el.type || '').toLowerCase();
            if (type === 'email') {
                return /email/i.test(label)
                    ? 'Please enter a valid email address.'
                    : `Please enter a valid email address for ${label}.`;
            }
            if (type === 'url') {
                return `Please enter a valid URL for ${label}.`;
            }
            return `Please enter a valid ${label.toLowerCase()}.`;
        }

        if (v.tooShort) {
            return `${label} must be at least ${el.minLength} characters.`;
        }

        if (v.tooLong) {
            return `${label} must be at most ${el.maxLength} characters.`;
        }

        if (v.rangeUnderflow) {
            if (isFutureDateConstraint(el)) {
                return `${label} must be in the future.`;
            }
            const formatted = formatConstraintValue(el, el.min);
            const type = (el.type || '').toLowerCase();
            if (type === 'datetime-local' || type === 'date' || type === 'time') {
                return `${label} must be on or after ${formatted}.`;
            }
            return `${label} must be at least ${formatted}.`;
        }

        if (v.rangeOverflow) {
            const formatted = formatConstraintValue(el, el.max);
            const type = (el.type || '').toLowerCase();
            if (type === 'datetime-local' || type === 'date' || type === 'time') {
                return `${label} must be on or before ${formatted}.`;
            }
            return `${label} must be at most ${formatted}.`;
        }

        if (v.stepMismatch) {
            return `Please enter a valid value for ${label}.`;
        }

        if (v.patternMismatch) {
            return el.dataset?.patternMessage || `${label} format is invalid.`;
        }

        if (v.badInput) {
            return `Please enter a valid ${label.toLowerCase()}.`;
        }

        return `${label} is invalid.`;
    }

    function isElementVisible(el) {
        if (!el) return false;
        if (el.type === 'hidden' || el.classList.contains('sr-only')) return false;
        const style = window.getComputedStyle(el);
        return style.display !== 'none' && style.visibility !== 'hidden' && el.getClientRects().length > 0;
    }

    function resolveVisualAndFocusTarget(el) {
        if (isElementVisible(el)) {
            return { visual: el, focus: el };
        }

        const form = el.form || el.closest('form');

        if (el.id === 'ContentInput' || el.closest('#content-wrapper')) {
            const wrapper = el.closest('#content-wrapper') || form?.querySelector('#content-wrapper');
            const editor = form?.querySelector('#quill-editor .ql-editor') || document.querySelector('#quill-editor .ql-editor');
            return { visual: wrapper || editor || el, focus: editor || wrapper || el };
        }

        const rteEditor = el.closest('form')?.querySelector('#rte-editor');
        if (rteEditor && el.type === 'hidden') {
            return { visual: rteEditor.parentElement || rteEditor, focus: rteEditor };
        }

        if (el.id) {
            const label = document.querySelector(`label[for="${CSS.escape(el.id)}"]`);
            if (label && isElementVisible(label)) {
                return { visual: label, focus: label };
            }
        }

        const visibleParent = el.closest('.relative, .bg-surface-card, div');
        return { visual: visibleParent || el, focus: visibleParent || el };
    }

    function markInvalidField(el) {
        ensureInvalidStyles();
        const { visual, focus } = resolveVisualAndFocusTarget(el);

        if (visual && visual.classList) {
            visual.classList.add(INVALID_CLASS);
            const clear = () => {
                visual.classList.remove(INVALID_CLASS);
                el.removeEventListener('input', clear);
                el.removeEventListener('change', clear);
            };
            el.addEventListener('input', clear);
            el.addEventListener('change', clear);
        }

        if (focus && typeof focus.focus === 'function') {
            try {
                focus.scrollIntoView({ behavior: 'smooth', block: 'center' });
            } catch { }
            if (!focus.hasAttribute('tabindex') && !/^(INPUT|SELECT|TEXTAREA|BUTTON|A)$/.test(focus.tagName) && !focus.isContentEditable) {
                focus.setAttribute('tabindex', '-1');
            }
            try {
                focus.focus({ preventScroll: true });
            } catch {
                try { focus.focus(); } catch { }
            }
        }
    }

    document.addEventListener('invalid', function (event) {
        const el = event.target;
        if (!(el instanceof HTMLElement)) return;

        // Suppress browser's native validation bubble
        event.preventDefault();

        const form = el.form || el.closest('form') || document;
        if (activeInvalidForms.has(form)) {
            return;
        }

        activeInvalidForms.add(form);
        setTimeout(() => activeInvalidForms.delete(form), 0);

        const message = getValidationMessage(el);
        if (window.MeetIQToast && typeof window.MeetIQToast.error === 'function') {
            window.MeetIQToast.error(message);
        }

        markInvalidField(el);
    }, true);
})();
