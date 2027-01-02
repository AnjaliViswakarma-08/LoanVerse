// Central frontend configuration for LoanVerse
// Local development uses http://localhost:5218 automatically.
// Set PRODUCTION_API_BASE_URL to your deployed HTTPS backend URL (e.g. 'https://api.your-domain.com')
// during Vercel deployment (Phase 12). Never leave it pointing to localhost in production.
const isLocalHost =
    window.location.hostname === 'localhost' ||
    window.location.hostname === '127.0.0.1';

const PRODUCTION_API_BASE_URL = 'https://13.234.160.215';

const APP_CONFIG = {
    API_BASE_URL: (isLocalHost ? 'http://localhost:5218' : PRODUCTION_API_BASE_URL).replace(/\/+$/, ''),
    SESSION_KEY: 'lv_session',
    ROLE_DASHBOARDS: {
        Customer: '/customer/dashboard.html',
        LoanOfficer: '/officer/dashboard.html',
        Admin: '/admin/dashboard.html'
    }
};
