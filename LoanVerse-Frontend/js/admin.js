// Admin Portal controller (RBAC guarded: Admin only)
let currentSession = null;
let employeesCache = [];
let productsCache = [];
let allAppsCache = [];

const TAB_TITLES = {
    overview: 'Overview',
    decisions: 'Pending Decisions',
    applications: 'All Applications',
    employees: 'Employees',
    products: 'Loan Products',
    overdue: 'Overdue EMIs',
    support: 'Support & Feedback'
};

document.addEventListener('DOMContentLoaded', async () => {
    currentSession = await Auth.requireRole(['Admin']);
    if (!currentSession) return;

    document.getElementById('sidebarUserName').textContent = currentSession.fullName || 'Administrator';
    document.getElementById('sidebarUserEmail').textContent = currentSession.email || '';
    document.getElementById('userAvatar').textContent = UI.getInitials(currentSession.fullName);

    setupNavigation();
    setupModal();
    setupFiltersAndButtons();
    setupAdminNotifForm();

    document.getElementById('logoutBtn').addEventListener('click', () => Auth.logout());
    document.getElementById('refreshAdminBtn').addEventListener('click', refreshAll);

    await refreshAll();
});

async function refreshAll() {
    await Promise.all([loadDashboard(), loadPendingDecisions(), loadAllApplications(), loadEmployees(), loadProducts()]);
    loadOverdue();
    loadSupportAndFeedback();
}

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
    document.getElementById('topbarTitle').textContent = TAB_TITLES[tabName] || 'Admin';

    if (tabName === 'decisions') loadPendingDecisions();
    if (tabName === 'applications') loadAllApplications();
    if (tabName === 'employees') loadEmployees();
    if (tabName === 'products') loadProducts();
    if (tabName === 'overdue') loadOverdue();
    if (tabName === 'support') loadSupportAndFeedback();
}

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

function setupFiltersAndButtons() {
    document.getElementById('appStatusFilter').addEventListener('change', loadAllApplications);
    document.getElementById('empRoleFilter').addEventListener('change', loadEmployees);
    document.getElementById('addEmployeeBtn').addEventListener('click', () => openEmployeeModal(null));
    document.getElementById('addProductBtn').addEventListener('click', () => openProductModal(null));
}

