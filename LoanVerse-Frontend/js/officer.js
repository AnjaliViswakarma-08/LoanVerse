// Loan Officer Portal controller (RBAC guarded: LoanOfficer only)
let currentSession = null;
let assignedCache = [];
let pendingCache = [];

const TAB_TITLES = {
    overview: 'Overview',
    pending: 'Pending Queue',
    assigned: 'My Assigned Loans',
    overdue: 'Overdue EMIs',
    support: 'Support & Alerts'
};

document.addEventListener('DOMContentLoaded', async () => {
    currentSession = await Auth.requireRole(['LoanOfficer']);
    if (!currentSession) return;

    document.getElementById('sidebarUserName').textContent = currentSession.fullName || 'Loan Officer';
    document.getElementById('sidebarUserEmail').textContent = currentSession.email || '';
    document.getElementById('userAvatar').textContent = UI.getInitials(currentSession.fullName);

    setupNavigation();
    setupModal();
    setupSendNotificationForm();

    document.getElementById('logoutBtn').addEventListener('click', () => Auth.logout());
    document.getElementById('refreshAllBtn').addEventListener('click', refreshAll);

    await refreshAll();
});

async function refreshAll() {
    await Promise.all([loadDashboard(), loadPendingQueue(), loadAssigned()]);
    loadOverdue();
    loadSupport();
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
    document.getElementById('topbarTitle').textContent = TAB_TITLES[tabName] || 'Dashboard';

    if (tabName === 'pending') loadPendingQueue();
    if (tabName === 'assigned') loadAssigned();
    if (tabName === 'overdue') loadOverdue();
    if (tabName === 'support') loadSupport();
}

function setupModal() {
    const backdrop = document.getElementById('modalBackdrop');
    document.getElementById('modalCloseBtn').addEventListener('click', closeModal);
    backdrop.addEventListener('click', (e) => {
        if (e.target === backdrop) closeModal();
    });
}

function openModal(title, bodyHtml, footerHtml = '') {
    document.getElementById('modalTitle').textContent = title;
    document.getElementById('modalBody').innerHTML = bodyHtml;
    document.getElementById('modalFooter').innerHTML = footerHtml;
    document.getElementById('modalBackdrop').classList.remove('hidden');
}

function closeModal() {
    document.getElementById('modalBackdrop').classList.add('hidden');
}

