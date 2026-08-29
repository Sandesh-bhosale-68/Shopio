(function () {
    if (!ApiClient.isLoggedIn()) { window.location.href = "login.html"; return; }

    const user = ApiClient.getCurrentUser();
    if (user?.fullName) {
        document.getElementById("userName").textContent = user.fullName.split(" ")[0];
        document.getElementById("avatarInitial").textContent = user.fullName.trim().charAt(0).toUpperCase();
    }

    // ---- State ----
    let cart = [];               // [{ productVariantId, name, variantLabel, unitPrice, quantity, stockQty }]
    let selectedCustomer = null; // { customerId, fullName, mobile } | null
    let manualCustomerMobile = "";
    let paymentMethods = [];
    let selectedPaymentMethod = null;
    let debounceTimer = null;

    function escapeHtml(str) {
        const div = document.createElement("div");
        div.textContent = str ?? "";
        return div.innerHTML;
    }
    function formatCurrency(n) {
        return new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 2 }).format(n || 0);
    }
    function showBanner(type, msg) {
        const b = document.getElementById("banner");
        b.className = `banner show ${type}`;
        b.textContent = msg;
    }
    function clearBanner() {
        document.getElementById("banner").classList.remove("show");
    }

    // ---- Product search ----
    const productSearch = document.getElementById("productSearch");
    const productGrid = document.getElementById("productGrid");

    productSearch.addEventListener("input", () => {
        clearTimeout(debounceTimer);
        const q = productSearch.value.trim();
        if (!q) {
            productGrid.innerHTML = `<div class="empty-state">Start typing to search products…</div>`;
            return;
        }
        debounceTimer = setTimeout(() => runProductSearch(q), 250);
    });

    async function runProductSearch(q) {
        try {
            const results = await ApiClient.request(`/pos/products/search?q=${encodeURIComponent(q)}`);
            if (!results.length) {
                productGrid.innerHTML = `<div class="empty-state">No products found for "${escapeHtml(q)}".</div>`;
                return;
            }
            productGrid.innerHTML = results
                .map((p) => {
                    const outOfStock = p.stockQty <= 0;
                    return `
          <div class="product-card ${outOfStock ? "disabled" : ""}" data-id="${p.productVariantId}"
               data-name="${escapeHtml(p.productName)}" data-variant="${escapeHtml(p.variantLabel || "")}"
               data-price="${p.sellingPrice}" data-stock="${p.stockQty}">
            <div class="pname">${escapeHtml(p.productName)}</div>
            <div class="pvariant">${escapeHtml(p.variantLabel || p.sku || "")}</div>
            <div class="pprice">${formatCurrency(p.sellingPrice)}</div>
            <div class="pstock ${outOfStock ? "out" : ""}">${outOfStock ? "Out of stock" : p.stockQty + " in stock"}</div>
          </div>`;
                })
                .join("");
        } catch (err) {
            productGrid.innerHTML = `<div class="empty-state">Search failed — ${escapeHtml(err.message)}</div>`;
        }
    }

    productGrid.addEventListener("click", (e) => {
        const card = e.target.closest(".product-card");
        if (!card || card.classList.contains("disabled")) return;
        addToCart({
            productVariantId: card.dataset.id,
            name: card.dataset.name,
            variantLabel: card.dataset.variant,
            unitPrice: parseFloat(card.dataset.price),
            stockQty: parseFloat(card.dataset.stock),
        });
    });

    function addToCart(item) {
        const existing = cart.find((c) => c.productVariantId === item.productVariantId);
        if (existing) {
            if (existing.quantity + 1 > item.stockQty) {
                showBanner("error", "Not enough stock for another unit of this item.");
                return;
            }
            existing.quantity += 1;
        } else {
            cart.push({ ...item, quantity: 1 });
        }
        clearBanner();
        renderCart();
    }

    function changeQty(id, delta) {
        const item = cart.find((c) => c.productVariantId === id);
        if (!item) return;
        const newQty = item.quantity + delta;
        if (newQty <= 0) {
            cart = cart.filter((c) => c.productVariantId !== id);
        } else if (newQty > item.stockQty) {
            showBanner("error", "Not enough stock available.");
            return;
        } else {
            item.quantity = newQty;
        }
        renderCart();
    }

    function removeFromCart(id) {
        cart = cart.filter((c) => c.productVariantId !== id);
        renderCart();
    }

    const cartItemsEl = document.getElementById("cartItems");

    function renderCart() {
        if (!cart.length) {
            cartItemsEl.innerHTML = `<div class="cart-empty">Cart is empty — add products from the left.</div>`;
        } else {
            cartItemsEl.innerHTML = cart
                .map(
                    (c) => `
        <div class="cart-item">
          <div>
            <div class="ci-name">${escapeHtml(c.name)}</div>
            <div class="ci-sub">${escapeHtml(c.variantLabel || "")} • ${formatCurrency(c.unitPrice)} each</div>
          </div>
          <div class="ci-qty">
            <span class="qty-btn" data-action="dec" data-id="${c.productVariantId}">−</span>
            <span>${c.quantity}</span>
            <span class="qty-btn" data-action="inc" data-id="${c.productVariantId}">+</span>
          </div>
          <div class="ci-total">${formatCurrency(c.unitPrice * c.quantity)}</div>
          <span class="ci-remove" data-action="remove" data-id="${c.productVariantId}">✕</span>
        </div>`
                )
                .join("");
        }
        recalcTotals();
    }

    cartItemsEl.addEventListener("click", (e) => {
        const btn = e.target.closest("[data-action]");
        if (!btn) return;
        const id = btn.dataset.id;
        if (btn.dataset.action === "inc") changeQty(id, 1);
        else if (btn.dataset.action === "dec") changeQty(id, -1);
        else if (btn.dataset.action === "remove") removeFromCart(id);
    });

    // ---- Totals ----
    const discountInput = document.getElementById("discountInput");
    const taxInput = document.getElementById("taxInput");
    const tenderedInput = document.getElementById("tenderedInput");

    function subtotal() {
        return cart.reduce((sum, c) => sum + c.unitPrice * c.quantity, 0);
    }

    function recalcTotals() {
        const sub = subtotal();
        const discount = parseFloat(discountInput.value) || 0;
        const tax = parseFloat(taxInput.value) || 0;
        const total = Math.max(sub - discount + tax, 0);

        document.getElementById("subtotalDisplay").textContent = formatCurrency(sub);
        document.getElementById("totalDisplay").textContent = formatCurrency(total);

        if (selectedPaymentMethod === "CASH") {
            const tendered = parseFloat(tenderedInput.value) || 0;
            document.getElementById("changeDisplay").textContent = formatCurrency(Math.max(tendered - total, 0));
        }
    }

    discountInput.addEventListener("input", recalcTotals);
    taxInput.addEventListener("input", recalcTotals);
    tenderedInput.addEventListener("input", recalcTotals);

    // ---- Customer picker ----
    const customerSearchInput = document.getElementById("customerSearch");
    const customerSuggestions = document.getElementById("customerSuggestions");

    customerSearchInput.addEventListener("input", () => {
        clearTimeout(debounceTimer);
        const q = customerSearchInput.value.trim();
        manualCustomerMobile = /^[0-9+][0-9\s-]{6,}$/.test(q) ? q : "";
        if (!q) { customerSuggestions.classList.remove("show"); return; }
        debounceTimer = setTimeout(() => runCustomerSearch(q), 250);
    });

    async function runCustomerSearch(q) {
        try {
            const results = await ApiClient.request(`/pos/customers/search?q=${encodeURIComponent(q)}`);
            if (!results.length) { customerSuggestions.classList.remove("show"); return; }
            customerSuggestions.innerHTML = results
                .map(
                    (c) => `<div class="customer-suggestion-item" data-id="${c.customerId}" data-name="${escapeHtml(c.fullName)}" data-mobile="${escapeHtml(c.mobile || "")}">
            ${escapeHtml(c.fullName)} ${c.mobile ? `— ${escapeHtml(c.mobile)}` : ""}
          </div>`
                )
                .join("");
            customerSuggestions.classList.add("show");
        } catch {
            customerSuggestions.classList.remove("show");
        }
    }

    customerSuggestions.addEventListener("click", (e) => {
        const item = e.target.closest(".customer-suggestion-item");
        if (!item) return;
        selectedCustomer = { customerId: item.dataset.id, fullName: item.dataset.name, mobile: item.dataset.mobile };
        showSelectedCustomer();
        customerSuggestions.classList.remove("show");
        customerSearchInput.value = "";
    });

    function showSelectedCustomer() {
        document.getElementById("selectedCustomerLabel").textContent =
            `${selectedCustomer.fullName}${selectedCustomer.mobile ? " — " + selectedCustomer.mobile : ""}`;
        document.getElementById("selectedCustomerChip").style.display = "flex";
        customerSearchInput.style.display = "none";
    }

    document.getElementById("clearCustomerBtn").addEventListener("click", () => {
        selectedCustomer = null;
        document.getElementById("selectedCustomerChip").style.display = "none";
        customerSearchInput.style.display = "block";
        customerSearchInput.value = "";
    });

    // ---- Payment methods ----
    async function loadPaymentMethods() {
        try {
            paymentMethods = await ApiClient.request("/pos/payment-methods");
            const el = document.getElementById("paymentMethods");
            el.innerHTML = paymentMethods
                .map((pm) => `<div class="pm-btn" data-code="${pm.code}"><span class="pm-icon">${pm.icon || ""}</span>${escapeHtml(pm.displayName)}</div>`)
                .join("");
            if (paymentMethods.length) selectPaymentMethod(paymentMethods[0].code);
        } catch (err) {
            showBanner("error", "Could not load payment methods.");
        }
    }

    function selectPaymentMethod(code) {
        selectedPaymentMethod = code;
        document.querySelectorAll(".pm-btn").forEach((b) => b.classList.toggle("active", b.dataset.code === code));
        const isCash = code === "CASH";
        document.getElementById("tenderedRow").style.display = isCash ? "flex" : "none";
        document.getElementById("changeRow").style.display = isCash ? "flex" : "none";
        recalcTotals();
    }

    document.getElementById("paymentMethods").addEventListener("click", (e) => {
        const btn = e.target.closest(".pm-btn");
        if (btn) selectPaymentMethod(btn.dataset.code);
    });

    // ---- Complete sale ----
    const completeSaleBtn = document.getElementById("completeSaleBtn");

    completeSaleBtn.addEventListener("click", async () => {
        clearBanner();
        if (!cart.length) { showBanner("error", "Add at least one item to the cart."); return; }
        if (!selectedPaymentMethod) { showBanner("error", "Select a payment method."); return; }

        const sub = subtotal();
        const discount = parseFloat(discountInput.value) || 0;
        const tax = parseFloat(taxInput.value) || 0;
        const total = Math.max(sub - discount + tax, 0);
        const tendered = selectedPaymentMethod === "CASH" ? parseFloat(tenderedInput.value) || 0 : null;

        if (selectedPaymentMethod === "CASH" && tendered < total) {
            showBanner("error", "Amount tendered is less than the total due.");
            return;
        }

        completeSaleBtn.disabled = true;
        completeSaleBtn.classList.add("loading");

        try {
            const payload = {
                customerId: selectedCustomer ? selectedCustomer.customerId : null,
                newCustomerName: null,
                newCustomerMobile: selectedCustomer ? null : (manualCustomerMobile || null),
                items: cart.map((c) => ({ productVariantId: c.productVariantId, quantity: c.quantity })),
                discountAmount: discount,
                taxAmount: tax,
                paymentMethodCode: selectedPaymentMethod,
                amountTendered: tendered,
            };

            const result = await ApiClient.request("/pos/sales", { method: "POST", body: payload });
            showReceipt(result, cart, total);
            resetSaleState();
        } catch (err) {
            showBanner("error", err.message || "Could not complete the sale.");
        } finally {
            completeSaleBtn.disabled = false;
            completeSaleBtn.classList.remove("loading");
        }
    });

    function resetSaleState() {
        cart = [];
        selectedCustomer = null;
        manualCustomerMobile = "";
        discountInput.value = 0;
        taxInput.value = 0;
        tenderedInput.value = "";
        document.getElementById("selectedCustomerChip").style.display = "none";
        customerSearchInput.style.display = "block";
        customerSearchInput.value = "";
        renderCart();
    }

    // ---- Receipt modal ----
    function showReceipt(result, cartSnapshot, total) {
        document.getElementById("receiptInvoiceNumber").textContent = result.invoiceNumber;
        document.getElementById("receiptLines").innerHTML = cartSnapshot
            .map((c) => `<div class="receipt-line"><span>${escapeHtml(c.name)} × ${c.quantity}</span><span>${formatCurrency(c.unitPrice * c.quantity)}</span></div>`)
            .join("");
        document.getElementById("receiptTotal").textContent = formatCurrency(result.totalAmount);
        document.getElementById("receiptModal").classList.add("show");
    }

    document.getElementById("newSaleAfterBtn").addEventListener("click", () => {
        document.getElementById("receiptModal").classList.remove("show");
        productSearch.value = "";
        productGrid.innerHTML = `<div class="empty-state">Start typing to search products…</div>`;
    });

    document.getElementById("printReceiptBtn").addEventListener("click", () => window.print());

    document.getElementById("logoutTrigger").addEventListener("click", async () => {
        await ApiClient.logout();
        window.location.href = "login.html";
    });

    loadPaymentMethods();
})();
