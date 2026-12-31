// Landing page logic: session-aware navbar, active loan products, live EMI calculator
document.addEventListener('DOMContentLoaded', () => {
    renderSessionNav();
    loadProducts();
    setupEmiCalculator();
});

function renderSessionNav() {
    const navActions = document.getElementById('navActions');
    const session = Auth.getSession();
    if (!navActions || !session || !session.accessToken) return;

    const dashUrl = Auth.getDashboardUrl(session.role);
    navActions.innerHTML = `
        <a href="${UI.escapeHtml(dashUrl)}" class="btn btn-primary btn-sm">Go to Dashboard</a>
        <button type="button" class="btn btn-outline btn-sm" id="navLogoutBtn">Sign Out</button>
    `;

    document.getElementById('navLogoutBtn')?.addEventListener('click', () => Auth.logout());
}

async function loadProducts() {
    const grid = document.getElementById('productsGrid');
    const statProducts = document.getElementById('statProducts');
    if (!grid) return;

    try {
        const products = await API.get('/api/LoanProduct/available', { auth: false });
        if (statProducts) statProducts.textContent = String(products.length);

        if (!products || products.length === 0) {
            grid.innerHTML = `
                <div class="empty-state" style="grid-column: 1 / -1;">
                    <h4>No active loan products</h4>
                    <p>Please check back later.</p>
                </div>`;
            return;
        }

        grid.innerHTML = products
            .map(
                (p) => `
            <div class="product-card">
                <span class="badge badge-primary" style="width: fit-content;">Active Product</span>
                <h3 class="mt-2" style="font-size: 1.15rem; font-weight: 700;">${UI.escapeHtml(p.productName)}</h3>
                <div class="product-rate num">${Number(p.interestRate).toFixed(2)}%</div>
                <div class="text-muted" style="font-size: 0.8rem;">per annum</div>
                <div class="product-meta">
                    <div>Min Amount: <strong class="num">${UI.formatCurrency(p.minimumAmount)}</strong></div>
                    <div>Max Amount: <strong class="num">${UI.formatCurrency(p.maximumAmount)}</strong></div>
                </div>
                <div style="margin-top: auto; display: flex; gap: 0.5rem;">
                    <a href="register.html" class="btn btn-primary btn-sm" style="flex: 1;">Apply Now</a>
                    <button type="button" class="btn btn-outline btn-sm"
                        data-fill-emi="${Number(p.interestRate)}"
                        data-fill-amount="${Number(p.minimumAmount)}">
                        Estimate
                    </button>
                </div>
            </div>`
            )
            .join('');

        grid.querySelectorAll('[data-fill-emi]').forEach((btn) => {
            btn.addEventListener('click', () => {
                document.getElementById('emiRate').value = btn.dataset.fillEmi;
                document.getElementById('emiPrincipal').value = btn.dataset.fillAmount;
                document.getElementById('emi-calculator')?.scrollIntoView({ behavior: 'smooth' });
                document.getElementById('emiForm')?.dispatchEvent(new Event('submit'));
            });
        });
    } catch (err) {
        grid.innerHTML = `
            <div class="empty-state" style="grid-column: 1 / -1;">
                <h4>Could not load loan products</h4>
                <p>${UI.escapeHtml(err.message)}</p>
            </div>`;
    }
}

function setupEmiCalculator() {
    const form = document.getElementById('emiForm');
    const alertBox = document.getElementById('emiAlert');
    const submitBtn = document.getElementById('emiSubmitBtn');
    if (!form) return;

    const calculate = async () => {
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        const payload = {
            principalAmount: Number(document.getElementById('emiPrincipal').value),
            annualInterestRate: Number(document.getElementById('emiRate').value),
            tenureMonths: Number(document.getElementById('emiTenure').value)
        };

        UI.setButtonLoading(submitBtn, true, 'Calculating...');
        try {
            const res = await API.post('/api/LoanApplication/calculate-emi', payload, { auth: false });
            document.getElementById('emiMonthlyValue').textContent = UI.formatCurrency(res.monthlyEmi);
            document.getElementById('emiInterestValue').textContent = UI.formatCurrency(res.totalInterest);
            document.getElementById('emiTotalValue').textContent = UI.formatCurrency(res.totalPayment);
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(submitBtn, false);
        }
    };

    form.addEventListener('submit', (e) => {
        e.preventDefault();
        calculate();
    });

    // Run once on load to sync display with backend
    calculate();
}
