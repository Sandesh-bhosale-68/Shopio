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
    let lowStockOnly = false;
    let totalCount = 0;
    let activeVariantId = null;
    let debounceTimer = null;

    function escapeHtml(str) {
        const div = document.createElement("div");
        div.textContent = str ?? "";
        return div.innerHTML;
    }
    function formatCurrency(n) {
        return new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 0 }).format(n || 0);
    }
    function formatDateTime(iso) {
        return new Date(iso).toLocaleString([], { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" });
    }

    const tbody = document.getElementById("inventoryTableBody");
    const cardsWrap = document.getElementById("inventoryCards");

    async function loadInventory() {
        tbody.innerHTML = `<tr><td colspan="7" class="empty-state">Loading…</td></tr>`;
        cardsWrap.innerHTML = "";
        try {
            const qs = new URLSearchParams({ search: currentSearch, lowStockOnly, page: currentPage, pageSize });
            const result = await ApiClient.request(`/inventory?${qs.toString()}`);
            totalCount = result.totalCount;

            if (!result.items.length) {
                tbody.innerHTML = `<tr><td colspan="7" class="empty-state">No items found.</td></tr>`;
            } else {
                tbody.innerHTML = result.items.map(rowHtml).join("");
                cardsWrap.innerHTML = result.items.map(cardHtml).join("");
            }
            renderPagination();
        } catch (err) {
            tbody.innerHTML = `<tr><td colspan="7" class="empty-state">Couldn't load inventory — ${escapeHtml(err.message)}</td></tr>`;
        }
    }

    function statusBadge(item) {
        const isLow = item.stockQty <= item.reorderLevel;
        return `<span class="badge ${isLow ? "low-stock" : "ok-stock"}">${isLow ? "Low Stock" : "OK"}</span>`;
    }

    function rowHtml(item) {
        return `
      <tr>
        <td><strong>${escapeHtml(item.productName)}</strong>${item.variantLabel ? ` <span style="color:var(--muted);font-size:11.5px;">(${escapeHtml(item.variantLabel)})</span>` : ""}</td>
        <td>${escapeHtml(item.sku || "—")}</td>
        <td>${item.stockQty}</td>
        <td>${item.reorderLevel}</td>
        <td>${formatCurrency(item.sellingPrice)}</td>
        <td>${statusBadge(item)}</td>
        <td><button class="btn btn-outline" style="width:auto;padding:6px 12px;font-size:11.5px;" data-id="${item.productVariantId}" data-name="${escapeHtml(item.productName)}" data-variant="${escapeHtml(item.variantLabel || "")}" data-adjust>Adjust</button></td>
      </tr>`;
    }

    function cardHtml(item) {
        return `
      <div class="mobile-card">
        <div class="top-row">
          <span class="title">${escapeHtml(item.productName)} ${item.variantLabel ? `(${escapeHtml(item.variantLabel)})` : ""}</span>
          ${statusBadge(item)}
        </div>
        <div class="sub-row">
          <span>SKU: ${escapeHtml(item.sku || "—")}</span>
          <span>${item.stockQty} in stock</span>
          <span>${formatCurrency(item.sellingPrice)}</span>
        </div>
        <button class="btn btn-outline" style="width:auto;padding:6px 12px;font-size:11.5px;margin-top:8px;" data-id="${item.productVariantId}" data-name="${escapeHtml(item.productName)}" data-variant="${escapeHtml(item.variantLabel || "")}" data-adjust>Adjust Stock</button>
      </div>`;
    }

    function renderPagination() {
        const totalPages = Math.max(Math.ceil(totalCount / pageSize), 1);
        document.getElementById("pageInfo").textContent = `Page ${currentPage} of ${totalPages} • ${totalCount} items`;
        document.getElementById("prevPageBtn").disabled = currentPage <= 1;
        document.getElementById("nextPageBtn").disabled = currentPage >= totalPages;
    }

    document.getElementById("prevPageBtn").addEventListener("click", () => { if (currentPage > 1) { currentPage--; loadInventory(); } });
    document.getElementById("nextPageBtn").addEventListener("click", () => { currentPage++; loadInventory(); });

    document.getElementById("searchInput").addEventListener("input", (e) => {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(() => { currentSearch = e.target.value.trim(); currentPage = 1; loadInventory(); }, 300);
    });

    document.getElementById("lowStockToggle").addEventListener("click", (e) => {
        lowStockOnly = !lowStockOnly;
        e.target.classList.toggle("active", lowStockOnly);
        currentPage = 1;
        loadInventory();
    });

    [tbody, cardsWrap].forEach((el) =>
        el.addEventListener("click", (e) => {
            const btn = e.target.closest("[data-adjust]");
            if (btn) openAdjustModal(btn.dataset.id, btn.dataset.name, btn.dataset.variant);
        })
    );

    // ---- Adjust modal + ledger ----
    const adjustModal = document.getElementById("adjustModal");
    const adjustForm = document.getElementById("adjustForm");
    const adjustBanner = document.getElementById("adjustBanner");
    const saveAdjustBtn = document.getElementById("saveAdjustBtn");

    async function openAdjustModal(variantId, productName, variantLabel) {
        activeVariantId = variantId;
        document.getElementById("adjustModalTitle").textContent = "Adjust Stock";
        document.getElementById("adjustModalSub").textContent = `${productName}${variantLabel ? " — " + variantLabel : ""}`;
        adjustForm.reset();
        adjustBanner.classList.remove("show");
        adjustModal.classList.add("show");
        await loadLedger(variantId);
    }

    async function loadLedger(variantId) {
        const el = document.getElementById("ledgerList");
        el.innerHTML = `<div class="empty-state">Loading…</div>`;
        try {
            const result = await ApiClient.request(`/inventory/${variantId}/ledger?page=1&pageSize=10`);
            if (!result.items.length) {
                el.innerHTML = `<div class="empty-state">No stock movement recorded yet.</div>`;
                return;
            }
            el.innerHTML = result.items
                .map((entry) => {
                    const positive = entry.changeQty > 0;
                    return `
          <div class="ledger-entry">
            <div>
              <div>${entry.referenceType.replace(/_/g, " ")}</div>
              <div class="lsub">${formatDateTime(entry.createdAt)}${entry.createdByName ? " • " + escapeHtml(entry.createdByName) : ""}</div>
            </div>
            <div class="lqty ${positive ? "positive" : "negative"}">${positive ? "+" : ""}${entry.changeQty}</div>
          </div>`;
                })
                .join("");
        } catch (err) {
            el.innerHTML = `<div class="empty-state">Couldn't load history — ${escapeHtml(err.message)}</div>`;
        }
    }

    document.getElementById("cancelAdjustBtn").addEventListener("click", () => adjustModal.classList.remove("show"));

    adjustForm.addEventListener("submit", async (e) => {
        e.preventDefault();
        adjustBanner.classList.remove("show");

        const changeQty = parseFloat(document.getElementById("changeQty").value);
        const reason = document.getElementById("adjustReason").value.trim() || null;

        if (!changeQty) {
            adjustBanner.className = "banner show error";
            adjustBanner.textContent = "Enter a non-zero quantity.";
            return;
        }

        saveAdjustBtn.disabled = true;
        saveAdjustBtn.classList.add("loading");

        try {
            await ApiClient.request(`/inventory/${activeVariantId}/adjust`, {
                method: "POST",
                body: { changeQty, reason },
            });
            adjustBanner.className = "banner show success";
            adjustBanner.textContent = "Stock updated.";
            adjustForm.reset();
            await loadLedger(activeVariantId);
            loadInventory();
        } catch (err) {
            adjustBanner.className = "banner show error";
            adjustBanner.textContent = err.message || "Could not adjust stock.";
        } finally {
            saveAdjustBtn.disabled = false;
            saveAdjustBtn.classList.remove("loading");
        }
    });

    document.getElementById("logoutTrigger").addEventListener("click", async () => {
        await ApiClient.logout();
        window.location.href = "login.html";
    });

    loadInventory();
})();
