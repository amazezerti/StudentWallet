# AUCA Student Wallet — Digital Campus Payment System

A full-stack **Student Bank Wallet API** built with **ASP.NET Core 10 Web API** and a modern **single-page frontend** served from the same project. Developed as a practical assignment for the .NET Information Systems course at AUCA (Adventist University of Central Africa).

---

## Features

### Authentication & Security
- Student registration with student number, full name, department, year, and a 4–6 digit PIN
- JWT Bearer token authentication (8-hour sessions)
- Passwords (PINs) hashed with BCrypt — never stored in plain text
- Account lockout after **3 consecutive failed login attempts**
- Admin endpoint to unlock locked accounts
- PIN change from the profile page (requires current PIN)

### Wallet Management
- Every registered student automatically gets a unique wallet number
- Real-time balance displayed in the top bar and dashboard
- Full wallet profile page (student info + account history)

### Transactions
| Type | Description |
|------|-------------|
| **Deposit** | Add funds to your wallet |
| **Pay Campus Service** | Pay Cafeteria, Printing, Transport, Library, or Gym with preset amounts |
| **Transfer** | Send money to another student by wallet number |

All transactions are atomic — they run inside a database transaction and roll back on any failure.

### Reports
- **Daily Summary** — total transactions, deposits, payments, transfers in/out, and net flow for today — **scoped to the logged-in student**
- **Deposits vs Payments** — bar-chart comparison with an optional date range filter — **scoped to the logged-in student**
- **Service Breakdown** — ranked list of campus services by total spend

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 10 |
| API framework | ASP.NET Core 10 Web API |
| Database | Microsoft SQL Server (SQL Express) |
| ORM | Entity Framework Core 10 (Code-First) |
| Auth | JWT Bearer (`Microsoft.IdentityModel.Tokens`) |
| Password hashing | BCrypt.Net-Next |
| API docs | Swashbuckle / Swagger UI 6.9 |
| Frontend | Vanilla HTML + CSS + JavaScript (SPA, no framework) |
| Frontend served | ASP.NET Core static files (`UseStaticFiles`) |

---

## Project Structure

```
DotNet Assignment/
├── DotNet Assignment.sln
└── StudentWalletAPI/
    ├── Controllers/
    │   ├── AuthController.cs        # Register, Login, Change PIN, Unlock
    │   ├── WalletController.cs      # Balance, Profile
    │   ├── TransactionController.cs # Deposit, Pay Service, Transfer, History
    │   └── ReportController.cs      # Daily Summary, Deposits vs Payments
    ├── Data/
    │   └── AppDbContext.cs          # EF Core context + seeding
    ├── DTOs/                        # Request/response data-transfer objects
    ├── Helpers/
    │   └── JwtHelper.cs             # Token generation + claim extraction
    ├── Middleware/
    │   └── ExceptionMiddleware.cs   # Global error → HTTP status mapping
    ├── Migrations/                  # EF Core migration history
    ├── Models/                      # Student, Wallet, Transaction, Service
    ├── Services/                    # Business logic (Auth, Wallet, Transaction, Report)
    ├── wwwroot/
    │   ├── index.html               # SPA shell
    │   ├── css/style.css            # Design system (dark glassmorphism)
    │   └── js/app.js                # SPA controller (vanilla JS)
    ├── appsettings.json
    └── Program.cs
```

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Microsoft SQL Server or SQL Server Express
- A terminal / Visual Studio / VS Code

### 1 — Configure the database connection

Open `StudentWalletAPI/appsettings.json` and update the connection string to match your SQL Server instance:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER\\SQLEXPRESS;Database=StudentWalletDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Key": "StudentWalletAPI_SuperSecretKey_2025_AUCA_University_DO_NOT_SHARE",
    "Issuer": "StudentWalletAPI",
    "Audience": "StudentWalletClients",
    "ExpiryHours": "8"
  }
}
```

Replace `YOUR_SERVER` with your machine name or `.` for the default local instance.

### 2 — Apply database migrations

```bash
cd StudentWalletAPI
dotnet ef database update
```

This creates the `StudentWalletDB` database and seeds 5 campus services (Cafeteria, Printing, Transport, Library, Gym).

### 3 — Run the API

```bash
dotnet run
```

The application starts on `http://localhost:5068` by default.

### 4 — Open the frontend

Navigate to `http://localhost:5068` in your browser — the SPA loads automatically.

### 5 — Explore the API docs (Swagger)

Visit `http://localhost:5068/api-docs` for the interactive Swagger UI.

---

## API Endpoints

### Auth — `/api/Auth`
| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `POST` | `/register` | — | Register a new student wallet |
| `POST` | `/login` | — | Login and receive a JWT |
| `PUT` | `/change-pin` | ✅ | Change your PIN |
| `POST` | `/unlock-account` | — | Unlock a locked account (admin) |

### Wallet — `/api/Wallet`
| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `GET` | `/balance` | ✅ | Get current balance |
| `GET` | `/profile` | ✅ | Get full student + wallet profile |

### Transactions — `/api/Transaction`
| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `POST` | `/deposit` | ✅ | Deposit funds |
| `GET` | `/services` | ✅ | List available campus services |
| `POST` | `/pay-service` | ✅ | Pay a campus service |
| `POST` | `/transfer` | ✅ | Transfer to another wallet |
| `GET` | `/history` | ✅ | Paginated transaction history |

### Reports — `/api/Report`
| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `GET` | `/my-report` | ✅ | Full personal report |
| `GET` | `/daily-summary` | ✅ | Today's summary (scoped to user) |
| `GET` | `/deposits-vs-payments` | ✅ | Comparison with optional date range |

---

## Database Schema

```
Students ──┐
           │ 1:1
Wallets  ──┘──┐
              │ 1:many
Transactions ─┘  (SenderWallet / ReceiverWallet — nullable FK)

Services (seeded — campus payment options)
```

---

## Frontend Pages

The SPA has 7 pages accessible from the sidebar after login:

| Page | Description |
|------|-------------|
| **Dashboard** | Balance, greeting, recent transactions |
| **Deposit** | Add money with preset or custom amount |
| **Pay Service** | Select a campus service and pay |
| **Transfer** | Send funds to another student |
| **History** | Paginated, filterable transaction log |
| **Reports** | Daily summary + deposits vs payments chart |
| **Profile** | Account details + PIN change |

The login screen has three tabs: **Login**, **Register**, and **Admin** (for unlocking accounts).

---

## Security Notes

- The JWT secret in `appsettings.json` should be replaced with a strong, randomly generated value in any real deployment.
- HTTPS redirection is disabled in the Development environment to avoid local certificate warnings. Enable it for production by removing the `if (!IsDevelopment())` guard in `Program.cs`.
- All report and transaction endpoints are filtered to the **authenticated student's wallet** — no cross-user data leakage.

---

## Author

**Amazezerti** — AUCA, Semester II 2025/2026, .NET Information Systems
