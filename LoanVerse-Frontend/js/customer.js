// Customer Portal controller (RBAC guarded: Customer only)
let currentSession = null;
let productsCache = [];
let applicationsCache = [];

const TAB_TITLES = {
    overview: 'Overview',
    products: 'Loan Products',
    apply: 'Apply for Loan',
    applications: 'My Applications',
    repayments: 'Repayments & EMI',
    notifications: 'Notifications',
    support: 'Support Requests',
    feedback: 'Feedback',
    profile: 'My Profile'
};

document.addEventListener('DOMContentLoaded', async () => {
    currentSession = await Auth.requireRole(['Customer']);
    if (!currentSession) return;

    document.getElementById('sidebarUserName').textContent = currentSession.fullName || 'Customer';
    document.getElementById('sidebarUserEmail').textContent = currentSession.email || '';
    document.getElementById('userAvatar').textContent = UI.getInitials(currentSession.fullName);

    setupNavigation();
    setupModal();
    setupApplyForm();
    setupRepaymentControls();
    setupSupportForm();
    setupFeedbackForm();
    setupProfileForm();

    document.getElementById('logoutBtn').addEventListener('click', () => Auth.logout());
    document.getElementById('refreshAppsBtn').addEventListener('click', loadApplications);
    document.getElementById('markAllReadBtn').addEventListener('click', markAllNotificationsRead);

    await Promise.all([loadProducts(), loadApplications(), loadNotifications()]);
    loadProfile();
    loadSupport();
    loadFeedback();
});

function setupNavigation() {
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');
    const closeMenu = () => {
        sidebar.classList.remove('open');
        overlay.classList.remove('open');
    };

    document.getElementById('mobileMenuBtn').addEventListener('click', () => {
        sidebar.classList.toggle('open');
        overlay.classList.toggle('open');
    });
    overlay.addEventListener('click', closeMenu);

    document.querySelectorAll('[data-tab]').forEach((btn) => {
        btn.addEventListener('click', () => {
            switchTab(btn.dataset.tab);
            closeMenu();
        });
    });

    document.querySelectorAll('[data-goto-tab]').forEach((btn) => {
        btn.addEventListener('click', () => switchTab(btn.dataset.gotoTab));
    });
}

function switchTab(tabName) {
    document.querySelectorAll('[data-tab]').forEach((b) => b.classList.toggle('active', b.dataset.tab === tabName));
    document.querySelectorAll('.tab-pane').forEach((p) => p.classList.toggle('active', p.id === `tab-${tabName}`));
    document.getElementById('topbarTitle').textContent = TAB_TITLES[tabName] || 'Dashboard';

    if (tabName === 'repayments') loadRepaymentPanel();
    if (tabName === 'notifications') loadNotifications();
    if (tabName === 'support') loadSupport();
    if (tabName === 'feedback') loadFeedback();
    if (tabName === 'profile') loadProfile();
}

/* Modal Helpers */
function setupModal() {
    const backdrop = document.getElementById('modalBackdrop');
    document.getElementById('modalCloseBtn').addEventListener('click', closeModal);
    backdrop.addEventListener('click', (e) => {
        if (e.target === backdrop) closeModal();
    });
}

function openModal(title, bodyHtml, footerHtml = '', isLarge = false) {
    document.getElementById('modalTitle').textContent = title;
    document.getElementById('modalBody').innerHTML = bodyHtml;
    document.getElementById('modalFooter').innerHTML = footerHtml;
    document.getElementById('modalBox').classList.toggle('modal-lg', isLarge);
    document.getElementById('modalBackdrop').classList.remove('hidden');
}

function closeModal() {
    document.getElementById('modalBackdrop').classList.add('hidden');
}

