// Customer registration with live email/PAN checks and password rules
document.addEventListener('DOMContentLoaded', () => {
    UI.setupPasswordToggles();

    const form = document.getElementById('registerForm');
    const alertBox = document.getElementById('registerAlert');
    const submitBtn = document.getElementById('registerBtn');
    const emailInput = document.getElementById('email');
    const panInput = document.getElementById('panNumber');
    const pwInput = document.getElementById('password');
    const emailStatus = document.getElementById('emailStatus');
    const panStatus = document.getElementById('panStatus');

    let emailTimer = null;
    let panTimer = null;

    // Max DOB = today
    const dobInput = document.getElementById('dateOfBirth');
    if (dobInput) {
        dobInput.max = new Date().toISOString().split('T')[0];
    }

    function setPill(el, text, cls) {
        if (!text) {
            el.classList.add('hidden');
            el.textContent = '';
            return;
        }
        el.textContent = text;
        el.className = `availability-pill ${cls}`;
    }

    emailInput.addEventListener('input', () => {
        clearTimeout(emailTimer);
        const val = emailInput.value.trim();
        emailInput.classList.remove('is-valid', 'is-invalid');
        if (!val || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(val)) {
            setPill(emailStatus, '');
            return;
        }

        setPill(emailStatus, 'Checking...', 'checking');
        emailTimer = setTimeout(async () => {
            try {
                const res = await API.get(
                    `/api/Customer/check-email?email=${encodeURIComponent(val)}`,
                    { auth: false }
                );
                if (res.exists) {
                    setPill(emailStatus, 'Already registered', 'taken');
                    emailInput.classList.add('is-invalid');
                } else {
                    setPill(emailStatus, 'Available', 'available');
                    emailInput.classList.add('is-valid');
                }
            } catch {
                setPill(emailStatus, '');
            }
        }, 420);
    });

    panInput.addEventListener('input', () => {
        panInput.value = panInput.value.toUpperCase();
        clearTimeout(panTimer);
        const val = panInput.value.trim();
        panInput.classList.remove('is-valid', 'is-invalid');

        if (!/^[A-Z]{5}[0-9]{4}[A-Z]$/.test(val)) {
            setPill(panStatus, '');
            return;
        }

        setPill(panStatus, 'Checking...', 'checking');
        panTimer = setTimeout(async () => {
            try {
                const res = await API.get(
                    `/api/Customer/check-pan?panNumber=${encodeURIComponent(val)}`,
                    { auth: false }
                );
                if (res.exists) {
                    setPill(panStatus, 'Already registered', 'taken');
                    panInput.classList.add('is-invalid');
                } else {
                    setPill(panStatus, 'Available', 'available');
                    panInput.classList.add('is-valid');
                }
            } catch {
                setPill(panStatus, '');
            }
        }, 420);
    });

    pwInput.addEventListener('input', () => {
        const v = pwInput.value;
        const checks = {
            len: v.length >= 8,
            upper: /[A-Z]/.test(v),
            lower: /[a-z]/.test(v),
            digit: /[0-9]/.test(v),
            special: /[^a-zA-Z0-9]/.test(v)
        };
        Object.entries(checks).forEach(([key, ok]) => {
            const rule = document.querySelector(`[data-rule="${key}"]`);
            if (rule) rule.classList.toggle('pass', ok);
        });
    });

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        const payload = {
            fullName: document.getElementById('fullName').value.trim(),
            dateOfBirth: document.getElementById('dateOfBirth').value || null,
            panNumber: panInput.value.trim().toUpperCase(),
            phoneNumber: document.getElementById('phoneNumber').value.trim(),
            email: emailInput.value.trim(),
            residentialAddress: document.getElementById('residentialAddress').value.trim() || null,
            registeredEmail: document.getElementById('registeredEmail').value.trim() || null,
            registeredMobile: document.getElementById('registeredMobile').value.trim() || null,
            password: pwInput.value
        };

        UI.setButtonLoading(submitBtn, true, 'Creating account...');
        try {
            await API.post('/api/Auth/customer/register', payload, { auth: false });
            UI.showAlert(alertBox, 'Account created successfully! Redirecting to sign in...', 'success');
            UI.toast('Registration successful! Please sign in.', 'success');
            setTimeout(() => {
                window.location.href = 'login.html';
            }, 1000);
        } catch (err) {
            if (err.errors) {
                UI.showFieldErrors(form, err.errors);
            }
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(submitBtn, false);
        }
    });
});
