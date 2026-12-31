// Shared UI helpers (toasts, formatting, escaping, validation display, status badges)
const UI = (() => {
    function getToastContainer() {
        let el = document.querySelector('.toast-container');
        if (!el) {
            el = document.createElement('div');
            el.className = 'toast-container';
            document.body.appendChild(el);
        }
        return el;
    }

    function toast(message, type = 'info', duration = 3800) {
        const container = getToastContainer();
        const node = document.createElement('div');
        node.className = `toast toast-${type}`;
        node.textContent = message;
        container.appendChild(node);

        setTimeout(() => {
            node.style.opacity = '0';
            node.style.transition = 'opacity 0.2s ease';
            setTimeout(() => node.remove(), 220);
        }, duration);
    }

    function escapeHtml(value) {
        if (value === null || value === undefined) return '';
        return String(value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function formatCurrency(amount) {
        if (amount === null || amount === undefined || isNaN(Number(amount))) return '—';
        return new Intl.NumberFormat('en-IN', {
            style: 'currency',
            currency: 'INR',
            maximumFractionDigits: 2
        }).format(Number(amount));
    }

    function formatDate(dateStr) {
        if (!dateStr) return '—';
        const d = new Date(dateStr);
        if (isNaN(d.getTime())) return String(dateStr);
        return d.toLocaleDateString('en-IN', {
            day: '2-digit',
            month: 'short',
            year: 'numeric'
        });
    }

    function formatDateTime(dateStr) {
        if (!dateStr) return '—';
        const d = new Date(dateStr);
        if (isNaN(d.getTime())) return String(dateStr);
        return d.toLocaleString('en-IN', {
            day: '2-digit',
            month: 'short',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    }

    function setButtonLoading(button, isLoading, loadingText = 'Please wait...') {
        if (!button) return;
        if (isLoading) {
            if (!button.dataset.originalHtml) {
                button.dataset.originalHtml = button.innerHTML;
            }
            button.disabled = true;
            button.innerHTML = `<span class="spinner"></span> ${escapeHtml(loadingText)}`;
        } else {
            button.disabled = false;
            if (button.dataset.originalHtml) {
                button.innerHTML = button.dataset.originalHtml;
            }
        }
    }

    function showAlert(container, message, type = 'danger') {
        if (!container) return;
        if (!message) {
            container.innerHTML = '';
            container.classList.add('hidden');
            return;
        }
        container.className = `alert alert-${type}`;
        container.textContent = message;
        container.classList.remove('hidden');
    }

    function clearFieldErrors(form) {
        if (!form) return;
        form.querySelectorAll('.field-error').forEach((el) => el.remove());
        form.querySelectorAll('.is-invalid').forEach((el) => el.classList.remove('is-invalid'));
    }

    function showFieldErrors(form, errors) {
        if (!form || !Array.isArray(errors)) return;
        clearFieldErrors(form);
        errors.forEach((err) => {
            const fieldName = err.field || '';
            const input =
                form.querySelector(`[name="${fieldName}"]`) ||
                form.querySelector(`[name="${fieldName.charAt(0).toLowerCase() + fieldName.slice(1)}"]`) ||
                form.querySelector(`#${fieldName}`);
            if (input) {
                input.classList.add('is-invalid');
                const msg = document.createElement('div');
                msg.className = 'field-error';
                msg.textContent = err.message;
                const parent = input.closest('.form-group') || input.parentElement;
                parent.appendChild(msg);
            }
        });
    }

    function statusBadge(status) {
        const s = (status || '').toLowerCase();
        let cls = 'badge-neutral';
        if (['approved', 'offeraccepted', 'disbursed', 'verified', 'paid', 'active', 'resolved', 'completed', 'excellent', 'good'].includes(s)) {
            cls = 'badge-success';
        } else if (['rejected', 'offerrejected', 'failed', 'overdue', 'inactive', 'poor'].includes(s)) {
            cls = 'badge-danger';
        } else if (['submitted', 'assigned', 'underreview', 'kycverified', 'pending', 'open', 'inprogress', 'fair'].includes(s)) {
            cls = 'badge-warning';
        } else if (['recommendedforapproval', 'recommendedforrejection'].includes(s)) {
            cls = 'badge-info';
        } else if (['closed', 'cancelled'].includes(s)) {
            cls = 'badge-neutral';
        }
        const label = (status || 'Unknown').replace(/([a-z])([A-Z])/g, '$1 $2');
        return `<span class="badge ${cls}">${escapeHtml(label)}</span>`;
    }

    function getInitials(name) {
        if (!name) return 'LV';
        return name
            .trim()
            .split(/\s+/)
            .slice(0, 2)
            .map((p) => p[0].toUpperCase())
            .join('');
    }

    function setupPasswordToggles() {
        document.querySelectorAll('[data-toggle-password]').forEach((btn) => {
            btn.addEventListener('click', () => {
                const target = document.getElementById(btn.dataset.togglePassword);
                if (!target) return;
                const isPw = target.type === 'password';
                target.type = isPw ? 'text' : 'password';
                btn.textContent = isPw ? 'Hide' : 'Show';
            });
        });
    }

    return {
        toast,
        escapeHtml,
        formatCurrency,
        formatDate,
        formatDateTime,
        setButtonLoading,
        showAlert,
        clearFieldErrors,
        showFieldErrors,
        statusBadge,
        getInitials,
        setupPasswordToggles
    };
})();