/* Products */
async function loadProducts() {
    try {
        productsCache = await API.get('/api/LoanProduct/available');
        const grid = document.getElementById('customerProductsGrid');
        const select = document.getElementById('applyProduct');

        if (productsCache.length === 0) {
            grid.innerHTML = `<div class="card"><div class="empty-state"><h4>No loan products available right now</h4></div></div>`;
            select.innerHTML = '<option value="">No active products</option>';
            return;
        }

        grid.innerHTML = productsCache
            .map(
                (p) => `
            <div class="product-card">
                <span class="badge badge-success" style="width: fit-content;">Available</span>
                <h3 class="mt-2" style="font-size: 1.15rem;">${UI.escapeHtml(p.productName)}</h3>
                <div class="product-rate num">${Number(p.interestRate).toFixed(2)}%</div>
                <div class="text-muted" style="font-size: 0.8rem;">per annum</div>
                <div class="product-meta">
                    <div>Min: <strong class="num">${UI.formatCurrency(p.minimumAmount)}</strong></div>
                    <div>Max: <strong class="num">${UI.formatCurrency(p.maximumAmount)}</strong></div>
                </div>
                <button type="button" class="btn btn-primary btn-sm" style="margin-top: auto;" data-apply-product="${p.productId}">
                    Apply for ${UI.escapeHtml(p.productName)}
                </button>
            </div>`
            )
            .join('');

        grid.querySelectorAll('[data-apply-product]').forEach((btn) => {
            btn.addEventListener('click', () => {
                select.value = btn.dataset.applyProduct;
                updateApplyProductHint();
                switchTab('apply');
            });
        });

        select.innerHTML = productsCache
            .map((p) => `<option value="${p.productId}">${UI.escapeHtml(p.productName)} (${Number(p.interestRate).toFixed(2)}% p.a.)</option>`)
            .join('');
        updateApplyProductHint();
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function updateApplyProductHint() {
    const product = productsCache.find((p) => p.productId === Number(document.getElementById('applyProduct').value));
    const hint = document.getElementById('applyProductHint');
    if (!product) {
        hint.textContent = 'Select a product to view interest rate and limits.';
        return;
    }
    hint.textContent = `Rate: ${Number(product.interestRate).toFixed(2)}% p.a. | Allowed amount: ${UI.formatCurrency(product.minimumAmount)} – ${UI.formatCurrency(product.maximumAmount)}`;
    const amtInput = document.getElementById('applyAmount');
    if (!amtInput.value) amtInput.value = product.minimumAmount;
    updateApplyEmiPreview();
}

async function updateApplyEmiPreview() {
    const product = productsCache.find((p) => p.productId === Number(document.getElementById('applyProduct').value));
    const amount = Number(document.getElementById('applyAmount').value);
    const tenure = Number(document.getElementById('applyTenure').value);
    const preview = document.getElementById('applyEmiPreview');

    if (!product || amount <= 0 || tenure <= 0 || tenure > 360) {
        preview.textContent = '—';
        return;
    }
    try {
        const res = await API.post(
            '/api/LoanApplication/calculate-emi',
            { principalAmount: amount, annualInterestRate: product.interestRate, tenureMonths: tenure },
            { auth: false }
        );
        preview.textContent = `${UI.formatCurrency(res.monthlyEmi)} / mo`;
    } catch {
        preview.textContent = '—';
    }
}

function setupApplyForm() {
    const form = document.getElementById('applyForm');
    const alertBox = document.getElementById('applyAlert');
    const btn = document.getElementById('applySubmitBtn');

    document.getElementById('applyProduct').addEventListener('change', updateApplyProductHint);
    document.getElementById('applyAmount').addEventListener('input', updateApplyEmiPreview);
    document.getElementById('applyTenure').addEventListener('input', updateApplyEmiPreview);

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        const payload = {
            customerId: currentSession.customerId,
            productId: Number(document.getElementById('applyProduct').value),
            requestedAmount: Number(document.getElementById('applyAmount').value),
            tenureMonths: Number(document.getElementById('applyTenure').value),
            monthlyIncome: Number(document.getElementById('applyIncome').value),
            loanPurpose: document.getElementById('applyPurpose').value.trim()
        };

        UI.setButtonLoading(btn, true, 'Submitting...');
        try {
            const created = await API.post('/api/LoanApplication', payload);
            UI.toast(`${created.productName} application submitted!`, 'success');
            form.reset();
            updateApplyProductHint();
            await loadApplications();
            switchTab('applications');
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });
}

/* Applications */
async function loadApplications() {
    try {
        applicationsCache = await API.get(`/api/LoanApplication/customer/${currentSession.customerId}`);

        const disbursedApps = applicationsCache.filter((a) => ['Disbursed', 'Closed'].includes(a.status));
        const totalOutstanding = applicationsCache
            .filter((a) => a.status === 'Disbursed')
            .reduce((sum, a) => sum + Number(a.outstandingAmount || 0), 0);

        document.getElementById('kpiTotalApps').textContent = String(applicationsCache.length);
        document.getElementById('kpiDisbursed').textContent = String(disbursedApps.filter((a) => a.status === 'Disbursed').length);
        document.getElementById('kpiOutstanding').textContent = UI.formatCurrency(totalOutstanding);

        renderApplicationsTable('overviewAppsTable', applicationsCache.slice(0, 5), true);
        renderApplicationsTable('applicationsTable', applicationsCache, false);
        populateLoanSelects();
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function populateLoanSelects() {
    const repaySelect = document.getElementById('repayLoanSelect');
    const supportSelect = document.getElementById('supportAppId');

    const repayable = applicationsCache.filter((a) => ['Disbursed', 'Closed'].includes(a.status));
    if (repayable.length === 0) {
        repaySelect.innerHTML = '<option value="">No disbursed loans yet</option>';
        document.getElementById('openPayModalBtn').disabled = true;
    } else {
        const prev = repaySelect.value;
        repaySelect.innerHTML = repayable
            .map((a) => `<option value="${a.applicationId}">${UI.escapeHtml(a.productName)} (${UI.escapeHtml(a.status)} · Bal: ${UI.formatCurrency(a.outstandingAmount)})</option>`)
            .join('');
        if (prev && repayable.some((a) => String(a.applicationId) === prev)) {
            repaySelect.value = prev;
        }
    }

    if (applicationsCache.length === 0) {
        supportSelect.innerHTML = '<option value="">Submit a loan application first</option>';
    } else {
        supportSelect.innerHTML = applicationsCache
            .map((a) => `<option value="${a.applicationId}">${UI.escapeHtml(a.productName)} (${UI.escapeHtml(a.status)})</option>`)
            .join('');
    }
}

function renderApplicationsTable(containerId, apps, compact) {
    const el = document.getElementById(containerId);
    if (!apps || apps.length === 0) {
        el.innerHTML = `<div class="empty-state"><h4>No loan applications yet</h4><p>Click "Apply for Loan" to submit your first application.</p></div>`;
        return;
    }

    const rows = apps
        .map((a) => {
            const actionBtns = [];
            actionBtns.push(`<button type="button" class="btn btn-outline btn-sm" data-view-app="${a.applicationId}">Details</button>`);
            if (!compact && a.status === 'Submitted') {
                actionBtns.push(`<button type="button" class="btn btn-outline btn-sm" data-edit-app="${a.applicationId}">Edit</button>`);
            }
            if (!compact && ['Submitted', 'Assigned', 'UnderReview'].includes(a.status)) {
                actionBtns.push(`<button type="button" class="btn btn-danger btn-sm" data-cancel-app="${a.applicationId}">Cancel</button>`);
            }
            if (a.status === 'Approved') {
                actionBtns.push(`<button type="button" class="btn btn-success btn-sm" data-decision-app="${a.applicationId}">Review Offer</button>`);
            }
            if (['Disbursed', 'Closed'].includes(a.status)) {
                actionBtns.push(`<button type="button" class="btn btn-primary btn-sm" data-repay-app="${a.applicationId}">EMIs</button>`);
            }

            return `
            <tr>
                <td><strong>${UI.escapeHtml(a.productName)}</strong></td>
                <td class="num">${UI.formatCurrency(a.requestedAmount)}</td>
                <td class="num">${a.sanctionedLoanAmount ? UI.formatCurrency(a.sanctionedLoanAmount) : '—'}</td>
                <td class="num">${a.emiAmount ? UI.formatCurrency(a.emiAmount) : '—'}</td>
                <td>${UI.statusBadge(a.status)}</td>
                <td><div class="actions-cell">${actionBtns.join('')}</div></td>
            </tr>`;
        })
        .join('');

    el.innerHTML = `
        <table class="table">
            <thead>
                <tr>
                    <th>Product</th><th>Requested</th><th>Sanctioned</th><th>EMI</th><th>Status</th><th>Actions</th>
                </tr>
            </thead>
            <tbody>${rows}</tbody>
        </table>`;

    el.querySelectorAll('[data-view-app]').forEach((b) => b.addEventListener('click', () => viewAppDetails(Number(b.dataset.viewApp))));
    el.querySelectorAll('[data-edit-app]').forEach((b) => b.addEventListener('click', () => openEditAppModal(Number(b.dataset.editApp))));
    el.querySelectorAll('[data-cancel-app]').forEach((b) => b.addEventListener('click', () => cancelApp(Number(b.dataset.cancelApp))));
    el.querySelectorAll('[data-decision-app]').forEach((b) => b.addEventListener('click', () => openDecisionModal(Number(b.dataset.decisionApp))));
    el.querySelectorAll('[data-repay-app]').forEach((b) =>
        b.addEventListener('click', () => {
            document.getElementById('repayLoanSelect').value = b.dataset.repayApp;
            switchTab('repayments');
        })
    );
}

async function viewAppDetails(appId) {
    const app = applicationsCache.find((a) => a.applicationId === appId);
    if (!app) return;

    let kycHtml = '<span class="text-muted">Not started</span>';
    let cibilHtml = '<span class="text-muted">Not checked</span>';

    try {
        const kyc = await API.get(`/api/Kyc/application/${appId}/status`);
        kycHtml = `${UI.statusBadge(kyc.kycStatus)} ${kyc.aadhaarMasked ? `<span class="text-muted">(${UI.escapeHtml(kyc.aadhaarMasked)})</span>` : ''}`;
    } catch { /* ignore */ }

    try {
        const cibil = await API.get(`/api/Cibil/application/${appId}`);
        cibilHtml = cibil.cibilScore
            ? `<strong class="num">${cibil.cibilScore}</strong> ${UI.statusBadge(cibil.riskCategory || '')}`
            : '<span class="text-muted">Not checked</span>';
    } catch { /* 404 expected if not checked yet */ }

    openModal(
        `${app.productName} Application Details`,
        `
        <div class="detail-grid">
            <div class="detail-item"><span>Product</span><strong>${UI.escapeHtml(app.productName)} (${Number(app.interestRate).toFixed(2)}%)</strong></div>
            <div class="detail-item"><span>Status</span><strong>${UI.statusBadge(app.status)}</strong></div>
            <div class="detail-item"><span>Requested Amount</span><strong class="num">${UI.formatCurrency(app.requestedAmount)}</strong></div>
            <div class="detail-item"><span>Sanctioned Amount</span><strong class="num">${app.sanctionedLoanAmount ? UI.formatCurrency(app.sanctionedLoanAmount) : '—'}</strong></div>
            <div class="detail-item"><span>Tenure</span><strong>${app.tenureMonths} months</strong></div>
            <div class="detail-item"><span>Estimated / Final EMI</span><strong class="num">${UI.formatCurrency(app.emiAmount)}</strong></div>
            <div class="detail-item"><span>Monthly Income</span><strong class="num">${UI.formatCurrency(app.monthlyIncome)}</strong></div>
            <div class="detail-item"><span>Assigned Officer</span><strong>${UI.escapeHtml(app.assignedOfficerName || 'Pending assignment')}</strong></div>
            <div class="detail-item"><span>KYC Status</span><strong>${kycHtml}</strong></div>
            <div class="detail-item"><span>CIBIL Score</span><strong>${cibilHtml}</strong></div>
            <div class="detail-item"><span>Outstanding Balance</span><strong class="num">${app.outstandingAmount !== null ? UI.formatCurrency(app.outstandingAmount) : '—'}</strong></div>
            <div class="detail-item"><span>Next EMI Date</span><strong>${UI.formatDate(app.nextEmiDate)}</strong></div>
        </div>
        <div class="detail-item mt-4"><span>Purpose</span><strong>${UI.escapeHtml(app.loanPurpose)}</strong></div>`,
        `<button type="button" class="btn btn-outline" id="closeAppDetailBtn">Close</button>`,
        true
    );
    document.getElementById('closeAppDetailBtn').addEventListener('click', closeModal);
}

function openEditAppModal(appId) {
    const app = applicationsCache.find((a) => a.applicationId === appId);
    if (!app) return;

    const options = productsCache
        .map((p) => `<option value="${p.productId}" ${p.productId === app.productId ? 'selected' : ''}>${UI.escapeHtml(p.productName)} (${Number(p.interestRate).toFixed(2)}%)</option>`)
        .join('');

    openModal(
        `Edit ${app.productName} Application`,
        `<div id="editAppAlert" class="alert hidden"></div>
        <form id="editAppForm" novalidate>
            <div class="form-group"><label class="form-label">Product</label><select class="form-control" name="productId">${options}</select></div>
            <div class="form-row">
                <div class="form-group"><label class="form-label">Requested Amount (₹)</label><input class="form-control num" type="number" name="requestedAmount" value="${app.requestedAmount}" required /></div>
                <div class="form-group"><label class="form-label">Tenure (Months)</label><input class="form-control num" type="number" name="tenureMonths" value="${app.tenureMonths}" required /></div>
            </div>
            <div class="form-group"><label class="form-label">Monthly Income (₹)</label><input class="form-control num" type="number" name="monthlyIncome" value="${app.monthlyIncome}" required /></div>
            <div class="form-group"><label class="form-label">Purpose</label><textarea class="form-control" name="loanPurpose" required>${UI.escapeHtml(app.loanPurpose)}</textarea></div>
        </form>`,
        `<button type="button" class="btn btn-outline" id="editCancelBtn">Cancel</button>
         <button type="button" class="btn btn-primary" id="editSaveBtn">Save Changes</button>`
    );

    document.getElementById('editCancelBtn').addEventListener('click', closeModal);
    document.getElementById('editSaveBtn').addEventListener('click', async () => {
        const form = document.getElementById('editAppForm');
        const alertBox = document.getElementById('editAppAlert');
        const btn = document.getElementById('editSaveBtn');
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        const payload = {
            productId: Number(form.productId.value),
            requestedAmount: Number(form.requestedAmount.value),
            tenureMonths: Number(form.tenureMonths.value),
            monthlyIncome: Number(form.monthlyIncome.value),
            loanPurpose: form.loanPurpose.value.trim()
        };

        UI.setButtonLoading(btn, true, 'Saving...');
        try {
            await API.put(`/api/LoanApplication/${appId}`, payload);
            UI.toast('Application updated successfully.', 'success');
            closeModal();
            await loadApplications();
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(btn, false);
        }
    });
}

async function cancelApp(appId) {
    const app = applicationsCache.find((a) => a.applicationId === appId);
    const label = app ? app.productName : 'this loan';
    if (!confirm(`Cancel your ${label} application? This cannot be undone.`)) return;
    try {
        await API.patch(`/api/LoanApplication/${appId}/cancel`);
        UI.toast(`${label} application cancelled.`, 'success');
        await loadApplications();
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

async function openDecisionModal(appId) {
    try {
        const info = await API.get(`/api/LoanApproval/${appId}`);
        openModal(
            `Loan Offer — ${info.productName}`,
            `<div id="decisionAlert" class="alert hidden"></div>
            <div class="alert alert-success">Congratulations! Your loan application has been approved. Please review the sanctioned terms below.</div>
            <div class="detail-grid mb-4">
                <div class="detail-item"><span>Requested Amount</span><strong class="num">${UI.formatCurrency(info.requestedAmount)}</strong></div>
                <div class="detail-item"><span>Sanctioned Amount</span><strong class="num text-success">${UI.formatCurrency(info.sanctionedLoanAmount)}</strong></div>
                <div class="detail-item"><span>Interest Rate</span><strong>${Number(info.interestRate).toFixed(2)}% p.a.</strong></div>
                <div class="detail-item"><span>Monthly EMI</span><strong class="num">${UI.formatCurrency(info.emiAmount)}</strong></div>
            </div>
            <div class="form-group">
                <label class="form-label" for="decisionRemarks">Remarks (Optional)</label>
                <textarea class="form-control" id="decisionRemarks" maxlength="500" placeholder="Optional note regarding your decision"></textarea>
            </div>`,
            `<button type="button" class="btn btn-danger" id="rejectOfferBtn">Reject Offer</button>
             <button type="button" class="btn btn-success" id="acceptOfferBtn">Accept Offer</button>`
        );

        const submitDecision = async (decision, btn) => {
            const alertBox = document.getElementById('decisionAlert');
            UI.showAlert(alertBox, '');
            UI.setButtonLoading(btn, true, 'Submitting...');
            try {
                await API.post(`/api/LoanApproval/${appId}/customer-decision`, {
                    decision,
                    remarks: document.getElementById('decisionRemarks').value.trim() || null
                });
                UI.toast(`Offer ${decision === 'Accept' ? 'accepted' : 'rejected'} successfully.`, 'success');
                closeModal();
                await loadApplications();
            } catch (err) {
                UI.showAlert(alertBox, err.message, 'danger');
                UI.setButtonLoading(btn, false);
            }
        };

        document.getElementById('acceptOfferBtn').addEventListener('click', (e) => submitDecision('Accept', e.currentTarget));
        document.getElementById('rejectOfferBtn').addEventListener('click', (e) => submitDecision('Reject', e.currentTarget));
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Repayments */
let activeLoanOutstanding = null;

function setupRepaymentControls() {
    document.getElementById('repayLoanSelect').addEventListener('change', loadRepaymentPanel);
    document.getElementById('openPayModalBtn').addEventListener('click', openRepaymentModal);
}

async function loadRepaymentPanel() {
    const appId = Number(document.getElementById('repayLoanSelect').value);
    const panel = document.getElementById('repaymentContent');
    const payBtn = document.getElementById('openPayModalBtn');

    if (!appId) {
        payBtn.disabled = true;
        panel.innerHTML = `<div class="card"><div class="empty-state"><h4>No disbursed loans yet</h4><p>Once Admin disburses your accepted loan offer, your EMI schedule will appear here.</p></div></div>`;
        return;
    }

    panel.innerHTML = `<div class="card"><div class="empty-state"><span class="spinner spinner-dark"></span><p class="mt-2">Loading schedule &amp; history...</p></div></div>`;

    try {
        const [outstanding, schedule, history] = await Promise.all([
            API.get(`/api/Repayment/${appId}/outstanding`),
            API.get(`/api/Repayment/${appId}/schedule`),
            API.get(`/api/Repayment/${appId}/history`)
        ]);

        activeLoanOutstanding = outstanding;
        payBtn.disabled = outstanding.applicationStatus !== 'Disbursed' || Number(outstanding.outstandingAmount) <= 0;

        const scheduleRows = schedule
            .map(
                (s) => `
            <tr>
                <td class="num">#${s.installmentNumber}</td>
                <td>${UI.formatDate(s.dueDate)}</td>
                <td class="num"><strong>${UI.formatCurrency(s.emiAmount)}</strong></td>
                <td class="num">${UI.formatCurrency(s.principalComponent)}</td>
                <td class="num">${UI.formatCurrency(s.interestComponent)}</td>
                <td class="num">${UI.formatCurrency(s.remainingBalance)}</td>
                <td>${UI.statusBadge(s.status)}${s.daysOverdue > 0 ? ` <span class="text-danger" style="font-size:0.74rem;">(${s.daysOverdue}d late)</span>` : ''}</td>
                <td>${s.paidDate ? UI.formatDate(s.paidDate) : '—'}</td>
            </tr>`
            )
            .join('');

        const historyRows =
            history.length === 0
                ? '<div class="empty-state"><h4>No payments recorded yet</h4></div>'
                : `<table class="table"><thead><tr><th>Date</th><th>Amount Paid</th><th>Balance After</th><th>Status</th></tr></thead><tbody>
                    ${history
                        .map(
                            (r) => `<tr>
                        <td>${UI.formatDate(r.repaymentDate)}</td>
                        <td class="num text-success"><strong>${UI.formatCurrency(r.repaymentAmount)}</strong></td>
                        <td class="num">${UI.formatCurrency(r.outstandingAmount)}</td>
                        <td>${UI.statusBadge(r.applicationStatus)}</td>
                    </tr>`
                        )
                        .join('')}
                   </tbody></table>`;

        panel.innerHTML = `
            <div class="kpi-grid">
                <div class="kpi-card"><div class="kpi-label">Sanctioned Amount</div><div class="kpi-value">${UI.formatCurrency(outstanding.sanctionedLoanAmount)}</div></div>
                <div class="kpi-card"><div class="kpi-label">Total Paid</div><div class="kpi-value text-success">${UI.formatCurrency(outstanding.totalPaidAmount)}</div></div>
                <div class="kpi-card"><div class="kpi-label">Outstanding Balance</div><div class="kpi-value">${UI.formatCurrency(outstanding.outstandingAmount)}</div><div class="kpi-sub">Status: ${UI.escapeHtml(outstanding.applicationStatus)}</div></div>
                <div class="kpi-card"><div class="kpi-label">Next EMI Due</div><div class="kpi-value" style="font-size:1.25rem;">${UI.formatDate(outstanding.nextEmiDate)}</div><div class="kpi-sub">${outstanding.paidInstallments} paid / ${outstanding.remainingInstallments} left</div></div>
            </div>

            <div class="card mb-4">
                <div class="card-header"><div class="card-title">EMI Amortization Schedule</div></div>
                <div class="table-wrap">
                    <table class="table">
                        <thead><tr><th>#</th><th>Due Date</th><th>EMI</th><th>Principal</th><th>Interest</th><th>Balance</th><th>Status</th><th>Paid On</th></tr></thead>
                        <tbody>${scheduleRows}</tbody>
                    </table>
                </div>
            </div>

            <div class="card">
                <div class="card-header"><div class="card-title">Repayment History</div></div>
                <div class="table-wrap">${historyRows}</div>
            </div>`;
    } catch (err) {
        panel.innerHTML = `<div class="alert alert-danger">${UI.escapeHtml(err.message)}</div>`;
    }
}

function openRepaymentModal() {
    if (!activeLoanOutstanding) return;
    const defaultAmount = Math.min(
        Number(activeLoanOutstanding.emiAmount || activeLoanOutstanding.outstandingAmount),
        Number(activeLoanOutstanding.outstandingAmount)
    );

    openModal(
        `Make Repayment — ${activeLoanOutstanding.productName}`,
        `<div id="payAlert" class="alert hidden"></div>
        <div class="detail-grid mb-4">
            <div class="detail-item"><span>Current Balance</span><strong class="num">${UI.formatCurrency(activeLoanOutstanding.outstandingAmount)}</strong></div>
            <div class="detail-item"><span>Regular EMI</span><strong class="num">${UI.formatCurrency(activeLoanOutstanding.emiAmount)}</strong></div>
        </div>
        <form id="payForm" novalidate>
            <div class="form-group">
                <label class="form-label" for="payAmount">Repayment Amount (₹) *</label>
                <input class="form-control num" type="number" id="payAmount" name="repaymentAmount" step="0.01" value="${defaultAmount.toFixed(2)}" required />
                <div class="form-hint">Enter up to ${UI.formatCurrency(activeLoanOutstanding.outstandingAmount)} (paying full balance closes the loan).</div>
            </div>
            <div class="form-group">
                <label class="form-label" for="payDate">Payment Date</label>
                <input class="form-control" type="date" id="payDate" name="repaymentDate" value="${new Date().toISOString().split('T')[0]}" />
            </div>
        </form>`,
        `<button type="button" class="btn btn-outline" id="payCancelBtn">Cancel</button>
         <button type="button" class="btn btn-success" id="paySubmitBtn">Confirm Mock Payment</button>`
    );

    document.getElementById('payCancelBtn').addEventListener('click', closeModal);
    document.getElementById('paySubmitBtn').addEventListener('click', async () => {
        const form = document.getElementById('payForm');
        const alertBox = document.getElementById('payAlert');
        const btn = document.getElementById('paySubmitBtn');
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        UI.setButtonLoading(btn, true, 'Processing...');
        try {
            const res = await API.post('/api/Repayment', {
                applicationId: activeLoanOutstanding.applicationId,
                repaymentAmount: Number(document.getElementById('payAmount').value),
                repaymentDate: document.getElementById('payDate').value || null
            });
            UI.toast(
                res.applicationStatus === 'Closed'
                    ? 'Payment received! Congratulations — your loan is now CLOSED.'
                    : `Payment recorded! New balance: ${UI.formatCurrency(res.outstandingAmount)}`,
                'success',
                5000
            );
            closeModal();
            await loadApplications();
            await loadRepaymentPanel();
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(btn, false);
        }
    });
}

/* Notifications */
async function loadNotifications() {
    try {
        const list = await API.get(`/api/Notification/customer/${currentSession.customerId}`);
        const unreadCount = list.filter((n) => !n.isRead).length;

        const badge = document.getElementById('unreadBadge');
        badge.textContent = String(unreadCount);
        badge.classList.toggle('hidden', unreadCount === 0);
        document.getElementById('kpiUnread').textContent = String(unreadCount);

        const el = document.getElementById('notificationsList');
        if (list.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No notifications yet</h4><p>You're all caught up!</p></div>`;
            return;
        }

        el.innerHTML = list
            .map(
                (n) => `
            <div class="notif-item ${n.isRead ? '' : 'unread'}">
                <div>
                    <div style="font-weight: ${n.isRead ? '500' : '700'};">${UI.escapeHtml(n.notificationMessage)}</div>
                    <div class="text-muted" style="font-size: 0.78rem; margin-top: 0.25rem;">
                        ${UI.formatDateTime(n.createdAt)}
                    </div>
                </div>
                ${n.isRead ? '<span class="badge badge-neutral">Read</span>' : `<button type="button" class="btn btn-outline btn-sm" data-mark-read="${n.notificationId}">Mark Read</button>`}
            </div>`
            )
            .join('');

        el.querySelectorAll('[data-mark-read]').forEach((b) =>
            b.addEventListener('click', async () => {
                try {
                    await API.patch(`/api/Notification/${b.dataset.markRead}/read`);
                    await loadNotifications();
                } catch (err) {
                    UI.toast(err.message, 'error');
                }
            })
        );
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

async function markAllNotificationsRead() {
    try {
        const res = await API.patch(`/api/Notification/customer/${currentSession.customerId}/read-all`);
        UI.toast(`Marked ${res.markedReadCount} notification(s) as read.`, 'success');
        await loadNotifications();
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Support */
function setupSupportForm() {
    const form = document.getElementById('supportForm');
    const alertBox = document.getElementById('supportAlert');
    const btn = document.getElementById('supportSubmitBtn');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        UI.setButtonLoading(btn, true, 'Sending...');
        try {
            await API.post('/api/ContactUs', {
                applicationId: Number(document.getElementById('supportAppId').value),
                subject: document.getElementById('supportSubject').value.trim(),
                description: document.getElementById('supportDesc').value.trim()
            });
            UI.toast('Support request submitted.', 'success');
            form.reset();
            await loadSupport();
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });
}

async function loadSupport() {
    try {
        const list = await API.get(`/api/ContactUs/customer/${currentSession.customerId}`);
        const el = document.getElementById('supportTable');
        if (list.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No support requests</h4></div>`;
            return;
        }
        el.innerHTML = `<table class="table"><thead><tr><th>Loan</th><th>Subject</th><th>Status</th></tr></thead><tbody>
            ${list
                .map((c) => {
                    const matchedApp = applicationsCache.find((a) => a.applicationId === c.applicationId);
                    const loanLabel = matchedApp ? matchedApp.productName : 'Loan Application';
                    return `<tr>
                <td>${UI.escapeHtml(loanLabel)}</td>
                <td><strong>${UI.escapeHtml(c.subject)}</strong><div class="text-muted" style="font-size:0.78rem;">${UI.escapeHtml(c.description)}</div></td>
                <td>${UI.statusBadge(c.status)}</td>
            </tr>`;
                })
                .join('')}
        </tbody></table>`;
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Feedback */
function setupFeedbackForm() {
    const form = document.getElementById('feedbackForm');
    const alertBox = document.getElementById('feedbackAlert');
    const btn = document.getElementById('feedbackSubmitBtn');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        UI.setButtonLoading(btn, true, 'Submitting...');
        try {
            await API.post('/api/Feedback', {
                customerId: currentSession.customerId,
                suggestion: document.getElementById('feedbackSuggestion').value.trim()
            });
            UI.toast('Thank you for your feedback!', 'success');
            form.reset();
            await loadFeedback();
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });
}

async function loadFeedback() {
    try {
        const list = await API.get(`/api/Feedback/customer/${currentSession.customerId}`);
        const el = document.getElementById('feedbackTable');
        if (list.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No feedback submitted yet</h4></div>`;
            return;
        }
        el.innerHTML = `<table class="table"><thead><tr><th>Suggestion</th><th>Action</th></tr></thead><tbody>
            ${list
                .map(
                    (f) => `<tr>
                <td>${UI.escapeHtml(f.suggestion)}</td>
                <td><button type="button" class="btn btn-danger btn-sm" data-del-fb="${f.feedbackId}">Delete</button></td>
            </tr>`
                )
                .join('')}
        </tbody></table>`;
        el.querySelectorAll('[data-del-fb]').forEach((b) =>
            b.addEventListener('click', async () => {
                if (!confirm('Delete this feedback entry?')) return;
                try {
                    await API.del(`/api/Feedback/${b.dataset.delFb}`);
                    UI.toast('Feedback deleted.', 'success');
                    await loadFeedback();
                } catch (err) {
                    UI.toast(err.message, 'error');
                }
            })
        );
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Profile */
async function loadProfile() {
    try {
        const p = await API.get(`/api/Customer/${currentSession.customerId}/profile`);
        document.getElementById('profileReadonly').innerHTML = `
            <div class="detail-item"><span>PAN Number</span><strong>${UI.escapeHtml(p.panNumber)}</strong></div>
            <div class="detail-item"><span>Login Email</span><strong>${UI.escapeHtml(p.email || '—')}</strong></div>
            <div class="detail-item"><span>Login Phone</span><strong>${UI.escapeHtml(p.phoneNumber || '—')}</strong></div>
            <div class="detail-item"><span>Customer Since</span><strong>${UI.formatDate(p.customerSince)}</strong></div>
            <div class="detail-item"><span>Account Number</span><strong>${UI.escapeHtml(p.accountNumber || 'Not linked')}</strong></div>`;

        document.getElementById('profFullName').value = p.fullName || '';
        document.getElementById('profDob').value = p.dateOfBirth || '';
        document.getElementById('profEmail').value = p.registeredEmail || '';
        document.getElementById('profMobile').value = p.registeredMobile || '';
        document.getElementById('profAddress').value = p.residentialAddress || '';
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function setupProfileForm() {
    const form = document.getElementById('profileForm');
    const alertBox = document.getElementById('profileAlert');
    const btn = document.getElementById('profileSaveBtn');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        UI.setButtonLoading(btn, true, 'Saving...');
        try {
            const updated = await API.put(`/api/Customer/${currentSession.customerId}`, {
                fullName: document.getElementById('profFullName').value.trim(),
                dateOfBirth: document.getElementById('profDob').value || null,
                registeredEmail: document.getElementById('profEmail').value.trim() || null,
                registeredMobile: document.getElementById('profMobile').value.trim() || null,
                residentialAddress: document.getElementById('profAddress').value.trim() || null
            });
            document.getElementById('sidebarUserName').textContent = updated.fullName;
            document.getElementById('userAvatar').textContent = UI.getInitials(updated.fullName);
            currentSession.fullName = updated.fullName;
            Auth.saveSession(currentSession);
            UI.showAlert(alertBox, 'Profile updated successfully.', 'success');
            UI.toast('Profile saved!', 'success');
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });
}
