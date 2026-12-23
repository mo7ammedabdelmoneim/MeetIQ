(function (window, document) {
    'use strict';

    const DEBOUNCE_MS = 300;
    const RETRY_MS = 350;

    const pendingRegionNames = new Set();
    const listeners = [];
    let debounceTimer = null;
    let retryTimer = null;
    let isFetching = false;
    let navigatingAway = false;

    function getAllRegions() {
        return Array.from(document.querySelectorAll('[data-live-region]'));
    }

    function parseTopics(el) {
        const raw = el.getAttribute('data-live-topics') || '';
        return raw
            .split(',')
            .map(t => t.trim())
            .filter(Boolean);
    }

    function isDialogOpen() {
        if (!window.Swal || typeof window.Swal.isVisible !== 'function' || !window.Swal.isVisible()) {
            return false;
        }
        const popup = typeof window.Swal.getPopup === 'function' ? window.Swal.getPopup() : null;
        return !(popup && popup.classList.contains('swal2-toast'));
    }

    function isUserTypingIn(region) {
        const active = document.activeElement;
        if (!active || !region.contains(active)) {
            return false;
        }
        const tag = active.tagName;
        return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || active.isContentEditable;
    }

    function resolveFallbackUrl(regions) {
        for (const region of regions) {
            const explicit = region.getAttribute('data-live-fallback');
            if (explicit) return explicit;
        }
        const containerFallback = document.querySelector('[data-live-fallback]')?.getAttribute('data-live-fallback');
        if (containerFallback) return containerFallback;

        const parts = window.location.pathname.split('/').filter(Boolean);
        return parts.length > 0 ? `/${parts[0]}` : '/';
    }

    function handleUnavailable(regions) {
        if (navigatingAway) return;
        navigatingAway = true;

        const fallbackUrl = resolveFallbackUrl(regions);
        if (window.MeetIQToast && typeof window.MeetIQToast.warning === 'function') {
            window.MeetIQToast.warning('This page is no longer available');
        }
        window.setTimeout(() => {
            window.location.assign(fallbackUrl);
        }, 800);
    }

    function notifyUpdated(updatedRegions) {
        if (updatedRegions.length === 0) return;

        if (window.lucide && typeof window.lucide.createIcons === 'function') {
            window.lucide.createIcons();
        }

        if (typeof window.onLiveUpdated === 'function') {
            try {
                window.onLiveUpdated(updatedRegions);
            } catch (err) {
                console.warn('[MeetIQLive] onLiveUpdated error:', err);
            }
        }

        for (const cb of listeners) {
            try {
                cb(updatedRegions);
            } catch (err) {
                console.warn('[MeetIQLive] listener error:', err);
            }
        }

        window.dispatchEvent(new CustomEvent('meetiq:live-updated', {
            detail: { regions: updatedRegions }
        }));
    }

    function scheduleRetry(regionNames) {
        regionNames.forEach(name => pendingRegionNames.add(name));
        if (retryTimer) return;

        retryTimer = window.setTimeout(() => {
            retryTimer = null;
            flushPending();
        }, RETRY_MS);
    }

    function attachBlurRetry(region) {
        const active = document.activeElement;
        if (!active || active.dataset.liveBlurBound === '1') return;

        active.dataset.liveBlurBound = '1';
        active.addEventListener('blur', () => {
            delete active.dataset.liveBlurBound;
            scheduleFlush(50);
        }, { once: true });
    }

    async function flushPending() {
        if (navigatingAway || pendingRegionNames.size === 0) return;

        if (isFetching) {
            scheduleRetry([]);
            return;
        }

        const requestedNames = Array.from(pendingRegionNames);
        const allRegions = getAllRegions();
        const targetRegions = allRegions.filter(el => requestedNames.includes(el.getAttribute('data-live-region')));

        if (targetRegions.length === 0) {
            pendingRegionNames.clear();
            return;
        }

        if (isDialogOpen()) {
            scheduleRetry(requestedNames);
            return;
        }

        const blockedByTyping = targetRegions.filter(isUserTypingIn);
        if (blockedByTyping.length === targetRegions.length) {
            blockedByTyping.forEach(attachBlurRetry);
            scheduleRetry(requestedNames);
            return;
        }

        pendingRegionNames.clear();
        isFetching = true;

        try {
            const response = await window.fetch(window.location.href, {
                method: 'GET',
                headers: {
                    'X-Requested-With': 'XMLHttpRequest',
                    'X-MeetIQ-Silent': '1'
                },
                credentials: 'same-origin'
            });

            if (response.status === 403 || response.status === 404) {
                handleUnavailable(targetRegions);
                return;
            }

            if (!response.ok) {
                return;
            }

            if (response.redirected && response.url) {
                const finalUrl = new URL(response.url, window.location.origin);
                if (finalUrl.pathname !== window.location.pathname &&
                    finalUrl.pathname.toLowerCase().includes('/auth/login')) {
                    navigatingAway = true;
                    window.location.assign(response.url);
                    return;
                }
            }

            const html = await response.text();
            const doc = new DOMParser().parseFromString(html, 'text/html');

            const incomingByName = new Map();
            for (const region of targetRegions) {
                const name = region.getAttribute('data-live-region');
                if (!name || incomingByName.has(name)) continue;
                const incoming = doc.querySelector(`[data-live-region="${CSS.escape(name)}"]`);
                if (incoming) {
                    incomingByName.set(name, incoming);
                }
            }

            if (incomingByName.size === 0) {
                handleUnavailable(targetRegions);
                return;
            }

            const updatedRegions = [];
            const deferredNames = [];

            for (const region of targetRegions) {
                const name = region.getAttribute('data-live-region');
                if (!name) continue;

                if (isDialogOpen() || isUserTypingIn(region)) {
                    if (isUserTypingIn(region)) {
                        attachBlurRetry(region);
                    }
                    deferredNames.push(name);
                    continue;
                }

                const incoming = incomingByName.get(name);
                if (incoming) {
                    if (region.innerHTML !== incoming.innerHTML) {
                        region.innerHTML = incoming.innerHTML;
                        updatedRegions.push(region);
                    }
                } else if (region.innerHTML.trim() !== '') {
                    region.innerHTML = '';
                    updatedRegions.push(region);
                }
            }

            notifyUpdated(updatedRegions);

            if (deferredNames.length > 0) {
                scheduleRetry(deferredNames);
            }
        } catch (err) {
            console.warn('[MeetIQLive] Refresh failed:', err);
        } finally {
            isFetching = false;
        }
    }

    function scheduleFlush(delay) {
        if (debounceTimer) {
            window.clearTimeout(debounceTimer);
        }
        debounceTimer = window.setTimeout(() => {
            debounceTimer = null;
            flushPending();
        }, typeof delay === 'number' ? delay : DEBOUNCE_MS);
    }

    function queueByTopic(topic) {
        if (!topic) return;

        let matched = false;
        for (const region of getAllRegions()) {
            const topics = parseTopics(region);
            if (topics.includes(topic)) {
                const name = region.getAttribute('data-live-region');
                if (name) {
                    pendingRegionNames.add(name);
                    matched = true;
                }
            }
        }

        if (matched) {
            scheduleFlush(DEBOUNCE_MS);
        }
    }

    function refreshAll() {
        let hasAny = false;
        for (const region of getAllRegions()) {
            const name = region.getAttribute('data-live-region');
            if (name) {
                pendingRegionNames.add(name);
                hasAny = true;
            }
        }
        if (hasAny) {
            scheduleFlush(50);
        }
    }

    function init() {
        const connection = window.meetiqSignalR;
        if (!connection || connection.__meetiqLiveBound) {
            return;
        }
        connection.__meetiqLiveBound = true;

        connection.on('LiveUpdate', (payload) => {
            if (!payload || !payload.topic) return;
            queueByTopic(payload.topic);
        });

        connection.onreconnected(() => {
            refreshAll();
        });
    }

    window.MeetIQLive = {
        onUpdated(callback) {
            if (typeof callback === 'function') {
                listeners.push(callback);
            }
        },
        refreshAll
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})(window, document);