async function loadDashboard() {
    try {
        const d = await API.get(`/api/LoanOfficer/${currentSession.employeeId}/dashboard`);
        document.getElementById('kpiTotal').textContent = String(d.totalAssignedApplications);
        document.getElementById('kpiPending').textContent = String(d.pendingReviewCount);
        document.getElementById('kpiRecApprove').textContent = String(d.recommendedForApprovalCount);
        document.getElementById('kpiRecReject').textContent = String(d.recommendedForRejectionCount);
        document.getElementById('kpiApproved').textContent = String(d.approvedCount);
        document.getElementById('kpiRejected').textContent = String(d.rejectedCount);
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

async function loadPendingQueue() {
    try {
        pendingCache = await API.get('/api/LoanOfficer/applications/pending');
        const el = document.getElementById('pendingTable');
        if (pendingCache.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>Queue is clear</h4><p>No pending applications right now.</p></div>`;
            return;
        }

        const rows = pendingCache
            .map((a) => {
                const isMine = a.assignedOfficerId === currentSession.employeeId;
                const canClaim = ['Submitted', 'Assigned'].includes(a.status) && !isMine;
                return `<tr>
                    <td><strong>${UI.escapeHtml(a.customerName)}</strong><div class="text-muted" style="font-size:0.76rem;">PAN: ${UI.escapeHtml(a.customerPanNumber)}</div></td>
                    <td>${UI.escapeHtml(a.productName)}</td>
                    <td class="num">${UI.formatCurrency(a.requestedAmount)}</td>
                    <td>${UI.escapeHtml(a.assignedOfficerName || 'Unassigned')}</td>
                    <td>${UI.statusBadge(a.status)}</td>
                    <td><div class="actions-cell">
                        ${canClaim ? `<button type="button" class="btn btn-primary btn-sm" data-claim-app="${a.applicationId}">Claim</button>` : ''}
                        ${isMine ? `<button type="button" class="btn btn-success btn-sm" data-review-app="${a.applicationId}">Open Review</button>` : ''}
                    </div></td>
                </tr>`;
            })
            .join('');

        el.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Product</th><th>Amount</th><th>Officer</th><th>Status</th><th>Actions</th></tr></thead><tbody>${rows}</tbody></table>`;

        el.querySelectorAll('[data-claim-app]').forEach((b) =>
            b.addEventListener('click', () => claimApplication(Number(b.dataset.claimApp)))
        );
        el.querySelectorAll('[data-review-app]').forEach((b) =>
            b.addEventListener('click', () => openReviewWorkspace(Number(b.dataset.reviewApp)))
        );
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

async function claimApplication(appId) {
    try {
        await API.patch(`/api/LoanOfficer/applications/${appId}/assign`, {
            officerId: currentSession.employeeId
        });
        UI.toast('Application assigned to you.', 'success');
        await refreshAll();
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

async function loadAssigned() {
    try {
        assignedCache = await API.get(`/api/LoanOfficer/${currentSession.employeeId}/applications`);
        renderAssignedTable('overviewAssignedTable', assignedCache.slice(0, 5));
        renderAssignedTable('assignedTable', assignedCache);
        populateNotifAppSelect();
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function populateNotifAppSelect() {
    const sel = document.getElementById('notifAppId');
    if (!sel) return;
    if (assignedCache.length === 0) {
        sel.innerHTML = '<option value="">No assigned loans available</option>';
        return;
    }
    sel.innerHTML = assignedCache
        .map((a) => `<option value="${a.applicationId}">${UI.escapeHtml(a.customerName)} — ${UI.escapeHtml(a.productName)} (${UI.escapeHtml(a.status)})</option>`)
        .join('');
}

function renderAssignedTable(containerId, list) {
    const el = document.getElementById(containerId);
    if (list.length === 0) {
        el.innerHTML = `<div class="empty-state"><h4>No applications assigned to you</h4><p>Claim an application from the Pending Queue to begin.</p></div>`;
        return;
    }

    const rows = list
        .map((a) => {
            const kyc = a.kycAndCibil ? UI.statusBadge(a.kycAndCibil.kycStatus) : UI.statusBadge('Pending');
            const cibil = a.kycAndCibil && a.kycAndCibil.cibilScore
                ? `<strong class="num">${a.kycAndCibil.cibilScore}</strong> ${UI.statusBadge(a.kycAndCibil.riskCategory || '')}`
                : '<span class="text-muted">—</span>';

            return `<tr>
                <td><strong>${UI.escapeHtml(a.customerName)}</strong></td>
                <td>${UI.escapeHtml(a.productName)}</td>
                <td class="num">${UI.formatCurrency(a.requestedAmount)}</td>
                <td>${kyc}</td>
                <td>${cibil}</td>
                <td>${UI.statusBadge(a.status)}</td>
                <td><button type="button" class="btn btn-primary btn-sm" data-open-review="${a.applicationId}">Review</button></td>
            </tr>`;
        })
        .join('');

    el.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Product</th><th>Amount</th><th>KYC</th><th>CIBIL</th><th>Status</th><th>Action</th></tr></thead><tbody>${rows}</tbody></table>`;

    el.querySelectorAll('[data-open-review]').forEach((b) =>
        b.addEventListener('click', () => openReviewWorkspace(Number(b.dataset.openReview)))
    );
}

async function openReviewWorkspace(appId) {
    try {
        const app = await API.get(`/api/LoanOfficer/applications/${appId}`);
        const kc = app.kycAndCibil;
        const canEditWorkflow = ['Assigned', 'UnderReview', 'KycVerified'].includes(app.status);
        const canRecommend =
            ['UnderReview', 'KycVerified'].includes(app.status) &&
            kc &&
            kc.kycStatus === 'Verified' &&
            kc.cibilScore !== null;

        const bodyHtml = `
            <div id="rwAlert" class="alert hidden"></div>
            <div class="detail-grid mb-4">
                <div class="detail-item"><span>Customer</span><strong>${UI.escapeHtml(app.customerName)}</strong></div>
                <div class="detail-item"><span>Registered PAN</span><strong>${UI.escapeHtml(app.customerPanNumber)}</strong></div>
                <div class="detail-item"><span>Product</span><strong>${UI.escapeHtml(app.productName)} (${Number(app.interestRate).toFixed(2)}%)</strong></div>
                <div class="detail-item"><span>Requested / Tenure</span><strong class="num">${UI.formatCurrency(app.requestedAmount)} · ${app.tenureMonths} mo</strong></div>
                <div class="detail-item"><span>Monthly Income</span><strong class="num">${UI.formatCurrency(app.monthlyIncome)}</strong></div>
                <div class="detail-item"><span>Current Status</span><strong>${UI.statusBadge(app.status)}</strong></div>
                <div class="detail-item"><span>KYC Status</span><strong>${kc ? UI.statusBadge(kc.kycStatus) : UI.statusBadge('Pending')}</strong></div>
                <div class="detail-item"><span>CIBIL Score</span><strong>${kc && kc.cibilScore ? `${kc.cibilScore} ${UI.statusBadge(kc.riskCategory || '')}` : 'Not checked'}</strong></div>
            </div>

            ${
                canEditWorkflow
                    ? `
                <div class="card mb-3">
                    <div class="card-header"><div class="card-title">Step 1: Start / Update Review</div></div>
                    <div class="card-body" style="display:flex; gap:0.75rem; align-items:flex-end; flex-wrap:wrap;">
                        <div class="form-group" style="margin:0; flex:1; min-width:220px;">
                            <label class="form-label">Review Remarks</label>
                            <input class="form-control" id="rwReviewRemarks" placeholder="e.g., Documents look consistent" />
                        </div>
                        <button type="button" class="btn btn-outline" id="rwStartReviewBtn" ${!['Assigned', 'UnderReview'].includes(app.status) ? 'disabled' : ''}>Mark Under Review</button>
                    </div>
                </div>

                <div class="card mb-3">
                    <div class="card-header"><div class="card-title">Step 2: Mock KYC Verification</div></div>
                    <div class="card-body">
                        <div class="form-row">
                            <div class="form-group" style="margin:0;">
                                <label class="form-label">PAN Number *</label>
                                <input class="form-control" id="rwKycPan" value="${UI.escapeHtml(app.customerPanNumber)}" maxlength="10" style="text-transform:uppercase;" />
                            </div>
                            <div class="form-group" style="margin:0;">
                                <label class="form-label">Mock Aadhaar (12 digits)</label>
                                <input class="form-control num" id="rwKycAadhaar" value="999988887777" maxlength="12" />
                            </div>
                        </div>
                        <button type="button" class="btn btn-primary btn-sm mt-3" id="rwVerifyKycBtn">Verify KYC</button>
                    </div>
                </div>

                <div class="card mb-3">
                    <div class="card-header"><div class="card-title">Step 3: Mock CIBIL Check</div></div>
                    <div class="card-body" style="display:flex; gap:0.75rem; align-items:flex-end; flex-wrap:wrap;">
                        <div class="form-group" style="margin:0; flex:1; min-width:220px;">
                            <label class="form-label">Existing Monthly Obligations (₹)</label>
                            <input class="form-control num" type="number" id="rwObligations" min="0" value="${kc && kc.existingObligations !== null ? kc.existingObligations : 0}" />
                        </div>
                        <button type="button" class="btn btn-primary btn-sm" id="rwCheckCibilBtn">Run CIBIL Check</button>
                    </div>
                </div>

                <div class="card">
                    <div class="card-header"><div class="card-title">Step 4: Submit Recommendation to Admin</div></div>
                    <div class="card-body">
                        ${!canRecommend ? '<div class="alert alert-warning mb-3">Complete both KYC Verification (Verified) and CIBIL Check before recommending.</div>' : ''}
                        <div class="form-group">
                            <label class="form-label">Recommendation Remarks</label>
                            <textarea class="form-control" id="rwRecRemarks" placeholder="Summarize repayment capacity and score assessment..."></textarea>
                        </div>
                        <div style="display:flex; gap:0.65rem; flex-wrap:wrap;">
                            <button type="button" class="btn btn-success" id="rwRecApproveBtn" ${!canRecommend ? 'disabled' : ''}>Recommend Approval</button>
                            <button type="button" class="btn btn-danger" id="rwRecRejectBtn" ${!canRecommend ? 'disabled' : ''}>Recommend Rejection</button>
                        </div>
                    </div>
                </div>`
                    : `<div class="alert alert-info">This application is in status <strong>${UI.escapeHtml(app.status)}</strong> and no further officer review actions are required.</div>`
            }`;

        openModal(`Review — ${app.customerName} (${app.productName})`, bodyHtml, `<button type="button" class="btn btn-outline" id="rwCloseBtn">Close</button>`);
        document.getElementById('rwCloseBtn').addEventListener('click', closeModal);

        const rwAlert = document.getElementById('rwAlert');

        document.getElementById('rwStartReviewBtn')?.addEventListener('click', async (e) => {
            UI.setButtonLoading(e.currentTarget, true, 'Updating...');
            try {
                await API.post(`/api/LoanOfficer/applications/${appId}/review`, {
                    officerId: currentSession.employeeId,
                    remarks: document.getElementById('rwReviewRemarks').value.trim() || null
                });
                UI.toast('Application marked Under Review.', 'success');
                await refreshAll();
                await openReviewWorkspace(appId);
            } catch (err) {
                UI.showAlert(rwAlert, err.message, 'danger');
                UI.setButtonLoading(e.currentTarget, false);
            }
        });

        document.getElementById('rwVerifyKycBtn')?.addEventListener('click', async (e) => {
            UI.setButtonLoading(e.currentTarget, true, 'Verifying...');
            try {
                const res = await API.post(`/api/LoanOfficer/applications/${appId}/verify-kyc`, {
                    officerId: currentSession.employeeId,
                    panNumber: document.getElementById('rwKycPan').value.trim().toUpperCase(),
                    aadhaarNumber: document.getElementById('rwKycAadhaar').value.trim() || null
                });
                UI.toast(`KYC status: ${res.kycStatus}`, res.kycStatus === 'Verified' ? 'success' : 'warning');
                await refreshAll();
                await openReviewWorkspace(appId);
            } catch (err) {
                UI.showAlert(rwAlert, err.message, 'danger');
                UI.setButtonLoading(e.currentTarget, false);
            }
        });

        document.getElementById('rwCheckCibilBtn')?.addEventListener('click', async (e) => {
            UI.setButtonLoading(e.currentTarget, true, 'Checking...');
            try {
                const res = await API.post(`/api/LoanOfficer/applications/${appId}/check-cibil`, {
                    officerId: currentSession.employeeId,
                    existingObligations: Number(document.getElementById('rwObligations').value || 0)
                });
                UI.toast(`CIBIL Score: ${res.cibilScore} (${res.riskCategory})`, 'success');
                await refreshAll();
                await openReviewWorkspace(appId);
            } catch (err) {
                UI.showAlert(rwAlert, err.message, 'danger');
                UI.setButtonLoading(e.currentTarget, false);
            }
        });

        const submitRec = async (recommendation, btn) => {
            UI.setButtonLoading(btn, true, 'Submitting...');
            try {
                const res = await API.post(`/api/LoanOfficer/applications/${appId}/recommendation`, {
                    officerId: currentSession.employeeId,
                    recommendation,
                    remarks: document.getElementById('rwRecRemarks').value.trim() || null
                });
                UI.toast(res.message, 'success');
                closeModal();
                await refreshAll();
            } catch (err) {
                UI.showAlert(rwAlert, err.message, 'danger');
                UI.setButtonLoading(btn, false);
            }
        };

        document.getElementById('rwRecApproveBtn')?.addEventListener('click', (e) => submitRec('Approve', e.currentTarget));
        document.getElementById('rwRecRejectBtn')?.addEventListener('click', (e) => submitRec('Reject', e.currentTarget));
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

async function loadOverdue() {
    try {
        const list = await API.get('/api/Repayment/overdue');
        const el = document.getElementById('overdueTable');
        if (list.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No overdue EMIs</h4><p>All borrowers are up to date.</p></div>`;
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

async function loadSupport() {
    try {
        const list = await API.get('/api/ContactUs');
        const el = document.getElementById('officerSupportTable');
        if (list.length === 0) {
            el.innerHTML = `<div class="empty-state"><h4>No support tickets</h4></div>`;
            return;
        }
        el.innerHTML = `<table class="table"><thead><tr><th>Customer</th><th>Issue</th><th>Status</th><th>Update</th></tr></thead><tbody>
            ${list
                .map(
                    (c) => `<tr>
                <td><strong>${UI.escapeHtml(c.customerName)}</strong></td>
                <td><strong>${UI.escapeHtml(c.subject)}</strong><div class="text-muted" style="font-size:0.78rem;">${UI.escapeHtml(c.description)}</div></td>
                <td>${UI.statusBadge(c.status)}</td>
                <td>
                    <select class="form-control" style="padding:0.35rem 0.5rem; font-size:0.8rem; width:125px;" data-ticket-status="${c.contactId}">
                        ${['Open', 'InProgress', 'Resolved', 'Closed']
                            .map((s) => `<option value="${s}" ${s === c.status ? 'selected' : ''}>${s}</option>`)
                            .join('')}
                    </select>
                </td>
            </tr>`
                )
                .join('')}
        </tbody></table>`;

        el.querySelectorAll('[data-ticket-status]').forEach((sel) =>
            sel.addEventListener('change', async () => {
                try {
                    await API.patch(`/api/ContactUs/${sel.dataset.ticketStatus}/status`, { status: sel.value });
                    UI.toast(`Support ticket updated to ${sel.value}.`, 'success');
                    await loadSupport();
                } catch (err) {
                    UI.toast(err.message, 'error');
                }
            })
        );
    } catch (err) {
        UI.toast(err.message, 'error');
    }
}

function setupSendNotificationForm() {
    const form = document.getElementById('sendNotifForm');
    const alertBox = document.getElementById('notifAlert');
    const btn = document.getElementById('sendNotifBtn');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        UI.showAlert(alertBox, '');
        UI.clearFieldErrors(form);

        UI.setButtonLoading(btn, true, 'Sending...');
        try {
            await API.post('/api/Notification', {
                applicationId: Number(document.getElementById('notifAppId').value),
                notificationMessage: document.getElementById('notifMsg').value.trim()
            });
            UI.toast('Notification sent to customer.', 'success');
            form.reset();
        } catch (err) {
            if (err.errors) UI.showFieldErrors(form, err.errors);
            UI.showAlert(alertBox, err.message, 'danger');
        } finally {
            UI.setButtonLoading(btn, false);
        }
    });
}
