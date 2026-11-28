/**
 * app.js
 * Application-level logic:
 * - Navigation scroll behavior
 * - Mobile menu toggle
 * - Active link highlighting
 * - Auth-aware navigation rendering
 * - Shared UI utilities (toast notifications, badge helpers)
 */

(function () {
    'use strict';

    // ── Navbar scroll shadow ──────────────────────────────────────────────────
    function initNavbarScroll() {
        const navbar = document.querySelector('.navbar');
        if (!navbar) { return; }

        function onScroll() {
            if (window.scrollY > 10) {
                navbar.classList.add('scrolled');
            } else {
                navbar.classList.remove('scrolled');
            }
        }

        window.addEventListener('scroll', onScroll, { passive: true });
        onScroll();
    }

    // ── Mobile hamburger menu ─────────────────────────────────────────────────
    function initMobileMenu() {
        const hamburger = document.getElementById('navbar-hamburger');
        const links     = document.getElementById('navbar-links');
        if (!hamburger || !links) { return; }

        hamburger.addEventListener('click', function () {
            const isOpen = links.classList.toggle('open');
            hamburger.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
        });

        // Close menu when a link is clicked
        links.querySelectorAll('.navbar__link').forEach(function (link) {
            link.addEventListener('click', function () {
                links.classList.remove('open');
                hamburger.setAttribute('aria-expanded', 'false');
            });
        });
    }

    // ── Active nav link ───────────────────────────────────────────────────────
    function initActiveNav() {
        const currentPath = window.location.pathname;
        document.querySelectorAll('.navbar__link').forEach(function (link) {
            const href = link.getAttribute('href');
            if (!href) { return; }
            // Exact match or starts-with for sub-routes
            if (currentPath === href || (href !== '/' && currentPath.startsWith(href))) {
                link.classList.add('active');
            }
        });
    }

    // ── Auth-aware nav ────────────────────────────────────────────────────────
    // Hides/shows nav sections based on login state stored in localStorage.
    function initAuthNav() {
        const data = window.EVGrid && window.EVGrid.data;
        if (!data) { return; }

        const loggedIn = data.isLoggedIn();
        const isAdmin  = data.isAdmin();

        // Elements with these attributes are shown/hidden
        document.querySelectorAll('[data-show-auth]').forEach(function (el) {
            el.style.display = loggedIn ? '' : 'none';
        });
        document.querySelectorAll('[data-show-guest]').forEach(function (el) {
            el.style.display = loggedIn ? 'none' : '';
        });
        document.querySelectorAll('[data-show-admin]').forEach(function (el) {
            el.style.display = isAdmin ? '' : 'none';
        });

        // Populate username if present
        const nameEl = document.querySelector('[data-nav-username]');
        if (nameEl && loggedIn) {
            const session = data.getSession();
            nameEl.textContent = session.fullName.split(' ')[0];
        }

        // Logout button
        document.querySelectorAll('[data-logout]').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                data.logout();
                window.location.href = '/login';
            });
        });
    }

    // ── Toast notifications ───────────────────────────────────────────────────
    let toastContainer = null;

    function getToastContainer() {
        if (!toastContainer) {
            toastContainer = document.createElement('div');
            toastContainer.id = 'evgrid-toasts';
            toastContainer.style.cssText = [
                'position: fixed',
                'bottom: 1.5rem',
                'right: 1.5rem',
                'z-index: 9999',
                'display: flex',
                'flex-direction: column',
                'gap: 0.75rem',
                'max-width: 360px'
            ].join(';');
            document.body.appendChild(toastContainer);
        }
        return toastContainer;
    }

    /**
     * Shows a toast notification.
     * @param {string} message  - The message text.
     * @param {'success'|'error'|'warning'|'info'} type - Visual type.
     * @param {number} duration - Auto-dismiss duration in ms (default 3500).
     */
    function showToast(message, type, duration) {
        type     = type     || 'info';
        duration = duration || 3500;

        const container = getToastContainer();
        const toast = document.createElement('div');

        const icons = { success: '✔', error: '✖', warning: '⚠', info: 'ℹ' };
        const colors = {
            success: { bg: 'var(--status-available-bg)', text: 'var(--status-available-text)', border: 'var(--clr-success)' },
            error:   { bg: 'var(--status-danger-bg)',    text: 'var(--status-danger-text)',    border: 'var(--clr-danger)'  },
            warning: { bg: 'var(--status-warning-bg)',   text: 'var(--status-warning-text)',   border: 'var(--clr-warning)' },
            info:    { bg: 'var(--status-reserved-bg)',  text: 'var(--status-reserved-text)',  border: 'var(--clr-info)'    }
        };
        const c = colors[type] || colors.info;

        toast.style.cssText = [
            'display: flex',
            'align-items: flex-start',
            'gap: 0.625rem',
            'background-color: ' + c.bg,
            'color: ' + c.text,
            'border: 1px solid ' + c.border,
            'border-radius: var(--radius-md)',
            'padding: 0.75rem 1rem',
            'font-size: 0.875rem',
            'font-family: var(--font-body)',
            'box-shadow: var(--shadow-md)',
            'opacity: 0',
            'transform: translateY(8px)',
            'transition: opacity 0.2s ease, transform 0.2s ease'
        ].join(';');

        toast.innerHTML = '<span style="font-weight:700;flex-shrink:0">' + (icons[type] || 'ℹ') + '</span>' +
                          '<span>' + message + '</span>';

        container.appendChild(toast);

        // Animate in
        requestAnimationFrame(function () {
            requestAnimationFrame(function () {
                toast.style.opacity = '1';
                toast.style.transform = 'translateY(0)';
            });
        });

        // Auto-dismiss
        setTimeout(function () {
            toast.style.opacity = '0';
            toast.style.transform = 'translateY(8px)';
            setTimeout(function () {
                if (toast.parentNode) {
                    toast.parentNode.removeChild(toast);
                }
            }, 220);
        }, duration);
    }

    // ── Badge utility ─────────────────────────────────────────────────────────
    function getBadgeClass(status) {
        var map = {
            'Available': 'badge-available',
            'Occupied':  'badge-occupied',
            'Reserved':  'badge-reserved',
            'Offline':   'badge-offline',
            'Active':    'badge-active',
            'Healthy':   'badge-healthy',
            'Warning':   'badge-warning',
            'Overloaded':'badge-danger',
            'Maintenance':'badge-warning',
            'Confirmed': 'badge-available',
            'Pending':   'badge-warning',
            'Cancelled': 'badge-offline',
            'Completed': 'badge-reserved'
        };
        return map[status] || 'badge-offline';
    }

    // ── Init ──────────────────────────────────────────────────────────────────
    document.addEventListener('DOMContentLoaded', function () {
        initNavbarScroll();
        initMobileMenu();
        initActiveNav();
        initAuthNav();
    });

    // ── Public API ────────────────────────────────────────────────────────────
    window.EVGrid = window.EVGrid || {};
    window.EVGrid.ui = {
        showToast: showToast,
        getBadgeClass: getBadgeClass
    };
}());
