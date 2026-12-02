# StoreAutomatization

A full-stack retail store automation system featuring a Point of Sale (POS) cashier workspace, warehouse inventory management, sales analytics, and structured real-time audit logging. Built with **ASP.NET Core (.NET 10)**, **PostgreSQL 17**, **Vanilla HTML/CSS/JavaScript**, and **Docker**.

---

## Features

### Role-Based Access Control (Cookie Authentication)
- **Cashier (`cashier` / `cashier123`)**:
  - Browse and filter the product catalog by category, stock status, composition, or ID.
  - Inspect detailed product specifications (ingredients, calories per 100 g, storage conditions).
  - Open multiple concurrent customer receipts bound to a specific store branch (persisted via `localStorage`) and customer.
  - Scan items, adjust line quantities, process cash payments with automatic change calculation, or cancel open receipts with automatic stock restoration.
  - Register new customers directly from the POS screen (with instant search by trailing phone digits or name) and print/preview fiscal receipts.
- **Administrator (`admin` / `admin123`)**:
  - Full CRUD management for products (including full metadata editing), categories, store branches, and registered customers.
  - Warehouse restocking, pricing updates, and bulk cleanup safeguards.
  - On-demand test dataset seeding (`MockData`) into an empty catalog *(available in **Mainline** builds only)*.
  - Network-wide receipt history, revenue KPIs (total revenue, paid receipts count, average check, canceled receipts), and filtering by branch/status.
  - Live in-memory **Serilog** console viewer with `.txt` log export.

---

## Build Environments (Mainline vs RC)

The project uses a `BuildMode` feature flag (`appsettings.json` / Docker environment variables) and separate Git branches to isolate development from release builds:

| Feature / Resource | `Mainline` (Development & QA) | `RC` (Release Candidate) |
| :--- | :--- | :--- |
| **Git Branch** | `mainline` | `rc` |
| **Quick-Login Buttons** | Enabled (`Cashier` / `Admin` shortcuts) | Disabled (credentials required) |
| **Test Data Seeding (`MockData`)** | Enabled (`POST /api/seed` & UI button) | Disabled (`403 Forbidden` & hidden) |
| **PostgreSQL Volume** | `store_pgdata_mainline` (isolated) | `store_pgdata` (isolated) |
| **Containers** | `store-app-mainline`, `store-postgres-mainline` | `store-app`, `store-postgres` |

---

## Architecture & Project Structure

```text
StoreAutomatization/
├── Controllers/
│   └── ApiControllers.cs            # REST API & Cookie Auth endpoints (/api/auth, /api/*)
├── Data/
│   └── MockData.cs                  # Initial sample dataset seeder (categories, products, receipts)
├── Infrastructure/
│   ├── Logging/
│   │   ├── InMemoryLogSink.cs       # Thread-safe circular Serilog sink for the web console
│   │   └── Logger.cs                # Serilog configuration (console & Docker JSON output)
│   └── Security/
│       ├── SecurityManager.cs       # Credential verification helper
│       └── UserRole.cs              # Role definitions (None, Cashier, Admin)
├── Models/
│   ├── BaseEntity.cs                # Abstract base entity with primary key ID
│   ├── Category.cs                  # Product category model
│   ├── Customer.cs                  # Registered customer model
│   ├── Product.cs                   # Product model with stock & price
│   ├── ProductInfo.cs               # 1-to-1 nutritional & storage metadata
│   ├── Receipt.cs                   # Fiscal receipt aggregate with lifecycle transitions
│   ├── ReceiptItem.cs               # Receipt line item snapshot
│   ├── ReceiptState.cs              # Enum: Open (1), Paid (2), Canceled (3)
│   └── Shop.cs                      # Store branch model
├── Properties/
│   └── launchSettings.json          # Local development launch profiles
├── Repositories/
│   ├── IStoreRepository.cs          # Persistence contract
│   └── PostgresStoreRepository.cs   # Npgsql repository with transactions & parameterized SQL
├── Services/
│   ├── IStoreService.cs             # Business logic contract
│   └── StoreService.cs              # Validation, stock reservation, and audit logging
├── db/
│   └── init.sql                     # Normalized PostgreSQL DDL schema (3NF)
├── wwwroot/
│   ├── index.html                   # Single-page POS & Admin interface
│   ├── style.css                    # Responsive UI styling & print receipt layout
│   └── app.js                       # Frontend state management & REST API client
├── appsettings.json                 # Base production/RC configuration (BuildMode: RC)
├── appsettings.Development.json     # Local development configuration (BuildMode: Mainline)
├── Dockerfile                       # Multi-stage .NET 10 container build
├── docker-compose.yml               # Base orchestration for RC environment
├── docker-compose.mainline.yml      # Compose override for Mainline testing environment
├── Program.cs                       # Application entry point & DI/middleware pipeline
└── StoreAutomatization.csproj       # Project dependencies (Npgsql, Serilog)
```

---

## Database Schema

The PostgreSQL schema (`db/init.sql`) follows **Third Normal Form (3NF)** with referential integrity and check constraints:
- `categories` — product catalog categories.
- `shops` — retail store branches.
- `customers` — registered buyers.
- `products` — warehouse items (`count >= 0`, `price >= 0`) linked to `categories`.
- `product_infos` — 1-to-1 extended nutritional and storage details (`ON DELETE CASCADE`).
- `receipts` — receipt headers linking `customers` and `shops` with status tracking.
- `receipt_items` — line items linking `receipts` (`ON DELETE CASCADE`) and `products` (`count > 0`).

---

## Getting Started

### Prerequisites
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (with Docker Compose)
- *(Optional for local non-Docker run)* [.NET 10 SDK](https://dotnet.microsoft.com/) and PostgreSQL 17

### 1. Clone the Repository
```bash
git clone https://github.com/Protsj/StoreAutomatization.git
cd StoreAutomatization
```

### 2. Run in RC Mode (Release Candidate — Default)
Clean production-like environment without quick-login shortcuts or test data seeding:
```bash
docker compose up --build -d
```

### 3. Run in Mainline Mode (Development & Testing)
Enables quick-login buttons and on-demand `MockData` seeding using an isolated database volume:
```bash
docker compose -f docker-compose.yml -f docker-compose.mainline.yml up --build -d
```
*(Note: Since both environments bind to `http://localhost:8080`, stop the active stack in Docker Desktop or via `down` before switching modes.)*

### 4. Access the Application
Open `http://localhost:8080` in your browser and sign in:
- **Cashier**: `cashier` / `cashier123`
- **Administrator**: `admin` / `admin123`

### Stop & Reset
- Stop containers while preserving database volumes:
  ```bash
  docker compose down
  # or for Mainline:
  docker compose -f docker-compose.yml -f docker-compose.mainline.yml down
  ```
- Stop containers and wipe database volumes completely:
  ```bash
  docker compose down -v
  # or for Mainline:
  docker compose -f docker-compose.yml -f docker-compose.mainline.yml down -v
  ```