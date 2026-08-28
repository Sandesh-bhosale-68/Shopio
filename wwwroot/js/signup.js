(function () {
    
    if (ApiClient.isLoggedIn()) {
        window.location.href = "dashboard.html";
        return;
    }

    const form = document.getElementById("signupForm");
    const banner = document.getElementById("banner");
    const submitBtn = document.getElementById("submitBtn");

    function showBanner(type, message) {
        banner.className = `banner show ${type}`;
        banner.textContent = message;
    }

    function clearFieldError(fieldWrapId) {
        document.getElementById(fieldWrapId)?.classList.remove("has-error");
    }

    function setFieldError(fieldWrapId) {
        document.getElementById(fieldWrapId)?.classList.add("has-error");
    }

    function setLoading(isLoading) {
        submitBtn.disabled = isLoading;
        submitBtn.classList.toggle("loading", isLoading);
    }

    function validate(values) {
        let valid = true;

        ["f-businessName", "f-businessType", "f-email", "f-mobile", "f-ownerName", "f-password"]
            .forEach(clearFieldError);

        if (!values.businessName.trim()) { setFieldError("f-businessName"); valid = false; }
        if (!values.businessType) { setFieldError("f-businessType"); valid = false; }

        const hasEmail = values.ownerEmail.trim().length > 0;
        const hasMobile = values.ownerMobile.trim().length > 0;
        if (!hasEmail && !hasMobile) {
            setFieldError("f-email");
            setFieldError("f-mobile");
            valid = false;
        } else {
            if (hasEmail && !/^\S+@\S+\.\S+$/.test(values.ownerEmail)) { setFieldError("f-email"); valid = false; }
            if (hasMobile && !/^\+?[0-9]{10,15}$/.test(values.ownerMobile.replace(/\s+/g, ""))) {
                setFieldError("f-mobile"); valid = false;
            }
        }

        if (!values.ownerFullName.trim()) { setFieldError("f-ownerName"); valid = false; }
        if (values.password.length < 8) { setFieldError("f-password"); valid = false; }

        return valid;
    }

    form.addEventListener("submit", async (e) => {
        e.preventDefault();
        banner.classList.remove("show");

        const values = {
            businessName: form.businessName.value,
            businessType: form.businessType.value,
            currency: form.currency.value,
            addressLine: form.addressLine.value,
            ownerMobile: form.ownerMobile.value,
            gstin: form.gstin.value,
            ownerEmail: form.ownerEmail.value,
            ownerFullName: form.ownerFullName.value,
            password: form.password.value,
        };

        if (!validate(values)) return;

        setLoading(true);
        try {
            const data = await ApiClient.request("/auth/signup", {
                method: "POST",
                auth: false,
                body: {
                    businessName: values.businessName,
                    businessTypeCode: values.businessType,
                    currencyCode: values.currency,
                    addressLine: values.addressLine || null,
                    gstin: values.gstin || null,
                    ownerFullName: values.ownerFullName,
                    ownerEmail: values.ownerEmail || null,
                    ownerMobile: values.ownerMobile || null,
                    password: values.password,
                },
            });

            ApiClient.saveSession({
                accessToken: data.accessToken,
                refreshToken: data.refreshToken,
                user: { userId: data.userId, tenantId: data.tenantId, fullName: values.ownerFullName, roleCode: "OWNER" },
            });

            showBanner("success", "Account created! Redirecting to your dashboard…");
            setTimeout(() => (window.location.href = "dashboard.html"), 700);
        } catch (err) {
            showBanner("error", err.message || "Something went wrong. Please try again.");
        } finally {
            setLoading(false);
        }
    });
})();
