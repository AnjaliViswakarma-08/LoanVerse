// Role-Based Access Control (RBAC) session & route guard helpers
const Auth = (() => {
    function getRelativePrefix() {
        const path = window.location.pathname.replace(/\\/g, '/').toLowerCase();
        if (path.includes('/customer/') || path.includes('/officer/') || path.includes('/admin/')) {
            return '..';
        }
        return '.';
    }

    function saveSession(authResponse) {
        localStorage.setItem(APP_CONFIG.SESSION_KEY, JSON.stringify(authResponse));
    }

    function getSession() {
        try {
            const raw = localStorage.getItem(APP_CONFIG.SESSION_KEY);
            return raw ? JSON.parse(raw) : null;
        } catch {
            return null;
        }
    }

    function clearSession() {
        localStorage.removeItem(APP_CONFIG.SESSION_KEY);
    }

    function getDashboardUrl(role) {
        const prefix = getRelativePrefix();
        switch (role) {
            case 'Admin':
                return `${prefix}/admin/dashboard.html`;
            case 'LoanOfficer':
                return `${prefix}/officer/dashboard.html`;
            case 'Customer':
                return `${prefix}/customer/dashboard.html`;
            default:
                return `${prefix}/login.html`;
        }
    }

    function redirectByRole(role) {
        window.location.href = getDashboardUrl(role);
    }

    async function redirectIfAuthenticated() {
        const session = getSession();
        if (!session || !session.accessToken) return;
        try {
            const me = await API.get('/api/Auth/me');
            if (me && me.role) {
                redirectByRole(me.role);
            }
        } catch (err) {
            if (err && err.status === 429) {
                return;
            }
            clearSession();
        }
    }

    /**
     * Guards a protected dashboard page.
     * Verifies token with backend GET /api/Auth/me and enforces RBAC role check.
     */
    async function requireRole(allowedRoles) {
        const prefix = getRelativePrefix();
        const session = getSession();

        if (!session || !session.accessToken) {
            window.location.href = `${prefix}/login.html`;
            return null;
        }

        try {
            const me = await API.get('/api/Auth/me');
            if (!me || !me.role) {
                clearSession();
                window.location.href = `${prefix}/login.html`;
                return null;
            }

            if (!allowedRoles.includes(me.role)) {
                UI.toast(`Access denied. Redirecting to your ${me.role} dashboard.`, 'warning');
                setTimeout(() => redirectByRole(me.role), 650);
                return null;
            }

            // Keep session user details synced with authoritative server response
            const updatedSession = {
                ...session,
                fullName: me.fullName || session.fullName,
                email: me.email || session.email,
                role: me.role,
                customerId: me.customerId ? Number(me.customerId) : session.customerId,
                employeeId: me.employeeId ? Number(me.employeeId) : session.employeeId
            };
            saveSession(updatedSession);
            return updatedSession;
        } catch (err) {
            if (err && err.status === 429) {
                UI.toast(err.message || 'Too many requests. Please wait before trying again.', 'warning', 5000);
                return null;
            }
            clearSession();
            window.location.href = `${prefix}/login.html`;
            return null;
        }
    }

    async function logout() {
        const prefix = getRelativePrefix();
        const session = getSession();
        if (session && session.refreshToken) {
            try {
                await API.post('/api/Auth/logout', { refreshToken: session.refreshToken }, { auth: false });
            } catch {
                // Ignore logout network error and clear local session anyway
            }
        }
        clearSession();
        window.location.href = `${prefix}/login.html`;
    }

    return {
        saveSession,
        getSession,
        clearSession,
        getDashboardUrl,
        redirectByRole,
        redirectIfAuthenticated,
        requireRole,
        logout
    };
})();
