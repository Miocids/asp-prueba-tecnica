/**
 * PruebaTécnica (CEPLAN theme)
 * - Toggle password visibility
 * - Login form client-side validation + spinner
 * - Session timeout warning (20 min idle → 2 min countdown → logout)
 */

(function () {
    'use strict';

    // ----------------------------------------------------------------
    // Toggle password visibility
    // ----------------------------------------------------------------
    const toggleBtn = document.getElementById('togglePassword');
    const passwordInput = document.getElementById('passwordInput');
    const eyeIcon = document.getElementById('eyeIcon');

    if (toggleBtn && passwordInput && eyeIcon) {
        toggleBtn.addEventListener('click', function () {
            const isPassword = passwordInput.type === 'password';
            passwordInput.type = isPassword ? 'text' : 'password';
            eyeIcon.classList.toggle('fa-eye', !isPassword);
            eyeIcon.classList.toggle('fa-eye-slash', isPassword);
        });
    }

    // ----------------------------------------------------------------
    // Login form: client-side validation + spinner
    // ----------------------------------------------------------------
    const loginForm = document.getElementById('loginForm');
    const loginBtn = document.getElementById('loginBtn');
    const btnText = document.getElementById('btnText');
    const btnSpinner = document.getElementById('btnSpinner');
    const usernameInput = document.getElementById('usernameInput');

    if (loginForm) {
        loginForm.addEventListener('submit', function (e) {
            let valid = true;

            clearFieldError(usernameInput);
            clearFieldError(passwordInput);

            if (!usernameInput?.value.trim()) {
                showFieldError(usernameInput, 'El usuario es requerido.');
                valid = false;
            }

            if (!passwordInput?.value.trim()) {
                showFieldError(passwordInput, 'La contraseña es requerida.');
                valid = false;
            }

            if (!valid) {
                e.preventDefault();
                return;
            }

            if (loginBtn && btnText && btnSpinner) {
                loginBtn.disabled = true;
                btnText.classList.add('d-none');
                btnSpinner.classList.remove('d-none');
            }
        });

        // Real-time clear on input
        [usernameInput, passwordInput].forEach(function (input) {
            if (!input) return;
            input.addEventListener('input', function () {
                if (input.classList.contains('is-invalid') && input.value.trim()) {
                    clearFieldError(input);
                }
            });
        });
    }

    function showFieldError(input, message) {
        if (!input) return;
        input.classList.add('is-invalid');
        const parent = input.closest('.mb-3') || input.closest('.mb-1');
        const span = parent?.querySelector('.field-error-msg, [data-valmsg-for]');
        if (span) span.textContent = message;
    }

    function clearFieldError(input) {
        if (!input) return;
        input.classList.remove('is-invalid');
        const parent = input.closest('.mb-3') || input.closest('.mb-1');
        const span = parent?.querySelector('.field-error-msg, [data-valmsg-for]');
        if (span) span.textContent = '';
    }

    // ----------------------------------------------------------------
    // Session timeout (dashboard pages only)
    // ----------------------------------------------------------------
    const sessionModal = document.getElementById('sessionModal');
    const extendBtn = document.getElementById('extendSessionBtn');
    const countdownEl = document.getElementById('sessionCountdown');

    if (!sessionModal) return; // Only runs on dashboard layout

    const SESSION_MINUTES = 8 * 60;    // must match server cookie (8 hours)
    const WARN_BEFORE_MINUTES = 2;     // show warning 2 min before expiry
    // For demo purposes: warn after 20 minutes of page load
    const IDLE_WARN_MINUTES = 20;

    let warningCountdown = WARN_BEFORE_MINUTES * 60; // seconds
    let warningTimer = null;
    let idleTimer = null;
    let modalInstance = null;

    function showSessionWarning() {
        warningCountdown = WARN_BEFORE_MINUTES * 60;
        modalInstance = bootstrap.Modal.getOrCreateInstance(sessionModal);
        modalInstance.show();
        startCountdown();
    }

    function startCountdown() {
        clearInterval(warningTimer);
        warningTimer = setInterval(function () {
            warningCountdown--;
            const m = Math.floor(warningCountdown / 60).toString().padStart(2, '0');
            const s = (warningCountdown % 60).toString().padStart(2, '0');
            if (countdownEl) countdownEl.textContent = m + ':' + s;

            if (warningCountdown <= 0) {
                clearInterval(warningTimer);
                // Auto-submit logout form
                const logoutForm = sessionModal.querySelector('form');
                if (logoutForm) logoutForm.submit();
            }
        }, 1000);
    }

    // Extend session: hide modal, reset idle timer
    if (extendBtn) {
        extendBtn.addEventListener('click', function () {
            clearInterval(warningTimer);
            if (modalInstance) modalInstance.hide();
            resetIdleTimer();
        });
    }

    function resetIdleTimer() {
        clearTimeout(idleTimer);
        idleTimer = setTimeout(showSessionWarning, IDLE_WARN_MINUTES * 60 * 1000);
    }

    // Start idle timer on page load and reset on user activity
    resetIdleTimer();
    ['click', 'keydown', 'mousemove', 'scroll'].forEach(function (evt) {
        document.addEventListener(evt, resetIdleTimer, { passive: true });
    });

})();
