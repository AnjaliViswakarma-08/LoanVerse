# LoanVerse — B-Loan Origination System

A full-stack digital **Loan Origination System** built with **ASP.NET Core Web API (.NET 10)**, **PostgreSQL**, **Entity Framework Core**, **JWT RBAC Authentication**, **SMTP HTML Email Notifications**, and a responsive **HTML / CSS / JavaScript** frontend in a **light sage green & warm beige** theme.

---

## Key Features

- **Role-Based Access Control (RBAC):** Unified login automatically redirects users to their authorized dashboard:
  - **Customer** → `customer/dashboard.html`
  - **Loan Officer** → `officer/dashboard.html`
  - **Admin** → `admin/dashboard.html`
- **Complete Loan Lifecycle:** Registration → Application → Assignment → Review → Mock KYC & CIBIL → Officer Recommendation → Admin Approval/Rejection → Customer Offer Decision → Mock Disbursement → Auto EMI Amortization Schedule → Repayment Tracking → Automatic Loan Closure.
- **In-App & SMTP Email Notifications:** Every lifecycle event creates a PostgreSQL notification and sends a branded **light sage green & warm beige HTML email** via `System.Net.Mail.SmtpClient` to the relevant stakeholders (Customer, Loan Officer, Admin).
- **Real Email OTP Password Reset:** Sends a 6-digit OTP directly to the customer's email (valid for **5 minutes**, lockout after 5 failed attempts; `devOtp` is no longer exposed in API responses).
- **Clean, User-Friendly UI:** Light sage green & warm beige design with minimal footers across all pages, live email/PAN availability checks, interactive EMI calculator, modals, toasts, and **zero internal database IDs** exposed in UI tables, dropdowns, modals, or notifications.
- **Security & Reliability:** BCrypt password hashing, JWT Bearer auth with refresh-token rotation, FluentValidation rules, record-level ownership enforcement, centralized `ExceptionHandlingMiddleware`, and failure-safe SMTP sending.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | C# / ASP.NET Core Web API (.NET 10) |
| ORM | Entity Framework Core + Npgsql |
| Database | PostgreSQL (administered via pgAdmin) |
| Email Service | `System.Net.Mail.SmtpClient` (Gmail SMTP / App Password) |
| Validation | FluentValidation |
| Mapping | AutoMapper |
| Auth & Security | JWT Bearer + Refresh Token Rotation + BCrypt.Net |
| API Docs | Swagger / OpenAPI (with Bearer Authorize button) |
| Frontend | HTML5, CSS3, Vanilla JavaScript (ES6+) |

---

## Project Structure

```text
D:\B loan origination\
├── LoanVerse/                  # ASP.NET Core Web API Backend (.NET 10)
│   ├── Configurations/         # EF Core Fluent API entity mappings
│   ├── Constants/              # Loan statuses, roles, KYC/account statuses
│   ├── Controllers/            # 14 REST API controllers (82 endpoints)
│   ├── Data/                   # AppDbContext & DbInitializer (seeding)
│   ├── DTOs/                   # Request / Response DTOs by module
│   ├── Helpers/                # EmiCalculator, MockCreditScorer, ClaimsExtensions, EmailTemplateBuilder
│   ├── Mappings/               # AutoMapper profiles
│   ├── Middleware/             # Centralized ExceptionHandlingMiddleware
│   ├── Migrations/             # EF Core migrations (6 applied)
│   ├── Models/                 # 13 entities (11 core + Disbursement + EmiSchedule)
│   ├── Repositories/           # Interfaces & EF Core implementations
│   ├── Services/               # Business logic, JWT, RefreshTokenStore & SmtpEmailService
│   ├── Settings/               # JwtSettings & SmtpSettings options models
│   ├── Validators/             # FluentValidation request validators
│   └── Program.cs              # DI, CORS, JWT, SMTP, Swagger, middleware pipeline
│
└── LoanVerse-Frontend/         # Multi-page HTML/CSS/JS Frontend (Sage Green & Beige Theme)
    ├── index.html              # Public landing page + products + EMI calculator
    ├── login.html              # Unified Customer / Staff RBAC login
    ├── register.html           # Registration with live email/PAN checks
    ├── forgot-password.html    # 3-step email OTP password reset (5-min expiry)
    ├── customer/dashboard.html # Customer Portal
    ├── officer/dashboard.html  # Loan Officer Workspace
    ├── admin/dashboard.html    # Admin Console
    ├── css/                    # styles.css, auth.css, dashboard.css
    └── js/                     # config, api, auth, ui, and page controllers
```

