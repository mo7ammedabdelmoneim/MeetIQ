(function (window) {
    'use strict';

    const TYPE_META = {
        success: {
            icon: 'success',
            accent: '#34d399',
            border: '#1a4030',
            bg: '#0f2820',
            progress: '#34d399'
        },
        error: {
            icon: 'error',
            accent: '#f87171',
            border: '#401a1a',
            bg: '#200f0f',
            progress: '#f87171'
        },
        warning: {
            icon: 'warning',
            accent: '#fbbf24',
            border: '#3d3010',
            bg: '#1f1a0a',
            progress: '#fbbf24'
        },
        info: {
            icon: 'info',
            accent: '#5a8eff',
            border: '#2a3158',
            bg: '#161b27',
            progress: '#5a8eff'
        }
    };

    function getToastMixin(type, duration) {
        const meta = TYPE_META[type] || TYPE_META.info;
        if (typeof window.Swal === 'undefined') return null;

        return window.Swal.mixin({
            toast: true,
            position: 'top-end',
            showConfirmButton: false,
            showCloseButton: true,
            timer: typeof duration === 'number' ? duration : 4000,
            timerProgressBar: true,
            background: meta.bg,
            color: '#f1f5f9',
            iconColor: meta.accent,
            customClass: {
                popup: 'meetiq-swal-toast',
                title: 'meetiq-swal-toast-title',
                closeButton: 'meetiq-swal-toast-close',
                timerProgressBar: 'meetiq-swal-toast-progress'
            },
            didOpen: (toast) => {
                toast.style.border = `1px solid ${meta.border}`;
                const bar = toast.querySelector('.swal2-timer-progress-bar');
                if (bar) bar.style.background = meta.progress;
                toast.addEventListener('mouseenter', window.Swal.stopTimer);
                toast.addEventListener('mouseleave', window.Swal.resumeTimer);
            }
        });
    }

    function show(type, message, options) {
        if (!message) return Promise.resolve();
        const opts = options || {};
        const meta = TYPE_META[type] || TYPE_META.info;
        const mixin = getToastMixin(type, opts.duration);

        if (mixin) {
            return mixin.fire({
                icon: meta.icon,
                title: String(message),
                ...(opts.text ? { text: String(opts.text) } : {})
            });
        }

        // Fallback if SweetAlert2 CDN failed to load
        console[type === 'error' ? 'error' : 'log'](`[MeetIQ ${type}]`, message);
        return Promise.resolve();
    }

    async function confirmAction(options) {
        const opts = options || {};
        if (typeof window.Swal === 'undefined') {
            return window.confirm(opts.text || opts.title || 'Are you sure?');
        }

        const result = await window.Swal.fire({
            title: opts.title || 'Are you sure?',
            text: opts.text || '',
            icon: opts.icon || 'warning',
            showCancelButton: true,
            confirmButtonText: opts.confirmText || 'Confirm',
            cancelButtonText: opts.cancelText || 'Cancel',
            reverseButtons: true,
            background: '#161b27',
            color: '#f1f5f9',
            iconColor: opts.iconColor || '#fbbf24',
            confirmButtonColor: opts.confirmColor || '#3366ff',
            cancelButtonColor: '#1f2637',
            customClass: {
                popup: 'meetiq-swal-modal',
                title: 'meetiq-swal-modal-title',
                htmlContainer: 'meetiq-swal-modal-text',
                confirmButton: 'meetiq-swal-btn-confirm',
                cancelButton: 'meetiq-swal-btn-cancel'
            }
        });

        return Boolean(result.isConfirmed);
    }

    window.MeetIQToast = {
        show,
        success: (msg, opts) => show('success', msg, opts),
        error: (msg, opts) => show('error', msg, opts),
        warning: (msg, opts) => show('warning', msg, opts),
        info: (msg, opts) => show('info', msg, opts)
    };

    window.MeetIQConfirm = confirmAction;
})(window);
