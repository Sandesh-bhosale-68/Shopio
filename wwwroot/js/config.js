
(function () {
    const ENVIRONMENTS = {
        local: {
            API_BASE_URL: "https://localhost:44313/api",
            ENV_NAME: "local",
        },
        production: {
         
            API_BASE_URL: "https://api.yourdomain.com/api",
            ENV_NAME: "production",
        },
    };

    function detectEnvironment() {
        const forced = localStorage.getItem("force_env");
        if (forced && ENVIRONMENTS[forced]) return forced;

        const host = window.location.hostname;
       
        const isLocal =
            host === "localhost" ||
            host === "127.0.0.1" ||
            host === "" ||
            host.endsWith(".local");

        return isLocal ? "local" : "production";
    }

    const envKey = detectEnvironment();

    window.APP_CONFIG = Object.assign(
        { ENV_KEY: envKey },
        ENVIRONMENTS[envKey]
    );
})();
