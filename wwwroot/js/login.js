(function () {
    if (ApiClient.isLoggedIn()) {
        window.location.href = "dashboard.html";
        return;
    }

    const form = document.getElementById("loginForm");
    const banner = document.getElementById("banner");
    const submitBtn = document.getElementById("submitBtn");
    const forgotLink = document.getElementById("forgotLink");

    function showBanner(type, message) {
        banner.className = `banner show ${type}`;
        banner.textContent = message;
    }

    function setFieldError(id, on) {
        document.getElementById(id)?.classList.toggle("has-error", on);
    }

    function setLoading(isLoading) {
        submitBtn.disabled = isLoading;
        submitBtn.classList.toggle("loading", isLoading);
    }

    form.addEventListener("submit", async (e) => {
        e.preventDefault();
        banner.classList.remove("show");

        const identifier = form.identifier.value.trim();
        const password = form.password.value;

        let valid = true;
        setFieldError("f-identifier", !identifier); if (!identifier) valid = false;
        setFieldError("f-password", !password); if (!password) valid = false;
        if (!valid) return;

        setLoading(true);
        try {
            const data = await ApiClient.request("/auth/login", {
                method: "POST",
                auth: false,
                body: { identifier, password },
            });

            ApiClient.saveSession({
                accessToken: data.accessToken,
                refreshToken: data.refreshToken,
                user: { userId: data.userId, tenantId: data.tenantId, fullName: data.fullName, roleCode: data.roleCode },
            });

            window.location.href = "dashboard.html";
        } catch (err) {
            showBanner("error", err.message || "Login failed. Please check your credentials.");
        } finally {
            setLoading(false);
        }
    });

    forgotLink.addEventListener("click", () => {
        showBanner(
            "success",
            "Password reset via OTP is coming in the next release — please contact your admin for now."
        );
    });
})();
