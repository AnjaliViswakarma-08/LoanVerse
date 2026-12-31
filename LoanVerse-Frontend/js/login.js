// Unified RBAC login handler (Customer vs Staff)
document.addEventListener('DOMContentLoaded', () => {
    UI.setupPasswordToggles();
    Auth.redirectIfAuthenticated();

    let loginType = 'customer';

    const tabs = document.querySelectorAll('[data-login-type]');
    const subtitle = document.getElementById('loginSubtitle');
    const forgotRow = document.getElementById('forgotRow');
    const registerPrompt = document.getElementById('registerPrompt');
    const form = document.getElementById('loginForm');
    const alertBox = document.getElementById('loginAlert');
    const submitBtn = document.getElementById('loginBtn');

    tabs.forEach((tab) => {
        tab.addEventListener('click', () => {
            loginType = tab.dataset.loginType;
            tabs.forEach((t) => t.classList.toggle('active', t === tab));
            UI.showAlert(alertBox, '');
            UI.clearFieldErrors(form);

            if (loginType === 'customer') {
                subtitle.textContent = 'Sign in with your Customer account credentials.';
                forgotRow.classList.remove('hidden');
                registerPrompt.classList.remove('hidden');
            } else {
                subtitle.textContent = 'Loan Officers & Admins are redirected automatically by role.';
                forgotRow.classList.add('hidden');
                registerPrompt.classList.add('hidden');
            }
        });
    });

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        const email = document.getElementById('email').value.trim();
        const password = document.getElementById('password').value;

        if (!email || !password) {
            UI.showAlert(alertBox, 'Please enter both email and password.', 'danger');
            return;
        }

        const endpoint =
            loginType === 'customer'
                ? '/api/Auth/customer/login'
                : '/api/Auth/employee/login';

        UI.setButtonLoading(submitBtn, true, 'Signing in...');
        try {
            const response = await API.post(endpoint, { email, password }, { auth: false });
            Auth.saveSession(response);
            UI.toast(`Welcome, ${response.fullName}! Redirecting to ${response.role} dashboard...`, 'success');

            setTimeout(() => {
                Auth.redirectByRole(response.role);
            }, 450);
        } catch (err) {
            if (err.errors) {
                UI.showFieldErrors(form, err.errors);
            }
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(submitBtn, false);
        }
    });
});