---

## Getting Started

### 1. Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- PostgreSQL (running locally) & pgAdmin
- A Gmail account with **2-Step Verification** and a **16-character App Password** (for SMTP emails)
- VS Code with **Live Server** extension (for serving the frontend)

### 2. Configure Backend User Secrets
From `LoanVerse/`:
```powershell
cd "D:\B loan origination\LoanVerse"

# Seeded Accounts & JWT Secret
dotnet user-secrets set "InitialAdmin:Email" "your-admin-email@gmail.com"
dotnet user-secrets set "InitialAdmin:Password" "YourStrongAdminPassword@123"
dotnet user-secrets set "InitialLoanOfficer:Email" "officer@loanverse.com"
dotnet user-secrets set "InitialLoanOfficer:Password" "YourStrongOfficerPassword@123"
dotnet user-secrets set "Jwt:Key" "ReplaceWithARandomSecretKeyAtLeast32CharactersLong!"

# Gmail SMTP Credentials (App Password, no spaces)
dotnet user-secrets set "Smtp:Username" "your-email@gmail.com"
dotnet user-secrets set "Smtp:FromEmail" "your-email@gmail.com"
dotnet user-secrets set "Smtp:Password" "YOUR_16_CHAR_APP_PASSWORD"
```
> **Note:** Non-secret SMTP settings (`Host: smtp.gmail.com`, `Port: 587`, `EnableSsl: true`, `FromName: LoanVerse`) live in `LoanVerse/appsettings.json`. If SMTP credentials are omitted, the API logs a warning and continues saving in-app notifications without failing requests.

> **Changing an existing seeded Admin email:** If the Admin account was already seeded in PostgreSQL, update the existing row in pgAdmin so `DbInitializer` does not create a duplicate Admin:
> ```sql
> UPDATE employee_details
> SET email = 'your-admin-email@gmail.com'
> WHERE role = 'Admin' AND employee_id = 1;
> ```

### 3. Apply Database Migrations
Update the PostgreSQL connection string in `LoanVerse/appsettings.json` (or User Secrets) if needed, then run:
```powershell
dotnet ef database update
```

### 4. Run the Backend API
Use the **HTTP profile** so it serves on `http://localhost:5218` (matching `LoanVerse-Frontend/js/config.js`):
```powershell
dotnet run --launch-profile http
```
Swagger UI: `http://localhost:5218/swagger`

### 5. Run the Frontend
Open `LoanVerse-Frontend/index.html` using VS Code **Live Server** (`http://127.0.0.1:5500/index.html`).

*(Alternatively, serve locally via `python -m http.server 5500` or `npx serve . -l 5500` from `LoanVerse-Frontend/` — never open HTML files directly over `file://`.)*

---

## Email & Notification Triggers

All emails use responsive, table-based HTML templates matching LoanVerse's **light sage green & warm beige** theme and refer to loans by **product name** (no internal numeric IDs).

