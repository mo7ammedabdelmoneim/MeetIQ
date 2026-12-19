(function (window, document) {
    'use strict';

    function formatLocalTime(isoUtc) {
        if (!isoUtc) return '';
        const date = new Date(isoUtc);
        if (Number.isNaN(date.getTime())) return '';
        return date.toLocaleString('en-US', {
            dateStyle: 'medium',
            timeStyle: 'short'
        });
    }

    function lockForm(form) {
        form.dataset.submitting = 'true';
        const buttons = form.querySelectorAll('button[type="submit"], input[type="submit"]');
        buttons.forEach(function (btn) {
            btn.disabled = true;
        });
    }

    document.addEventListener('submit', async function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.classList.contains('js-start-meeting-form')) {
            return;
        }

        if (form.dataset.submitting === 'true') {
            event.preventDefault();
            return;
        }

        const windowOpenUtc = form.dataset.windowOpenUtc;
        const scheduledUtc = form.dataset.scheduledUtc;
        const forceInput = form.querySelector('input[name="forceStartEarly"]');
        const windowOpenMs = windowOpenUtc ? Date.parse(windowOpenUtc) : NaN;

        if (!Number.isNaN(windowOpenMs) && Date.now() < windowOpenMs) {
            event.preventDefault();

            const localTime = formatLocalTime(scheduledUtc);
            const message = localTime
                ? `This meeting is scheduled for ${localTime}. Starting now will start the meeting early.`
                : 'Starting now will start this meeting early.';

            const confirmed = typeof window.MeetIQConfirm === 'function'
                ? await window.MeetIQConfirm({
                    title: 'Start meeting early?',
                    text: message,
                    icon: 'warning',
                    confirmText: 'Start Early',
                    cancelText: 'Cancel'
                })
                : window.confirm(message);

            if (!confirmed) {
                return;
            }

            if (forceInput) {
                forceInput.value = 'true';
            }
            lockForm(form);
            HTMLFormElement.prototype.submit.call(form);
            return;
        }

        if (forceInput) {
            forceInput.value = 'false';
        }
        lockForm(form);
    });
})(window, document);
