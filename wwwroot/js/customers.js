(function () {
    if (!ApiClient.isLoggedIn()) { window.location.href = "login.html"; return; }

    const user = ApiClient.getCurrentUser();
    if (user?.fullName) {
        document.getElementById("userName").textContent = user.fullName.split(" ")[0];
        document.getElementById("avatarInitial").textContent = user.fullName.trim().charAt(0).toUpperCase();
    }

    let currentPage = 1;
    const pageSize = 20;
    let currentSearch = "";
    let totalCount = 0;
    let editingCustomerId = null;
    let debounceTimer = null;

    function escapeHtml(str) {
        const div = document.createElement("div");
        div.textContent = str ?? "";
        return div.innerHTML;
    }
    function formatCurrency(n) {
        return new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 0 }).format(n || 0);
    }
    function formatDate(iso) {
        if (!iso) return "—";
        return new Date(iso).toLocaleDateString([], { day: "2-digit", month: "short", year: "numeric" });
    }
    function formatDateTime(iso) {
        return new Date(iso).toLocaleString([], { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" });
    }

    // ---- List / search / pagination ----
    const tbody = document.getElementById("customerTableBody");
    const cardsWrap = document.getElementById("customerCards");
    const banner = document.getElementById("banner");

    async function loadCustomers() {
        tbody.innerHTML = `<tr><td colspan="4" class="empty-state">Loading…</td></tr>`;
        cardsWrap.innerHTML = "";
        try {
            const result = await ApiClient.request(
                `/customers?search=${encodeURIComponent(currentSearch)}&page=${currentPage}&pageSize=${pageSize}`
            );
            totalCount = result.totalCount;

            if (!result.items.length) {
                tbody.innerHTML = `<tr><td colspan="4" class="empty-state">No customers found.</td></tr>`;
            } else {
                tbody.innerHTML = result.items.map(rowHtml).join("");
                cardsWrap.innerHTML = result.items.map(cardHtml).join("");
            }

            renderPagination();
        } catch (err) {
            tbody.innerHTML = `<tr><td colspan="4" class="empty-state">Couldn't load customers — ${escapeHtml(err.message)}</td></tr>`;
        }
    }

    function rowHtml(c) {
        return `
      <tr class="clickable" data-id="${c.customerId}">
        <td class="customer-name-cell">
          <div class="cname">${escapeHtml(c.fullName)}</div>
          <div class="cmobile">${escapeHtml(c.mobile || "—")}</div>
        </td>
        <td>${formatCurrency(c.totalSpent)}</td>
        <td>${c.visitCount}</td>
        <td>${formatDate(c.lastVisitAt)}</td>
      </tr>`;
    }

    function cardHtml(c) {
        return `
      <div class="customer-card clickable" data-id="${c.customerId}">
        <div class="top-row">
          <span class="cname">${escapeHtml(c.fullName)}</span>
          <span class="cmobile">${escapeHtml(c.mobile || "")}</span>
        </div>
        <div class="stats-row">
          <span>${formatCurrency(c.totalSpent)}</span>
          <span>${c.visitCount} visits</span>
          <span>Last: ${formatDate(c.lastVisitAt)}</span>
        </div>
      </div>`;
    }

    function renderPagination() {
        const totalPages = Math.max(Math.ceil(totalCount / pageSize), 1);
        document.getElementById("pageInfo").textContent = `Page ${currentPage} of ${totalPages} • ${totalCount} customers`;
        document.getElementById("prevPageBtn").disabled = currentPage <= 1;
        document.getElementById("nextPageBtn").disabled = currentPage >= totalPages;
    }

    document.getElementById("prevPageBtn").addEventListener("click", () => {
        if (currentPage > 1) { currentPage--; loadCustomers(); }
    });
    document.getElementById("nextPageBtn").addEventListener("click", () => {
        currentPage++; loadCustomers();
    });

    document.getElementById("searchInput").addEventListener("input", (e) => {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(() => {
            currentSearch = e.target.value.trim();
            currentPage = 1;
            loadCustomers();
        }, 300);
    });

    [tbody, cardsWrap].forEach((el) =>
        el.addEventListener("click", (e) => {
            const row = e.target.closest("[data-id]");
            if (row) openDetail(row.dataset.id);
        })
    );

    // ---- Add / Edit modal ----
    const modal = document.getElementById("customerModal");
    const form = document.getElementById("customerForm");
    const modalBanner = document.getElementById("modalBanner");
    const saveBtn = document.getElementById("saveCustomerBtn");

    function openAddModal() {
        editingCustomerId = null;
        document.getElementById("modalTitle").textContent = "Add Customer";
        form.reset();
        modalBanner.classList.remove("show");
        document.getElementById("f-fullName").classList.remove("has-error");
        document.getElementById("f-mobile").classList.remove("has-error");
        modal.classList.add("show");
    }

    function openEditModal(customer) {
        editingCustomerId = customer.customerId;
        document.getElementById("modalTitle").textContent = "Edit Customer";
        document.getElementById("fullName").value = customer.fullName;
        document.getElementById("mobileInput").value = customer.mobile || "";
        modalBanner.classList.remove("show");
        modal.classList.add("show");
    }

    document.getElementById("addCustomerBtn").addEventListener("click", openAddModal);
    document.getElementById("cancelModalBtn").addEventListener("click", () => modal.classList.remove("show"));

    form.addEventListener("submit", async (e) => {
        e.preventDefault();
        modalBanner.classList.remove("show");

        const fullName = document.getElementById("fullName").value.trim();
        const mobile = document.getElementById("mobileInput").value.trim();

        let valid = true;
        document.getElementById("f-fullName").classList.toggle("has-error", !fullName);
        if (!fullName) valid = false;
        if (mobile && !/^\+?[0-9]{10,15}$/.test(mobile)) {
            document.getElementById("f-mobile").classList.add("has-error");
            valid = false;
        } else {
            document.getElementById("f-mobile").classList.remove("has-error");
        }
        if (!valid) return;

        saveBtn.disabled = true;
        saveBtn.classList.add("loading");

        try {
            if (editingCustomerId) {
                await ApiClient.request(`/customers/${editingCustomerId}`, {
                    method: "PUT",
                    body: { fullName, mobile: mobile || null },
                });
            } else {
                await ApiClient.request("/customers", {
                    method: "POST",
                    body: { fullName, mobile: mobile || null },
                });
            }
            modal.classList.remove("show");
            loadCustomers();
        } catch (err) {
            modalBanner.className = "banner show error";
            modalBanner.textContent = err.message || "Could not save customer.";
        } finally {
            saveBtn.disabled = false;
            saveBtn.classList.remove("loading");
        }
    });

    // ---- Detail slide-over ----
    const detailOverlay = document.getElementById("detailOverlay");
    const detailContent = document.getElementById("detailContent");

    async function openDetail(customerId) {
        detailOverlay.classList.add("show");
        detailContent.innerHTML = `<div class="empty-state">Loading…</div>`;
        try {
            const c = await ApiClient.request(`/customers/${customerId}`);
            detailContent.innerHTML = `
        <p class="h2">${escapeHtml(c.fullName)}</p>
        <p class="sub">${escapeHtml(c.mobile || "No mobile on file")} • Customer since ${formatDate(c.createdAt)}</p>

        <div class="stat-grid" style="grid-template-columns:repeat(2,1fr); margin-bottom:20px;">
          <div class="stat-card"><div class="label">Total Spent</div><div class="value">${formatCurrency(c.totalSpent)}</div></div>
          <div class="stat-card"><div class="label">Visits</div><div class="value">${c.visitCount}</div></div>
        </div>

        <button class="btn btn-outline" id="editFromDetailBtn" style="margin-bottom:20px;">Edit Details</button>

        <p class="panel-title" style="margin-bottom:8px;">Timeline</p>
        <div id="timelineList">
          ${c.timeline.length
                    ? c.timeline
                        .map(
                            (t) => `
              <div class="timeline-item">
                <div class="timeline-dot"></div>
                <div>
                  <div class="t-title">${escapeHtml(t.title)}</div>
                  ${t.detail ? `<div class="t-detail">${escapeHtml(t.detail)}</div>` : ""}
                  <div class="t-time">${formatDateTime(t.createdAt)}</div>
                </div>
              </div>`
                        )
                        .join("")
                    : `<div class="empty-state">No activity yet.</div>`
                }
        </div>
      `;

            document.getElementById("editFromDetailBtn").addEventListener("click", () => {
                detailOverlay.classList.remove("show");
                openEditModal(c);
            });
        } catch (err) {
            detailContent.innerHTML = `<div class="empty-state">Couldn't load customer — ${escapeHtml(err.message)}</div>`;
        }
    }

    document.getElementById("closeDetailBtn").addEventListener("click", () => detailOverlay.classList.remove("show"));
    detailOverlay.addEventListener("click", (e) => { if (e.target === detailOverlay) detailOverlay.classList.remove("show"); });

    document.getElementById("logoutTrigger").addEventListener("click", async () => {
        await ApiClient.logout();
        window.location.href = "login.html";
    });

    loadCustomers();
})();