| Event | Customer | Loan Officer | Admin |
|---|:---:|:---:|:---:|
| Customer Registered | Welcome email | — | — |
| Application Submitted | Confirmation | — | New application alert |
| Officer Assigned / Reassigned | Assigned notice | Assigned to review | — |
| KYC Verified | Verification complete | — | — |
| Officer Recommendation Submitted | Review complete | — | Ready for decision |
| Admin Approved / Rejected | Offer / decision email | — | — |
| Customer Offer Accept / Reject | Confirmation | — | Decision alert |
| Loan Disbursed | Amount, Ref & 1st EMI | — | — |
| Repayment Recorded / Closed | Receipt / closure email | — | — |
| Manual Alert (`POST /api/Notification`) | Custom message | — | — |
| Forgot Password (OTP) | 6-digit OTP (5-min expiry) | — | — |

---

## API Overview (82 Endpoints across 14 Controllers)

| Module | Base Route | Endpoints | Access |
|---|---|---:|---|
| Auth | `/api/Auth` | 9 | Public (except `GET /me`) |
| Customer | `/api/Customer` | 6 | Register/checks public; profile/update self or Staff |
| Loan Products | `/api/LoanProduct` | 6 | GET public; create/update/status `Admin` |
| Loan Applications | `/api/LoanApplication` | 8 | `calculate-emi` public; submit/edit/cancel `Customer` (own records) |
| Loan Officer | `/api/LoanOfficer` | 12 | `LoanOfficer` / `Admin` (actions require assigned officer) |
| Admin | `/api/Admin` | 9 | `Admin` only |
| Loan Approval | `/api/LoanApproval` | 4 | Approve/reject `Admin`; decision `Customer` (own record) |
| Disbursement | `/api/Disbursement` | 2 | Initiate `Admin`; status authenticated (own or Staff) |
| Repayment & EMI | `/api/Repayment` | 6 | Pay `Customer` (own loan); overdue `Admin,LoanOfficer` |
| CIBIL | `/api/Cibil` | 3 | Check `LoanOfficer,Admin`; reads own or Staff |
| KYC | `/api/Kyc` | 2 | Verify `LoanOfficer,Admin`; status own or Staff |
| Feedback | `/api/Feedback` | 5 | Submit `Customer`; list all `Admin,LoanOfficer` |
| Notification | `/api/Notification` | 5 | Send `Admin,LoanOfficer`; read/mark `Customer` (own) |
| Contact Us | `/api/ContactUs` | 5 | Submit `Customer`; manage `Admin,LoanOfficer` |

---

## End-to-End Demo Workflow

1. **Register & Apply (Customer):** Register on `register.html` (receives welcome email), sign in on `login.html`, submit a loan application (Admin gets alert email).
2. **Review & Recommend (Loan Officer):** Sign in on **Staff** tab → **Pending Queue → Claim** → **Review** → Start Review → Mock KYC Verify (use matching test PAN & fake 12-digit Aadhaar) → Mock CIBIL Check → Recommend Approval (Admin gets email).
3. **Approve (Admin):** Sign in on **Staff** tab → **Pending Decisions → Approve** with sanctioned amount (Customer gets offer email).
4. **Accept Offer (Customer):** Sign in → **My Applications → Review Offer → Accept Offer** (Admin gets alert).
5. **Disburse (Admin):** **All Applications → Disburse** (`NEFT`) → creates `disbursement` record, generates `emi_schedule`, and emails payout details.
6. **Repay & Close (Customer):** **Repayments & EMI** → view amortization schedule → pay EMI (paying full remaining balance sets status to **`Closed`** and sends closure email).
7. **Forgot Password (Customer):** Test `forgot-password.html` → receive 6-digit OTP email (5-minute expiry) → verify → set new password.

---

## Important Notes for Development / Production
- External KYC, CIBIL, and payment gateway integrations are **mock/sandbox implementations**. Always use dummy test values (never real PAN/Aadhaar numbers).
- Never commit `Smtp:Password`, `Jwt:Key`, or seeded account passwords to Git — always keep them in **User Secrets** or environment variables.
- Before deploying to production: restrict CORS origins (`WithOrigins(...)`), move DB credentials out of `appsettings.json`, consider migrating `SmtpClient` to `MailKit`, persist refresh tokens in PostgreSQL/Redis, and enable HTTPS.
