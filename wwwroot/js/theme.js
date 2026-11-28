/**
 * theme.js
 * Manages light/dark mode theme switching.
 * Theme preference is persisted in localStorage under the key 'evgrid-theme'.
 *
 * Applied immediately (before DOMContentLoaded) to avoid flash of wrong theme.
 */

(function () {
    'use strict';

    const STORAGE_KEY = 'evgrid-theme';
    const DARK_VALUE  = 'dark';
    const LIGHT_VALUE = 'light';

    /**
     * Reads the saved theme from localStorage.
     * Falls back to the OS preference if no saved value exists.
     */
    function getSavedTheme() {
        const saved = localStorage.getItem(STORAGE_KEY);
        if (saved === DARK_VALUE || saved === LIGHT_VALUE) {
            return saved;
        }
        // Respect OS preference on first visit
        return window.matchMedia('(prefers-color-scheme: dark)').matches
            ? DARK_VALUE
            : LIGHT_VALUE;
    }

    /**
     * Applies the given theme to the <html> element.
     * Uses data-theme attribute which CSS variables respond to.
     */
    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
        localStorage.setItem(STORAGE_KEY, theme);
    }

    /**
     * Toggles between light and dark.
     */
    function toggleTheme() {
        const current = document.documentElement.getAttribute('data-theme') || LIGHT_VALUE;
        const next = current === DARK_VALUE ? LIGHT_VALUE : DARK_VALUE;
        applyTheme(next);
        updateToggleButton(next);
    }

    /**
     * Updates the icon shown in the theme toggle button.
     * Looks for elements with data-theme-toggle attribute.
     */
    function updateToggleButton(theme) {
        const buttons = document.querySelectorAll('[data-theme-toggle]');
        buttons.forEach(function (btn) {
            const icon = btn.querySelector('.theme-icon');
            if (icon) {
                icon.textContent = theme === DARK_VALUE ? '☀️' : '🌙';
            }
        });
    }

    // ── Apply theme immediately (no flash) ──────────────────────────────────
    const initialTheme = getSavedTheme();
    applyTheme(initialTheme);

    // ── Wire up toggle buttons once DOM is ready ─────────────────────────────
    document.addEventListener('DOMContentLoaded', function () {
        updateToggleButton(initialTheme);

        document.querySelectorAll('[data-theme-toggle]').forEach(function (btn) {
            btn.addEventListener('click', toggleTheme);
        });
    });

    // Expose to global scope so Razor views can call if needed
    window.EVGrid = window.EVGrid || {};
    window.EVGrid.theme = {
        toggle: toggleTheme,
        apply: applyTheme,
        current: function () {
            return document.documentElement.getAttribute('data-theme') || LIGHT_VALUE;
        }
    };
}());
