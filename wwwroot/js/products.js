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
    let currentCategoryId = "";
    let totalCount = 0;
    let variantRowCount = 0;
    let dynamicFieldDefs = [];

    function escapeHtml(str) {
        const div = document.createElement("div");
        div.textContent = str ?? "";
        return div.innerHTML;
    }
    function formatCurrency(n) {
        return new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 0 }).format(n || 0);
    }

    // ---- Categories (filter dropdown + modal) ----
    async function loadCategories() {
        try {
            const categories = await ApiClient.request("/products/categories");
            const filterSelect = document.getElementById("categoryFilter");
            const formSelect = document.getElementById("productCategory");
            const optionsHtml = categories.map((c) => `<option value="${c.categoryId}">${escapeHtml(c.name)} (${c.productCount})</option>`).join("");
            filterSelect.innerHTML = `<option value="">All Categories</option>${optionsHtml}`;
            formSelect.innerHTML = `<option value="">Uncategorized</option>${categories.map((c) => `<option value="${c.categoryId}">${escapeHtml(c.name)}</option>`).join("")}`;
        } catch { /* non-fatal */ }
    }

    document.getElementById("categoryFilter").addEventListener("change", (e) => {
        currentCategoryId = e.target.value;
        currentPage = 1;
        loadProducts();
    });

    const categoryModal = document.getElementById("categoryModal");
    document.getElementById("addCategoryBtn").addEventListener("click", () => {
        document.getElementById("categoryName").value = "";
        document.getElementById("categoryBanner").classList.remove("show");
        categoryModal.classList.add("show");
    });
    document.getElementById("cancelCategoryBtn").addEventListener("click", () => categoryModal.classList.remove("show"));

    document.getElementById("categoryForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        const name = document.getElementById("categoryName").value.trim();
        if (!name) return;
        try {
            await ApiClient.request("/products/categories", { method: "POST", body: { name } });
            categoryModal.classList.remove("show");
            loadCategories();
        } catch (err) {
            const b = document.getElementById("categoryBanner");
            b.className = "banner show error";
            b.textContent = err.message || "Could not create category.";
        }
    });

    // ---- Product list ----
    const tbody = document.getElementById("productTableBody");
    const cardsWrap = document.getElementById("productCards");

    async function loadProducts() {
        tbody.innerHTML = `<tr><td colspan="6" class="empty-state">Loading…</td></tr>`;
        cardsWrap.innerHTML = "";
        try {
            const qs = new URLSearchParams({ search: currentSearch, page: currentPage, pageSize });
            if (currentCategoryId) qs.set("categoryId", currentCategoryId);
            const result = await ApiClient.request(`/products?${qs.toString()}`);
            totalCount = result.totalCount;

            if (!result.items.length) {
                tbody.innerHTML = `<tr><td colspan="6" class="empty-state">No products found.</td></tr>`;
            } else {
                tbody.innerHTML = result.items.map(rowHtml).join("");
                cardsWrap.innerHTML = result.items.map(cardHtml).join("");
            }
            renderPagination();
        } catch (err) {
            tbody.innerHTML = `<tr><td colspan="6" class="empty-state">Couldn't load products — ${escapeHtml(err.message)}</td></tr>`;
        }
    }

    function rowHtml(p) {
        return `
      <tr class="clickable" data-id="${p.productId}">
        <td><strong>${escapeHtml(p.name)}</strong></td>
        <td>${escapeHtml(p.categoryName || "—")}</td>
        <td>${p.variantCount}</td>
        <td>${p.totalStock}</td>
        <td>${p.minPrice === p.maxPrice ? formatCurrency(p.minPrice) : `${formatCurrency(p.minPrice)} – ${formatCurrency(p.maxPrice)}`}</td>
        <td><span class="badge ${p.isActive ? "active" : "inactive"}">${p.isActive ? "Active" : "Inactive"}</span></td>
      </tr>`;
    }

    function cardHtml(p) {
        return `
      <div class="mobile-card clickable" data-id="${p.productId}">
        <div class="top-row"><span class="title">${escapeHtml(p.name)}</span><span class="badge ${p.isActive ? "active" : "inactive"}">${p.isActive ? "Active" : "Inactive"}</span></div>
        <div class="sub-row">
          <span>${escapeHtml(p.categoryName || "Uncategorized")}</span>
          <span>${p.variantCount} variants</span>
          <span>${p.totalStock} in stock</span>
        </div>
      </div>`;
    }

    function renderPagination() {
        const totalPages = Math.max(Math.ceil(totalCount / pageSize), 1);
        document.getElementById("pageInfo").textContent = `Page ${currentPage} of ${totalPages} • ${totalCount} products`;
        document.getElementById("prevPageBtn").disabled = currentPage <= 1;
        document.getElementById("nextPageBtn").disabled = currentPage >= totalPages;
    }

    document.getElementById("prevPageBtn").addEventListener("click", () => { if (currentPage > 1) { currentPage--; loadProducts(); } });
    document.getElementById("nextPageBtn").addEventListener("click", () => { currentPage++; loadProducts(); });

    let debounceTimer = null;
    document.getElementById("searchInput").addEventListener("input", (e) => {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(() => { currentSearch = e.target.value.trim(); currentPage = 1; loadProducts(); }, 300);
    });

    [tbody, cardsWrap].forEach((el) =>
        el.addEventListener("click", (e) => {
            const row = e.target.closest("[data-id]");
            if (row) openEditProduct(row.dataset.id);
        })
    );

    // ---- Variant repeater ----
    const variantRowsEl = document.getElementById("variantRows");

    function addVariantRow(data = {}) {
        variantRowCount++;
        const rowId = `vrow-${variantRowCount}`;
        const div = document.createElement("div");
        div.className = "variant-row";
        div.id = rowId;
        div.innerHTML = `
      <input type="text" class="v-label" placeholder="Red / M" value="${escapeHtml(data.variantLabel || "")}">
      <input type="text" class="v-sku" placeholder="SKU-001" value="${escapeHtml(data.sku || "")}">
      <input type="number" class="v-price" placeholder="Price" min="0" value="${data.sellingPrice ?? ""}">
      <input type="number" class="v-cost" placeholder="Cost" min="0" value="${data.costPrice ?? ""}">
      <input type="number" class="v-stock" placeholder="Qty" min="0" value="${data.openingStock ?? ""}">
      <span class="remove-variant" title="Remove">✕</span>
    `;
        div.querySelector(".remove-variant").addEventListener("click", () => div.remove());
        variantRowsEl.appendChild(div);
    }

    document.getElementById("addVariantRowBtn").addEventListener("click", () => addVariantRow());

    // ---- Dynamic PRODUCT-level fields ----
    async function loadDynamicFields() {
        try {
            dynamicFieldDefs = await ApiClient.request("/products/field-definitions?appliesTo=PRODUCT");
        } catch {
            dynamicFieldDefs = [];
        }
    }

    function renderDynamicFields(existingValues = []) {
        const wrap = document.getElementById("dynamicProductFields");
        if (!dynamicFieldDefs.length) { wrap.innerHTML = ""; return; }

        wrap.innerHTML = `<div class="section-label">Additional Details</div>` + dynamicFieldDefs
            .map((f) => {
                const existing = existingValues.find((v) => v.fieldDefinitionId === f.fieldDefinitionId);
                const val = existing?.valueText || "";
                let inputHtml;
                if (f.fieldType === "SELECT") {
                    inputHtml = `<select class="dyn-field" data-id="${f.fieldDefinitionId}">
            <option value="">—</option>
            ${f.options.map((o) => `<option value="${escapeHtml(o)}" ${o === val ? "selected" : ""}>${escapeHtml(o)}</option>`).join("")}
          </select>`;
                } else if (f.fieldType === "BOOLEAN") {
                    inputHtml = `<select class="dyn-field" data-id="${f.fieldDefinitionId}">
            <option value="">—</option>
            <option value="true" ${val === "true" ? "selected" : ""}>Yes</option>
            <option value="false" ${val === "false" ? "selected" : ""}>No</option>
          </select>`;
                } else {
                    const type = f.fieldType === "NUMBER" ? "number" : f.fieldType === "DATE" ? "date" : "text";
                    inputHtml = `<input type="${type}" class="dyn-field" data-id="${f.fieldDefinitionId}" value="${escapeHtml(val)}">`;
                }
                return `<div class="field"><label>${escapeHtml(f.fieldLabel)}${f.isRequired ? " *" : ""}</label>${inputHtml}</div>`;
            })
            .join("");
    }

    // ---- Add / Edit product modal ----
    const productModal = document.getElementById("productModal");
    const productForm = document.getElementById("productForm");
    const productBanner = document.getElementById("productBanner");
    const saveProductBtn = document.getElementById("saveProductBtn");
    let editingProductId = null;

    document.getElementById("addProductBtn").addEventListener("click", async () => {
        editingProductId = null;
        document.getElementById("productModalTitle").textContent = "Add Product";
        productForm.reset();
        productBanner.classList.remove("show");
        variantRowsEl.innerHTML = "";
        await loadDynamicFields();
        renderDynamicFields();
        addVariantRow();
        productModal.classList.add("show");
    });

    async function openEditProduct(productId) {
        try {
            const detail = await ApiClient.request(`/products/${productId}`);
            editingProductId = productId;
            document.getElementById("productModalTitle").textContent = "Edit Product";
            document.getElementById("productName").value = detail.name;
            document.getElementById("productCategory").value = detail.categoryId || "";
            document.getElementById("productDescription").value = detail.description || "";

            await loadDynamicFields();
            renderDynamicFields(detail.fieldValues);

            variantRowsEl.innerHTML = "";
            detail.variants.forEach((v) =>
                addVariantRow({ variantLabel: v.variantLabel, sku: v.sku, sellingPrice: v.sellingPrice, costPrice: v.costPrice, openingStock: v.stockQty })
            );
            if (!detail.variants.length) addVariantRow();

            productBanner.classList.remove("show");
            productModal.classList.add("show");
        } catch (err) {
            showBanner("error", err.message || "Could not load product.");
        }
    }

    document.getElementById("cancelProductBtn").addEventListener("click", () => productModal.classList.remove("show"));

    function showBanner(type, msg) {
        const b = document.getElementById("banner");
        b.className = `banner show ${type}`;
        b.textContent = msg;
    }

    productForm.addEventListener("submit", async (e) => {
        e.preventDefault();
        productBanner.classList.remove("show");

        const name = document.getElementById("productName").value.trim();
        if (!name) {
            document.getElementById("f-name").classList.add("has-error");
            return;
        }
        document.getElementById("f-name").classList.remove("has-error");

        const categoryId = document.getElementById("productCategory").value || null;
        const description = document.getElementById("productDescription").value.trim() || null;

        const variants = Array.from(variantRowsEl.querySelectorAll(".variant-row")).map((row) => ({
            variantLabel: row.querySelector(".v-label").value.trim() || null,
            sku: row.querySelector(".v-sku").value.trim() || null,
            barcode: null,
            sellingPrice: parseFloat(row.querySelector(".v-price").value) || 0,
            costPrice: parseFloat(row.querySelector(".v-cost").value) || 0,
            openingStock: parseFloat(row.querySelector(".v-stock").value) || 0,
            reorderLevel: 0,
        }));

        if (!variants.length) {
            productBanner.className = "banner show error";
            productBanner.textContent = "Add at least one variant.";
            return;
        }

        const fieldValues = Array.from(document.querySelectorAll(".dyn-field")).map((el) => ({
            fieldDefinitionId: el.dataset.id,
            valueText: el.value || null,
        }));

        saveProductBtn.disabled = true;
        saveProductBtn.classList.add("loading");

        try {
            if (editingProductId) {
                await ApiClient.request(`/products/${editingProductId}`, {
                    method: "PUT",
                    body: { name, categoryId, description, isActive: true },
                });
            } else {
                await ApiClient.request("/products", {
                    method: "POST",
                    body: { name, categoryId, description, variants, fieldValues },
                });
            }
            productModal.classList.remove("show");
            loadProducts();
            loadCategories();
        } catch (err) {
            productBanner.className = "banner show error";
            productBanner.textContent = err.message || "Could not save product.";
        } finally {
            saveProductBtn.disabled = false;
            saveProductBtn.classList.remove("loading");
        }
    });

    document.getElementById("logoutTrigger").addEventListener("click", async () => {
        await ApiClient.logout();
        window.location.href = "login.html";
    });

    loadCategories();
    loadProducts();
})();
