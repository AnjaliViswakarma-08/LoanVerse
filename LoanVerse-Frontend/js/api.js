// Centralized HTTP client with JWT Bearer auth and automatic 401 refresh-token retry
const API = (() => {
    class ApiError extends Error {
        constructor(message, status, errors = null, data = null) {
            super(message);
            this.name = 'ApiError';
            this.status = status;
            this.errors = errors;
            this.data = data;
        }
    }

    let refreshPromise = null;

    function getSessionRaw() {
        try {
            const raw = localStorage.getItem(APP_CONFIG.SESSION_KEY);
            return raw ? JSON.parse(raw) : null;
        } catch {
            return null;
        }
    }

    async function tryRefreshToken() {
        if (!APP_CONFIG.API_BASE_URL) return false;
        const session = getSessionRaw();
        if (!session || !session.refreshToken) return false;

        if (!refreshPromise) {
            refreshPromise = (async () => {
                try {
                    const res = await fetch(`${APP_CONFIG.API_BASE_URL}/api/Auth/refresh-token`, {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify({ refreshToken: session.refreshToken })
                    });

                    if (!res.ok) {
                        localStorage.removeItem(APP_CONFIG.SESSION_KEY);
                        return false;
                    }

                    const data = await res.json();
                    localStorage.setItem(APP_CONFIG.SESSION_KEY, JSON.stringify(data));
                    return true;
                } catch {
                    return false;
                } finally {
                    refreshPromise = null;
                }
            })();
        }

        return refreshPromise;
    }

    async function parseResponseBody(res) {
        const text = await res.text();
        if (!text) return null;
        try {
            return JSON.parse(text);
        } catch {
            return { message: text };
        }
    }

    async function request(path, options = {}, _retried = false) {
        const {
            method = 'GET',
            body = null,
            auth = true,
            headers = {}
        } = options;

        const finalHeaders = { ...headers };
        if (body !== null && !finalHeaders['Content-Type']) {
            finalHeaders['Content-Type'] = 'application/json';
        }

        if (auth) {
            const session = getSessionRaw();
            if (session && session.accessToken) {
                finalHeaders['Authorization'] = `Bearer ${session.accessToken}`;
            }
        }

        if (!APP_CONFIG.API_BASE_URL) {
            throw new ApiError(
                'Backend API URL is not configured for this environment.',
                0
            );
        }

        let res;
        try {
            res = await fetch(`${APP_CONFIG.API_BASE_URL}${path}`, {
                method,
                headers: finalHeaders,
                body: body !== null ? JSON.stringify(body) : undefined
            });
        } catch {
            throw new ApiError(
                `Unable to reach the server (${APP_CONFIG.API_BASE_URL}). Make sure the backend API is running.`,
                0
            );
        }

        // Handle 429 Too Many Requests gracefully (never retry, refresh, or auto-logout)
        if (res.status === 429) {
            const data429 = await parseResponseBody(res);
            const retryHeader = res.headers.get('Retry-After');
            const retrySeconds = retryHeader
                ? Number(retryHeader)
                : (data429 && Number(data429.retryAfterSeconds)) || null;

            let message = (data429 && typeof data429.message === 'string' && data429.message.trim())
                ? data429.message
                : 'Too many requests. Please wait before trying again.';

            if (retrySeconds && Number.isFinite(retrySeconds) && retrySeconds > 0) {
                message = `Too many requests. Please wait ${Math.ceil(retrySeconds)} seconds before trying again.`;
            }

            const err = new ApiError(message, 429, null, data429);
            err.retryAfterSeconds = retrySeconds;
            throw err;
        }

        // Retry once on 401 by refreshing the JWT
        if (res.status === 401 && auth && !_retried && !path.startsWith('/api/Auth/')) {
            const refreshed = await tryRefreshToken();
            if (refreshed) {
                return request(path, options, true);
            }
        }

        const data = await parseResponseBody(res);

        if (!res.ok) {
            let message = 'Something went wrong. Please try again.';
            let errors = null;

            if (data) {
                if (typeof data.message === 'string' && data.message.trim()) {
                    message = data.message;
                } else if (Array.isArray(data.errors) && data.errors.length > 0) {
                    errors = data.errors;
                    message = 'Please fix the highlighted validation errors.';
                } else if (data.title) {
                    message = data.title;
                }
            } else if (res.status === 401) {
                message = 'Your session has expired. Please sign in again.';
            } else if (res.status === 403) {
                message = 'You do not have permission to perform this action.';
            }

            throw new ApiError(message, res.status, errors, data);
        }

        return data;
    }

    return {
        ApiError,
        request,
        get: (path, opts = {}) => request(path, { ...opts, method: 'GET' }),
        post: (path, body, opts = {}) => request(path, { ...opts, method: 'POST', body }),
        put: (path, body, opts = {}) => request(path, { ...opts, method: 'PUT', body }),
        patch: (path, body, opts = {}) => request(path, { ...opts, method: 'PATCH', body }),
        del: (path, opts = {}) => request(path, { ...opts, method: 'DELETE' })
    };
})();
