// 3-step OTP password reset flow
document.addEventListener('DOMContentLoaded', () => {
    UI.setupPasswordToggles();

    const alertBox = document.getElementById('fpAlert');
    const step1Form = document.getElementById('step1Form');
    const step2Form = document.getElementById('step2Form');
    const step3Form = document.getElementById('step3Form');

    let resetEmail = '';
    let verifiedOtp = '';

    function setStep(step) {
        step1Form.classList.toggle('hidden', step !== 1);
        step2Form.classList.toggle('hidden', step !== 2);
        step3Form.classList.toggle('hidden', step !== 3);

        document.querySelectorAll('[data-step-indicator]').forEach((el) => {
            const n = Number(el.dataset.stepIndicator);
            el.classList.toggle('active', n === step);
            el.classList.toggle('done', n < step);
        });
    }

    // Step 1: Request OTP
    step1Form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(step1Form);

        const email = document.getElementById('fpEmail').value.trim();
        const btn = document.getElementById('sendOtpBtn');

        UI.setButtonLoading(btn, true, 'Sending OTP...');
        try {
            const res = await API.post('/api/Auth/forgot-password', { email }, { auth: false });
            resetEmail = email;

            UI.showAlert(alertBox, res.message || 'OTP sent to your email address.', 'info');
            setStep(2);
        } catch (err) {
            if (err.errors) UI.showFieldErrors(step1Form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });

    document.getElementById('backToStep1Btn').addEventListener('click', () => {
        UI.showAlert(alertBox, '');
        setStep(1);
    });

    // Step 2: Verify OTP
    step2Form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(step2Form);

        const otpCode = document.getElementById('fpOtp').value.trim();
        const btn = document.getElementById('verifyOtpBtn');

        UI.setButtonLoading(btn, true, 'Verifying...');
        try {
            await API.post('/api/Auth/verify-otp', { email: resetEmail, otpCode }, { auth: false });
            verifiedOtp = otpCode;
            UI.showAlert(alertBox, 'OTP verified! Now enter your new password.', 'success');
            setStep(3);
        } catch (err) {
            if (err.errors) UI.showFieldErrors(step2Form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });

    // Step 3: Reset Password
    step3Form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(step3Form);

        const newPassword = document.getElementById('fpNewPassword').value;
        const confirmPassword = document.getElementById('fpConfirmPassword').value;

        if (newPassword !== confirmPassword) {
            UI.showAlert(alertBox, 'Passwords do not match.', 'danger');
            return;
        }

        const btn = document.getElementById('resetPwBtn');
        UI.setButtonLoading(btn, true, 'Updating...');
        try {
            const res = await API.post(
                '/api/Auth/reset-password',
                { email: resetEmail, otpCode: verifiedOtp, newPassword },
                { auth: false }
            );
            UI.toast(res.message || 'Password updated! Please sign in.', 'success');
            UI.showAlert(alertBox, 'Password reset successfully! Redirecting to login...', 'success');
            setTimeout(() => {
                window.location.href = 'login.html';
            }, 1100);
        } catch (err) {
            if (err.errors) UI.showFieldErrors(step3Form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(btn, false);
        }
    });
});
