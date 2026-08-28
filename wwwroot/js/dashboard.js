(function () {
    // ---- Auth guard ----
    if (!ApiClient.isLoggedIn()) {
        window.location.href = "login.html";
        return;
    }

    const user = ApiClient.getCurrentUser();
    if (user?.fullName) {
        document.getElementById("greetingText").innerHTML = `Hi, <strong>${escapeHtml(firstName(user.fullName))}</strong> 👋`;
        document.getElementById("userName").textContent = firstName(user.fullName);
        document.getElementById("avatarInitial").textContent = user.fullName.trim().charAt(0).toUpperCase();
    }

    function firstName(fullName) {
        return fullName.split(" ")[0];
    }

    function escapeHtml(str) {
        const div = document.createElement("div");
        div.textContent = str;
        return div.innerHTML;
    }

    function formatCurrency(amount) {
        return new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 0 }).format(amount || 0);
    }

    function formatTime(iso) {
        const d = new Date(iso);
        return d.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
    }

    function pctChange(today, yesterday) {
        if (!yesterday) return null;
        return ((today - yesterday) / yesterday) * 100;
    }

    // ---- Stat cards ----
    async function loadSummary() {
        const grid = document.getElementById("statGrid");
        try {
            const s = await ApiClient.request("/dashboard/summary");

            const salesDelta = pctChange(s.todaysSales, s.yesterdaySales);
            const billsDelta = pctChange(s.billsMadeToday, s.billsMadeYesterday);

            grid.innerHTML = `
        <div class="stat-card">
          <div class="label">Today's Sales</div>
          <div class="value">${formatCurrency(s.todaysSales)}</div>
          ${deltaHtml(salesDelta)}
        </div>
        <div class="stat-card">
          <div class="label">Bills Made Today</div>
          <div class="value">${s.billsMadeToday}</div>
          ${deltaHtml(billsDelta)}
        </div>
        <div class="stat-card">
          <div class="label">New Customers</div>
          <div class="value">${s.newCustomersToday}</div>
          <div class="delta up">${s.newCustomersWeek} this week</div>
        </div>
        <div class="stat-card ${s.lowStockCount > 0 ? "warn" : ""}">
          <div class="label">Low Stock Items</div>
          <div class="value">${s.lowStockCount}</div>
          ${s.lowStockCount > 0 ? '<div class="delta down">Needs restocking</div>' : '<div class="delta up">All good</div>'}
        </div>`;
        } catch (err) {
            grid.innerHTML = `<div class="empty-state">Couldn't load summary — ${escapeHtml(err.message)}</div>`;
        }
    }

    function deltaHtml(pct) {
        if (pct === null || Number.isNaN(pct)) return "";
        const up = pct >= 0;
        const arrow = up ? "▲" : "▼";
        return `<div class="delta ${up ? "up" : "down"}">${arrow} ${Math.abs(pct).toFixed(0)}% vs yesterday</div>`;
    }

    // ---- Sales trend (plain CSS bar chart) ----
    async function loadTrend() {
        const el = document.getElementById("trendChart");
        try {
            const points = await ApiClient.request("/dashboard/sales-trend?days=7");
            const max = Math.max(...points.map((p) => p.totalAmount), 1);
            const todayStr = new Date().toISOString().slice(0, 10);

            el.innerHTML = points
                .map((p) => {
                    const heightPct = Math.max((p.totalAmount / max) * 100, 3);
                    const isToday = p.saleDate === todayStr;
                    const label = new Date(p.saleDate).toLocaleDateString([], { weekday: "short" });
                    return `
            <div class="trend-bar-wrap" title="${formatCurrency(p.totalAmount)}">
              <div class="trend-bar ${isToday ? "today" : ""}" style="height:${heightPct}%"></div>
              <div class="trend-bar-label">${label}</div>
            </div>`;
                })
                .join("");
        } catch (err) {
            el.innerHTML = `<div class="empty-state">Couldn't load trend — ${escapeHtml(err.message)}</div>`;
        }
    }

    // ---- Top products ----
    async function loadTopProducts() {
        const el = document.getElementById("topProductsList");
        try {
            const items = await ApiClient.request("/dashboard/top-products?limit=5");
            if (!items.length) {
                el.innerHTML = `<div class="empty-state">No sales yet today — make your first sale to see top products here.</div>`;
                return;
            }
            el.innerHTML = items
                .map(
                    (p) => `
        <div class="list-row">
          <div>
            <div class="primary">${escapeHtml(p.productName)}${p.variantLabel ? ` <span class="secondary">(${escapeHtml(p.variantLabel)})</span>` : ""}</div>
            <div class="secondary">${p.qtySold} sold</div>
          </div>
          <div class="amount">${formatCurrency(p.revenue)}</div>
        </div>`
                )
                .join("");
        } catch (err) {
            el.innerHTML = `<div class="empty-state">Couldn't load top products — ${escapeHtml(err.message)}</div>`;
        }
    }

    // ---- Recent sales ----
    async function loadRecentSales() {
        const el = document.getElementById("recentSalesList");
        try {
            const items = await ApiClient.request("/dashboard/recent-sales?limit=6");
            if (!items.length) {
                el.innerHTML = `<div class="empty-state">No sales recorded yet.</div>`;
                return;
            }
            el.innerHTML = items
                .map(
                    (s) => `
        <div class="list-row">
          <div>
            <div class="primary">${escapeHtml(s.customerName)}</div>
            <div class="secondary">${escapeHtml(s.invoiceNumber)} • ${formatTime(s.saleTime)}</div>
          </div>
          <div class="amount">${formatCurrency(s.billAmount)}</div>
        </div>`
                )
                .join("");
        } catch (err) {
            el.innerHTML = `<div class="empty-state">Couldn't load recent sales — ${escapeHtml(err.message)}</div>`;
        }
    }

    function loadAll() {
        loadSummary();
        loadTrend();
        loadTopProducts();
        loadRecentSales();
    }

    loadAll();

    document.getElementById("refreshBtn").addEventListener("click", loadAll);

    document.getElementById("logoutTrigger").addEventListener("click", async () => {
        await ApiClient.logout();
        window.location.href = "login.html";
    });

    // Quick actions point at screens delivered in later phases.
    document.getElementById("newSaleBtn").addEventListener("click", () => alert("POS Sale screen ships in Phase 3."));
    document.getElementById("addCustomerBtn").addEventListener("click", () => alert("Customers screen ships in Phase 3."));
    document.getElementById("addProductBtn").addEventListener("click", () => alert("Products screen ships in Phase 4."));
})();