/* Dashboard KPIs */
async function loadDashboard() {
    try {
        const d = await API.get('/api/Admin/dashboard');
        document.getElementById('kpiCustomers').textContent = String(d.totalCustomers);
        document.getElementById('kpiTotalApps').textContent = String(d.totalLoanApplications);
        document.getElementById('kpiPending').textContent = String(d.pendingApplications);
        document.getElementById('kpiAwaiting').textContent = String(d.awaitingAdminDecisionCount);
        document.getElementById('kpiApproved').textContent = String(d.approvedApplications);
        document.getElementById('kpiRejected').textContent = String(d.rejectedApplications);
        document.getElementById('kpiDisbursed').textContent = UI.formatCurrency(d.totalDisbursedAmount);
        document.getElementById('kpiOfficers').textContent = String(d.activeLoanOfficers);
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Pending Decisions */
async function loadPendingDecisions() {
    try {
        const list = await API.get('/api/Admin/applications/pending');
        renderDecisionTable('overviewDecisionsTable', list.slice(0, 5));
        renderDecisionTable('decisionsTable', list);
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function renderDecisionTable(containerId, list) {
    const el = document.getElementById(containerId);
    if (list.length === 0) {
        el.innerHTML = `<div class="empty-state"><h4>No pending decisions</h4><p>All officer-recommended applications have been processed.</p></div>`;
        return;
    }

    const rows = list
        .map((a) => {
            const cibil = a.kycAndCibil && a.kycAndCibil.cibilScore
                ? `<strong class="num">${a.kycAndCibil.cibilScore}</strong> ${UI.statusBadge(a.kycAndCibil.riskCategory || '')}`
                : '—';
            return `<tr>
                <td><strong>${UI.escapeHtml(a.customerName)}</strong></td>
                <td>${UI.escapeHtml(a.productName)}</td>
                <td class="num">${UI.formatCurrency(a.requestedAmount)}</td>
                <td>${cibil}</td>
                <td>${UI.statusBadge(a.status)}</td>
                <td><div class="actions-cell">
                    <button type="button" class="btn btn-success btn-sm" data-approve-id="${a.applicationId}">Approve</button>
                    <button type="button" class="btn btn-danger btn-sm" data-reject-id="${a.applicationId}">Reject</button>
                </div></td>
            </tr>`;
        })
        .join('');

    el.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Product</th><th>Requested</th><th>CIBIL</th><th>Recommendation</th><th>Decision</th></tr></thead><tbody>${rows}</tbody></table>`;

    el.querySelectorAll('[data-approve-id]').forEach((b) => b.addEventListener('click', () => openApproveModal(Number(b.dataset.approveId))));
    el.querySelectorAll('[data-reject-id]').forEach((b) => b.addEventListener('click', () => openRejectModal(Number(b.dataset.rejectId))));
}

/* All Applications */
async function loadAllApplications() {
    try {
        const status = document.getElementById('appStatusFilter').value;
        const url = status ? `/api/Admin/applications?status=${encodeURIComponent(status)}` : '/api/Admin/applications';
        allAppsCache = await API.get(url);
        if (!status) populateAdminNotifSelect();

        const el = document.getElementById('allAppsTable');
        if (allAppsCache.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No matching applications</h4></div>`;
            return;
        }

        const rows = allAppsCache
            .map((a) => {
                const btns = [];
                if (['Submitted', 'Assigned', 'UnderReview', 'KycVerified'].includes(a.status)) {
                    btns.push(`<button type="button" class="btn btn-outline btn-sm" data-assign-id="${a.applicationId}">Assign</button>`);
                }
                if (['RecommendedForApproval', 'RecommendedForRejection'].includes(a.status)) {
                    btns.push(`<button type="button" class="btn btn-success btn-sm" data-approve-id="${a.applicationId}">Approve</button>`);
                    btns.push(`<button type="button" class="btn btn-danger btn-sm" data-reject-id="${a.applicationId}">Reject</button>`);
                }
                if (a.status === 'OfferAccepted') {
                    btns.push(`<button type="button" class="btn btn-primary btn-sm" data-disburse-id="${a.applicationId}">Disburse</button>`);
                }
                if (['Disbursed', 'Closed'].includes(a.status)) {
                    btns.push(`<button type="button" class="btn btn-outline btn-sm" data-view-disb="${a.applicationId}">Payout / EMI</button>`);
                }

                return `<tr>
                    <td><strong>${UI.escapeHtml(a.customerName)}</strong></td>
                    <td>${UI.escapeHtml(a.productName)}</td>
                    <td class="num">${UI.formatCurrency(a.requestedAmount)}</td>
                    <td class="num">${a.sanctionedLoanAmount ? UI.formatCurrency(a.sanctionedLoanAmount) : '—'}</td>
                    <td>${UI.escapeHtml(a.assignedOfficerName || 'Unassigned')}</td>
                    <td>${UI.statusBadge(a.status)}</td>
                    <td><div class="actions-cell">${btns.join('') || '<span class="text-muted">—</span>'}</div></td>
                </tr>`;
            })
            .join('');

        el.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Product</th><th>Requested</th><th>Sanctioned</th><th>Officer</th><th>Status</th><th>Actions</th></tr></thead><tbody>${rows}</tbody></table>`;

        el.querySelectorAll('[data-assign-id]').forEach((b) => b.addEventListener('click', () => openAssignOfficerModal(Number(b.dataset.assignId))));
        el.querySelectorAll('[data-approve-id]').forEach((b) => b.addEventListener('click', () => openApproveModal(Number(b.dataset.approveId))));
        el.querySelectorAll('[data-reject-id]').forEach((b) => b.addEventListener('click', () => openRejectModal(Number(b.dataset.rejectId))));
        el.querySelectorAll('[data-disburse-id]').forEach((b) => b.addEventListener('click', () => openDisburseModal(Number(b.dataset.disburseId))));
        el.querySelectorAll('[data-view-disb]').forEach((b) => b.addEventListener('click', () => viewDisbursementInfo(Number(b.dataset.viewDisb))));
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function populateAdminNotifSelect() {
    const sel = document.getElementById('adminNotifAppId');
    if (!sel) return;
    if (allAppsCache.length === 0) {
        sel.innerHTML = '<option value="">No applications available</option>';
        return;
    }
    sel.innerHTML = allAppsCache
        .map((a) => `<option value="${a.applicationId}">${UI.escapeHtml(a.customerName)} — ${UI.escapeHtml(a.productName)} (${UI.escapeHtml(a.status)})</option>`)
        .join('');
}

function openAssignOfficerModal(appId) {
    const app = allAppsCache.find((a) => a.applicationId === appId);
    const titleLabel = app ? `${app.customerName} (${app.productName})` : 'Loan Application';
    const activeOfficers = employeesCache.filter((e) => e.role === 'LoanOfficer' && e.accountStatus === 'Active');
    if (activeOfficers.length === 0) {
        UI.toast('No active loan officers available. Create or activate one first.', 'warning');
        return;
    }

    const opts = activeOfficers
        .map((o) => `<option value="${o.employeeId}">${UI.escapeHtml(o.fullName)} (${UI.escapeHtml(o.email)})</option>`)
        .join('');

    openModal(
        `Assign Loan Officer — ${titleLabel}`,
        `<div id="assignAlert" class="alert hidden"></div>
        <div class="form-group">
            <label class="form-label">Select Active Loan Officer</label>
            <select class="form-control" id="assignOfficerSelect">${opts}</select>
        </div>`,
        `<button type="button" class="btn btn-outline" id="assignCancelBtn">Cancel</button>
         <button type="button" class="btn btn-primary" id="assignConfirmBtn">Assign Officer</button>`
    );

    document.getElementById('assignCancelBtn').addEventListener('click', closeModal);
    document.getElementById('assignConfirmBtn').addEventListener('click', async (e) => {
        UI.setButtonLoading(e.currentTarget, true, 'Assigning...');
        try {
            await API.patch(`/api/Admin/applications/${appId}/assign-officer`, {
                officerId: Number(document.getElementById('assignOfficerSelect').value)
            });
            UI.toast('Loan officer assigned successfully.', 'success');
            closeModal();
            await refreshAll();
        } catch (err) {
            UI.showAlert(document.getElementById('assignAlert'), err.message, 'danger');
            UI.setButtonLoading(e.currentTarget, false);
        }
    });
}

function openApproveModal(appId) {
    const app = allAppsCache.find((a) => a.applicationId === appId);
    const defaultAmt = app ? app.requestedAmount : 0;

    openModal(
        app ? `Approve Loan — ${app.customerName}` : 'Approve Loan Application',
        `<div id="approveAlert" class="alert hidden"></div>
        ${app ? `<div class="detail-grid mb-4">
            <div class="detail-item"><span>Customer</span><strong>${UI.escapeHtml(app.customerName)}</strong></div>
            <div class="detail-item"><span>Requested Amount</span><strong class="num">${UI.formatCurrency(app.requestedAmount)}</strong></div>
        </div>` : ''}
        <div class="form-group">
            <label class="form-label">Sanctioned Loan Amount (₹) *</label>
            <input class="form-control num" type="number" id="sanctionAmount" value="${defaultAmt}" required />
            <div class="form-hint">Must be within product limits and cannot exceed requested amount.</div>
        </div>
        <div class="form-group">
            <label class="form-label">Approval Remarks (Optional)</label>
            <textarea class="form-control" id="approveRemarks" maxlength="500"></textarea>
        </div>`,
        `<button type="button" class="btn btn-outline" id="apprCancelBtn">Cancel</button>
         <button type="button" class="btn btn-success" id="apprConfirmBtn">Confirm Approval</button>`
    );

    document.getElementById('apprCancelBtn').addEventListener('click', closeModal);
    document.getElementById('apprConfirmBtn').addEventListener('click', async (e) => {
        UI.setButtonLoading(e.currentTarget, true, 'Approving...');
        try {
            await API.post(`/api/LoanApproval/${appId}/approve`, {
                sanctionedLoanAmount: Number(document.getElementById('sanctionAmount').value),
                remarks: document.getElementById('approveRemarks').value.trim() || null
            });
            UI.toast('Loan approved! Awaiting customer acceptance.', 'success');
            closeModal();
            await refreshAll();
        } catch (err) {
            UI.showAlert(document.getElementById('approveAlert'), err.message, 'danger');
            UI.setButtonLoading(e.currentTarget, false);
        }
    });
}

function openRejectModal(appId) {
    const app = allAppsCache.find((a) => a.applicationId === appId);
    openModal(
        app ? `Reject Loan — ${app.customerName}` : 'Reject Loan Application',
        `<div id="rejectAlert" class="alert hidden"></div>
        <div class="form-group">
            <label class="form-label">Rejection Reason / Remarks</label>
            <textarea class="form-control" id="rejectRemarks" maxlength="500" placeholder="Optional reason for rejection"></textarea>
        </div>`,
        `<button type="button" class="btn btn-outline" id="rejCancelBtn">Cancel</button>
         <button type="button" class="btn btn-danger" id="rejConfirmBtn">Confirm Rejection</button>`
    );

    document.getElementById('rejCancelBtn').addEventListener('click', closeModal);
    document.getElementById('rejConfirmBtn').addEventListener('click', async (e) => {
        UI.setButtonLoading(e.currentTarget, true, 'Rejecting...');
        try {
            await API.post(`/api/LoanApproval/${appId}/reject`, {
                remarks: document.getElementById('rejectRemarks').value.trim() || null
            });
            UI.toast('Loan application rejected.', 'success');
            closeModal();
            await refreshAll();
        } catch (err) {
            UI.showAlert(document.getElementById('rejectAlert'), err.message, 'danger');
            UI.setButtonLoading(e.currentTarget, false);
        }
    });
}

function openDisburseModal(appId) {
    const app = allAppsCache.find((a) => a.applicationId === appId);
    openModal(
        app ? `Initiate Disbursement — ${app.customerName}` : 'Initiate Disbursement',
        `<div id="disbAlert" class="alert hidden"></div>
        <div class="alert alert-info">Customer accepted the sanctioned offer of <strong>${app ? UI.formatCurrency(app.sanctionedLoanAmount) : ''}</strong>. Confirm payment mode to disburse and auto-generate the EMI schedule.</div>
        <div class="form-group">
            <label class="form-label">Payment Mode</label>
            <select class="form-control" id="disbPaymentMode">
                <option value="NEFT">NEFT</option>
                <option value="RTGS">RTGS</option>
                <option value="IMPS">IMPS</option>
                <option value="BankTransfer">BankTransfer</option>
            </select>
        </div>`,
        `<button type="button" class="btn btn-outline" id="disbCancelBtn">Cancel</button>
         <button type="button" class="btn btn-primary" id="disbConfirmBtn">Disburse Funds</button>`
    );

    document.getElementById('disbCancelBtn').addEventListener('click', closeModal);
    document.getElementById('disbConfirmBtn').addEventListener('click', async (e) => {
        UI.setButtonLoading(e.currentTarget, true, 'Disbursing...');
        try {
            const res = await API.post(`/api/Disbursement/${appId}`, {
                paymentMode: document.getElementById('disbPaymentMode').value
            });
            UI.toast(`Disbursed! Ref: ${res.transactionReference}`, 'success', 5000);
            closeModal();
            await refreshAll();
        } catch (err) {
            UI.showAlert(document.getElementById('disbAlert'), err.message, 'danger');
            UI.setButtonLoading(e.currentTarget, false);
        }
    });
}

async function viewDisbursementInfo(appId) {
    try {
        const [disb, schedule] = await Promise.all([
            API.get(`/api/Disbursement/${appId}/status`),
            API.get(`/api/Repayment/${appId}/schedule`)
        ]);

        const rows = schedule
            .slice(0, 6)
            .map(
                (s) => `<tr>
                <td class="num">#${s.installmentNumber}</td>
                <td>${UI.formatDate(s.dueDate)}</td>
                <td class="num">${UI.formatCurrency(s.emiAmount)}</td>
                <td class="num">${UI.formatCurrency(s.remainingBalance)}</td>
                <td>${UI.statusBadge(s.status)}</td>
            </tr>`
            )
            .join('');

        const app = allAppsCache.find((a) => a.applicationId === appId);
        openModal(
            app ? `Disbursement & EMI — ${app.customerName} (${app.productName})` : 'Disbursement & EMI',
            `<div class="detail-grid mb-4">
                <div class="detail-item"><span>Transaction Ref</span><strong>${UI.escapeHtml(disb.transactionReference)}</strong></div>
                <div class="detail-item"><span>Payment Mode</span><strong>${UI.escapeHtml(disb.paymentMode)}</strong></div>
                <div class="detail-item"><span>Disbursed Amount</span><strong class="num text-success">${UI.formatCurrency(disb.disbursedAmount)}</strong></div>
                <div class="detail-item"><span>Disbursed At</span><strong>${UI.formatDateTime(disb.disbursedAt)}</strong></div>
            </div>
            <h4 class="mb-2" style="font-size:0.9rem;">EMI Schedule Preview (first ${Math.min(6, schedule.length)} of ${schedule.length})</h4>
            <div class="table-wrap"><table class="table"><thead><tr><th>#</th><th>Due Date</th><th>EMI</th><th>Balance</th><th>Status</th></tr></thead><tbody>${rows}</tbody></table></div>`,
            `<button type="button" class="btn btn-outline" id="vdCloseBtn">Close</button>`,
            true
        );
        document.getElementById('vdCloseBtn').addEventListener('click', closeModal);
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Employees */
async function loadEmployees() {
    try {
        const role = document.getElementById('empRoleFilter').value;
        const url = role ? `/api/Admin/employees?role=${encodeURIComponent(role)}` : '/api/Admin/employees';
        employeesCache = await API.get(url);

        const el = document.getElementById('employeesTable');
        if (employeesCache.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No employees found</h4></div>`;
            return;
        }

        const rows = employeesCache
            .map(
                (emp) => `<tr>
                <td><strong>${UI.escapeHtml(emp.fullName)}</strong></td>
                <td>${UI.escapeHtml(emp.email)}</td>
                <td>${UI.statusBadge(emp.role)}</td>
                <td>${UI.statusBadge(emp.accountStatus)}</td>
                <td><div class="actions-cell">
                    <button type="button" class="btn btn-outline btn-sm" data-edit-emp="${emp.employeeId}">Edit</button>
                    <button type="button" class="btn ${emp.accountStatus === 'Active' ? 'btn-danger' : 'btn-success'} btn-sm"
                        data-toggle-emp="${emp.employeeId}"
                        data-emp-name="${UI.escapeHtml(emp.fullName)}"
                        data-next-status="${emp.accountStatus === 'Active' ? 'Inactive' : 'Active'}">
                        ${emp.accountStatus === 'Active' ? 'Deactivate' : 'Activate'}
                    </button>
                </div></td>
            </tr>`
            )
            .join('');

        el.innerHTML = `<table class="table"><thead><tr><th>Full Name</th><th>Email</th><th>Role</th><th>Status</th><th>Actions</th></tr></thead><tbody>${rows}</tbody></table>`;

        el.querySelectorAll('[data-edit-emp]').forEach((b) =>
            b.addEventListener('click', () => openEmployeeModal(employeesCache.find((x) => x.employeeId === Number(b.dataset.editEmp))))
        );
        el.querySelectorAll('[data-toggle-emp]').forEach((b) =>
            b.addEventListener('click', async () => {
                try {
                    await API.patch(`/api/Admin/employees/${b.dataset.toggleEmp}/status`, { accountStatus: b.dataset.nextStatus });
                    UI.toast(`${b.dataset.empName} set to ${b.dataset.nextStatus}.`, 'success');
                    await Promise.all([loadEmployees(), loadDashboard()]);
                } catch (err) {
                    UI.toast(err.message, 'error');
                }
            })
        );
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function openEmployeeModal(emp) {
    const isEdit = Boolean(emp);
    openModal(
        isEdit ? `Edit Employee — ${emp.fullName}` : 'Create Employee',
        `<div id="empAlert" class="alert hidden"></div>
        <form id="empForm" novalidate>
            <div class="form-row">
                <div class="form-group"><label class="form-label">Full Name *</label><input class="form-control" name="fullName" value="${isEdit ? UI.escapeHtml(emp.fullName) : ''}" required /></div>
                <div class="form-group"><label class="form-label">Role *</label>
                    <select class="form-control" name="role">
                        <option value="LoanOfficer" ${!isEdit || emp.role === 'LoanOfficer' ? 'selected' : ''}>LoanOfficer</option>
                        <option value="Admin" ${isEdit && emp.role === 'Admin' ? 'selected' : ''}>Admin</option>
                    </select>
                </div>
            </div>
            <div class="form-group"><label class="form-label">Email *</label><input class="form-control" type="email" name="email" value="${isEdit ? UI.escapeHtml(emp.email) : ''}" required /></div>
            ${!isEdit ? `<div class="form-group"><label class="form-label">Password *</label><input class="form-control" type="password" name="password" placeholder="Min 8 chars, upper, lower, digit, special" required /></div>` : ''}
        </form>`,
        `<button type="button" class="btn btn-outline" id="empCancelBtn">Cancel</button>
         <button type="button" class="btn btn-primary" id="empSaveBtn">${isEdit ? 'Save Changes' : 'Create Employee'}</button>`
    );

    document.getElementById('empCancelBtn').addEventListener('click', closeModal);
    document.getElementById('empSaveBtn').addEventListener('click', async (e) => {
        const form = document.getElementById('empForm');
        const alertBox = document.getElementById('empAlert');
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);
        UI.setButtonLoading(e.currentTarget, true, 'Saving...');

        try {
            if (isEdit) {
                await API.put(`/api/Admin/employees/${emp.employeeId}`, {
                    fullName: form.fullName.value.trim(),
                    email: form.email.value.trim(),
                    role: form.role.value
                });
                UI.toast('Employee updated.', 'success');
            } else {
                await API.post('/api/Admin/employees', {
                    fullName: form.fullName.value.trim(),
                    email: form.email.value.trim(),
                    role: form.role.value,
                    password: form.password.value,
                    accountStatus: 'Active'
                });
                UI.toast('Employee created.', 'success');
            }
            closeModal();
            await Promise.all([loadEmployees(), loadDashboard()]);
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(e.currentTarget, false);
        }
    });
}

/* Loan Products */
async function loadProducts() {
    try {
        productsCache = await API.get('/api/LoanProduct');
        const el = document.getElementById('productsTable');

        const rows = productsCache
            .map(
                (p) => `<tr>
                <td><strong>${UI.escapeHtml(p.productName)}</strong></td>
                <td class="num">${Number(p.interestRate).toFixed(2)}%</td>
                <td class="num">${UI.formatCurrency(p.minimumAmount)}</td>
                <td class="num">${UI.formatCurrency(p.maximumAmount)}</td>
                <td>${UI.statusBadge(p.isActive ? 'Active' : 'Inactive')}</td>
                <td><div class="actions-cell">
                    <button type="button" class="btn btn-outline btn-sm" data-edit-prod="${p.productId}">Edit</button>
                    <button type="button" class="btn ${p.isActive ? 'btn-danger' : 'btn-success'} btn-sm"
                        data-toggle-prod="${p.productId}"
                        data-prod-name="${UI.escapeHtml(p.productName)}"
                        data-next-active="${!p.isActive}">
                        ${p.isActive ? 'Deactivate' : 'Activate'}
                    </button>
                </div></td>
            </tr>`
            )
            .join('');

        el.innerHTML = `<table class="table"><thead><tr><th>Product</th><th>Rate</th><th>Min Amount</th><th>Max Amount</th><th>Status</th><th>Actions</th></tr></thead><tbody>${rows}</tbody></table>`;

        el.querySelectorAll('[data-edit-prod]').forEach((b) =>
            b.addEventListener('click', () => openProductModal(productsCache.find((x) => x.productId === Number(b.dataset.editProd))))
        );
        el.querySelectorAll('[data-toggle-prod]').forEach((b) =>
            b.addEventListener('click', async () => {
                try {
                    const isActive = b.dataset.nextActive === 'true';
                    await API.patch(`/api/LoanProduct/${b.dataset.toggleProd}/status`, { isActive });
                    UI.toast(`"${b.dataset.prodName}" ${isActive ? 'activated' : 'deactivated'}.`, 'success');
                    await loadProducts();
                } catch (err) {
                    UI.toast(err.message, 'error');
                }
            })
        );
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function openProductModal(prod) {
    const isEdit = Boolean(prod);
    openModal(
        isEdit ? `Edit Product — ${prod.productName}` : 'Create Loan Product',
        `<div id="prodAlert" class="alert hidden"></div>
        <form id="prodForm" novalidate>
            <div class="form-group"><label class="form-label">Product Name *</label><input class="form-control" name="productName" value="${isEdit ? UI.escapeHtml(prod.productName) : ''}" required /></div>
            <div class="form-group"><label class="form-label">Interest Rate (% p.a.) *</label><input class="form-control num" type="number" step="0.01" name="interestRate" value="${isEdit ? prod.interestRate : ''}" required /></div>
            <div class="form-row">
                <div class="form-group"><label class="form-label">Min Amount (₹) *</label><input class="form-control num" type="number" name="minimumAmount" value="${isEdit ? prod.minimumAmount : ''}" required /></div>
                <div class="form-group"><label class="form-label">Max Amount (₹) *</label><input class="form-control num" type="number" name="maximumAmount" value="${isEdit ? prod.maximumAmount : ''}" required /></div>
            </div>
        </form>`,
        `<button type="button" class="btn btn-outline" id="prodCancelBtn">Cancel</button>
         <button type="button" class="btn btn-primary" id="prodSaveBtn">${isEdit ? 'Save Changes' : 'Create Product'}</button>`
    );

    document.getElementById('prodCancelBtn').addEventListener('click', closeModal);
    document.getElementById('prodSaveBtn').addEventListener('click', async (e) => {
        const form = document.getElementById('prodForm');
        const alertBox = document.getElementById('prodAlert');
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);
        UI.setButtonLoading(e.currentTarget, true, 'Saving...');

        const payload = {
            productName: form.productName.value.trim(),
            interestRate: Number(form.interestRate.value),
            minimumAmount: Number(form.minimumAmount.value),
            maximumAmount: Number(form.maximumAmount.value)
        };

        try {
            if (isEdit) {
                await API.put(`/api/LoanProduct/${prod.productId}`, payload);
                UI.toast('Product updated.', 'success');
            } else {
                await API.post('/api/LoanProduct', { ...payload, isActive: true });
                UI.toast('Product created.', 'success');
            }
            closeModal();
            await loadProducts();
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
            UI.setButtonLoading(e.currentTarget, false);
        }
    });
}

/* Overdue */
async function loadOverdue() {
    try {
        const list = await API.get('/api/Repayment/overdue');
        const el = document.getElementById('adminOverdueTable');
        if (list.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No overdue EMIs</h4></div>`;
            return;
        }
        el.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Product</th><th>Inst.</th><th>Due Date</th><th>EMI</th><th>Days Late</th></tr></thead><tbody>
            ${list
                .map(
                    (o) => `<tr>
                <td><strong>${UI.escapeHtml(o.customerName)}</strong></td>
                <td>${UI.escapeHtml(o.productName)}</td>
                <td class="num">${o.installmentNumber}</td>
                <td>${UI.formatDate(o.dueDate)}</td>
                <td class="num">${UI.formatCurrency(o.emiAmount)}</td>
                <td><span class="badge badge-danger">${o.daysOverdue} days</span></td>
            </tr>`
                )
                .join('')}
        </tbody></table>`;
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

/* Support & Feedback */
async function loadSupportAndFeedback() {
    try {
        const [tickets, feedbacks] = await Promise.all([
            API.get('/api/ContactUs'),
            API.get('/api/Feedback')
        ]);

        const sEl = document.getElementById('adminSupportTable');
        if (tickets.length === 0) {
            sEl.innerHTML = `<div class="empty-state"><h4>No support tickets</h4></div>`;
        } else {
            sEl.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Issue</th><th>Status</th><th>Update</th></tr></thead><tbody>
                ${tickets
                    .map(
                        (c) => `<tr>
                    <td><strong>${UI.escapeHtml(c.customerName)}</strong></td>
                    <td><strong>${UI.escapeHtml(c.subject)}</strong><div class="text-muted" style="font-size:0.78rem;">${UI.escapeHtml(c.description)}</div></td>
                    <td>${UI.statusBadge(c.status)}</td>
                    <td>
                        <select class="form-control" style="padding:0.35rem 0.5rem; font-size:0.8rem; width:125px;" data-admin-ticket="${c.contactId}">
                            ${['Open', 'InProgress', 'Resolved', 'Closed']
                                .map((s) => `<option value="${s}" ${s === c.status ? 'selected' : ''}>${s}</option>`)
                                .join('')}
                        </select>
                    </td>
                </tr>`
                    )
                    .join('')}
            </tbody></table>`;

            sEl.querySelectorAll('[data-admin-ticket]').forEach((sel) =>
                sel.addEventListener('change', async () => {
                    try {
                        await API.patch(`/api/ContactUs/${sel.dataset.adminTicket}/status`, { status: sel.value });
                        UI.toast(`Support ticket updated to ${sel.value}.`, 'success');
                        await loadSupportAndFeedback();
                    } catch (err) {
                        UI.toast(err.message, 'error');
                    }
                })
            );
        }

        const fEl = document.getElementById('adminFeedbackTable');
        if (feedbacks.length === 0) {
            fEl.innerHTML = `<div class="empty-state"><h4>No feedback entries</h4></div>`;
        } else {
            fEl.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Suggestion</th><th>Action</th></tr></thead><tbody>
                ${feedbacks
                    .map(
                        (f) => `<tr>
                    <td><strong>${UI.escapeHtml(f.customerName)}</strong></td>
                    <td>${UI.escapeHtml(f.suggestion)}</td>
                    <td><button type="button" class="btn btn-danger btn-sm" data-admin-del-fb="${f.feedbackId}">Delete</button></td>
                </tr>`
                    )
                    .join('')}
            </tbody></table>`;

            fEl.querySelectorAll('[data-admin-del-fb]').forEach((b) =>
                b.addEventListener('click', async () => {
                    if (!confirm('Delete this feedback entry?')) return;
                    try {
                        await API.del(`/api/Feedback/${b.dataset.adminDelFb}`);
                        UI.toast('Feedback deleted.', 'success');
                        await loadSupportAndFeedback();
                    } catch (err) {
                        UI.toast(err.message, 'error');
                    }
                })
            );
        }
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function setupAdminNotifForm() {
    const form = document.getElementById('adminNotifForm');
    const alertBox = document.getElementById('adminNotifAlert');
    const btn = document.getElementById('adminNotifBtn');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.setButtonLoading(btn, true, 'Sending...');
        try {
            await API.post('/api/Notification', {
                applicationId: Number(document.getElementById('adminNotifAppId').value),
                notificationMessage: document.getElementById('adminNotifMsg').value.trim()
            });
            UI.toast('Notification sent.', 'success');
            form.reset();
        } catch (err) {
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });
}
