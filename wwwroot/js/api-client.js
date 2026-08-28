
const ApiClient = (function () {
    const STORAGE_KEYS = {
        ACCESS_TOKEN: "sd_access_token",
        REFRESH_TOKEN: "sd_refresh_token",
        USER: "sd_user",
    };

    function getAccessToken() {
        return sessionStorage.getItem(STORAGE_KEYS.ACCESS_TOKEN);
    }

    function getRefreshToken() {

        return localStorage.getItem(STORAGE_KEYS.REFRESH_TOKEN);
    }

    function saveSession({ accessToken, refreshToken, user }) {
        if (accessToken) sessionStorage.setItem(STORAGE_KEYS.ACCESS_TOKEN, accessToken);
        if (refreshToken) localStorage.setItem(STORAGE_KEYS.REFRESH_TOKEN, refreshToken);
        if (user) sessionStorage.setItem(STORAGE_KEYS.USER, JSON.stringify(user));
    }

    function clearSession() {
        sessionStorage.removeItem(STORAGE_KEYS.ACCESS_TOKEN);
        sessionStorage.removeItem(STORAGE_KEYS.USER);
        localStorage.removeItem(STORAGE_KEYS.REFRESH_TOKEN);
    }

    function getCurrentUser() {
        const raw = sessionStorage.getItem(STORAGE_KEYS.USER);
        return raw ? JSON.parse(raw) : null;
    }

    async function refreshAccessToken() {
        const refreshToken = getRefreshToken();
        if (!refreshToken) throw new Error("NO_REFRESH_TOKEN");

     
        const response = await fetch(`${window.APP_CONFIG.API_BASE_URL}/auth/refresh-token`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ refreshToken }),
        });

        const envelope = await response.json();
        if (!response.ok || !envelope.success) throw new Error("REFRESH_FAILED");

        sessionStorage.setItem(STORAGE_KEYS.ACCESS_TOKEN, envelope.data.accessToken);
        localStorage.setItem(STORAGE_KEYS.REFRESH_TOKEN, envelope.data.refreshToken);
        return envelope.data.accessToken;
    }

    /**
     * @param {string} path - e.g. "/auth/login"
     * @param {object} options - { method, body, auth } auth defaults to true
     */
    async function request(path, options = {}) {
        const { method = "GET", body, auth = true } = options;

        const doFetch = async (token) => {
            const headers = { "Content-Type": "application/json" };
            if (auth && token) headers["Authorization"] = `Bearer ${token}`;

            
            return fetch(`${window.APP_CONFIG.API_BASE_URL}${path}`, {
                method,
                headers,
                body: body ? JSON.stringify(body) : undefined,
            });
        };

        let response = await doFetch(auth ? getAccessToken() : null);

        // Access token expired -> refresh once, then retry
        if (response.status === 401 && auth) {
            try {
                const newToken = await refreshAccessToken();
                response = await doFetch(newToken);
            } catch {
                clearSession();
                window.location.href = "login.html";
                throw new Error("SESSION_EXPIRED");
            }
        }

        const envelope = await response.json().catch(() => ({}));

        if (!response.ok || envelope.success === false) {
            const error = new Error(envelope.message || "Request failed");
            error.code = envelope.errorCode || "UNKNOWN_ERROR";
            throw error;
        }

        return envelope.data;
    }

    return {
        request,
        saveSession,
        clearSession,
        getCurrentUser,
        getAccessToken,
        isLoggedIn: () => !!getAccessToken() || !!getRefreshToken(),
    };
})();
