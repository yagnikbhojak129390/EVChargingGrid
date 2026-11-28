# EV Charging Grid — Intelligent Slot Allocation & Load Management System

A full-stack **ASP.NET Core 10 MVC + REST API** web application backed by **pure ADO.NET** and **Microsoft SQL Server**, designed to manage electric vehicle (EV) charging stations while preventing local grid and substation transformer overloads.

> **Course:** 01CE1523 – .NET Technologies (B.Tech CSE, Semester 5)
> **Institution:** Marwadi University, Faculty of Engineering and Technology

---

## Problem Statement

As electric vehicle adoption grows, unmanaged charging reservations create two operational problems: **double-booked charging bays** during peak hours and **substation transformer overloads** when multiple high-power DC fast chargers draw load simultaneously. Basic booking apps treat charging plugs as isolated inventory without accounting for electrical grid capacity or real-time load headroom.

---

## Objectives

- Design an end-to-end multi-role web platform (**Driver** and **Admin**) using ASP.NET Core MVC and Razor views.
- Persist all domain entities (Users, Stations, Charging Slots, Transformers, Bookings, and System Settings) in **Microsoft SQL Server** using parameterized **pure ADO.NET** (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlParameter`).
- Prevent double-booking race conditions and keep station/transformer load metrics consistent via atomic **`SqlTransaction`** blocks with `UPDLOCK, HOLDLOCK` time-window overlap checks.
- Implement a **rule-based Intelligent Allocation Engine** (`AllocationService`) that scores candidate slots using configurable grid headroom, charger speed, and station availability weights while enforcing transformer safety cutoffs.
- Enforce server-side security with **PBKDF2-SHA256** password hashing, **`HttpOnly` cookie authentication**, role-based authorization (`[Authorize(Roles = "Admin")]`), and per-user ownership checks.

---

## Key Features

### Driver Portal
- **Station Explorer (`/stations`):** Browse active charging hubs, connector types (`CCS`, `CHAdeMO`, `Type2`), power ratings, and live slot availability.
- **Intelligent Booking Engine (`/booking`):** Evaluates active stations and transformer headroom in real time, recommends the optimal slot with transparent scoring reasons, and displays projected substation load before confirmation.
- **Booking Management (`/my-bookings`):** Filter upcoming, active, completed, and cancelled reservations; cancelling a booking transactionally releases the slot and recalculates station and transformer load.
- **Driver Dashboard & Profile (`/dashboard`, `/profile`):** View charging summaries and update EV model, license plate, and battery capacity.

### Admin Portal (`/admin`)
- **Grid Overview & Telemetry:** Monitor station status, active sessions, and substation transformer health (`Healthy`, `Warning`, `Overloaded`).
- **Infrastructure CRUD:** Create, update, and manage charging stations, individual charging slots, and transformer capacities.
- **Booking Operations:** View all user bookings across the network, mark sessions completed, or purge historical records.
- **Grid Load Simulation & Settings:** Simulate transformer load spikes/resets and tune allocation scoring weights stored in `SystemSettings`.

---

## Technology Stack

| Layer | Technology |
| :--- | :--- |
| **Framework & Runtime** | ASP.NET Core 10.0 (`net10.0`), C# (Nullable enabled) |
| **Web Architecture** | ASP.NET Core MVC (Razor `.cshtml` views) + REST API (`GridApiController`) |
| **Data Access** | Pure ADO.NET (`Microsoft.Data.SqlClient` v5.2.2) — Repository Pattern |
| **Database** | Microsoft SQL Server / SQL Server LocalDB (auto-initialized via `DatabaseInitializer`) |
| **Authentication & Security** | ASP.NET Core Cookie Authentication (`HttpOnly`, `SameSite=Lax`), PBKDF2-SHA256 password hashing |
| **Frontend** | HTML5, Custom CSS (Light/Dark theme), Bootstrap 5, Vanilla JavaScript |

---

## Project Structure

```text
EVChargingGrid/
├── Controllers/
│   ├── Admin/AdminController.cs        # Role-protected /admin/* views
│   ├── Api/GridApiController.cs        # REST API endpoints (/api/*)
│   └── Auth, Booking, Dashboard, Home, Profile, Stations Controllers
├── Data/
│   ├── DatabaseInitializer.cs          # Auto-creates schema & seeds default data
│   └── *Repository.cs                  # Pure ADO.NET repositories (6 entities)
├── Models/                             # Domain entities & HomeViewModel
├── Services/
│   ├── AllocationService.cs            # Rule-based grid-aware slot scoring engine
│   └── SeedDataService.cs
├── Views/                              # Razor views for User & Admin portals
├── wwwroot/                            # CSS, theme switcher, UI utilities, API client
├── Program.cs                          # DI container, cookie auth, middleware pipeline
└── EVChargingGrid.csproj
```

---

## Installation & Execution Steps

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (or VS Code / CLI with `dotnet`)
- Microsoft SQL Server or SQL Server Express LocalDB

### 1. Clone the Repository
```bash
git clone [https://github.com/yagnikbhojak129390/EVChargingGrid.git](https://github.com/yagnikbhojak129390/EVChargingGrid.git)
cd EVChargingGrid
```

### 2. Configure Database Connection
By default, `appsettings.json` is configured for **SQL Server LocalDB** (`EVChargingGridDb`). On startup, `DatabaseInitializer` automatically creates the database (on local instances), tables, and default seed records.

To connect to a remote SQL Server instance without committing credentials, configure .NET User Secrets:
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<HOST>; Database=<DB>; User Id=<USER>; Password=<PASS>; Encrypt=True; TrustServerCertificate=True; MultipleActiveResultSets=True;"
```

### 3. Restore & Run
**Via CLI:**
```bash
dotnet restore
dotnet run
```
**Via Visual Studio 2026:**
1. Open `EVChargingGrid.slnx` (or `EVChargingGrid.csproj`).
2. Select the `http` launch profile and press **F5**.

The application runs at **`http://localhost:5016`**.

### Demo Credentials (Auto-Seeded)
| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `admin@evgrid.local` | `Admin@123` |
| **Driver** | `driver@evgrid.local` | `Driver@123` |

*(You can also register a new Driver account at `/register`.)*

---
