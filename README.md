# StoreAutomatization

A full-stack retail store automation system featuring a Point of Sale (POS) cashier workspace, warehouse inventory management, sales analytics, and structured real-time audit logging. Built with **ASP.NET Core (.NET 10)**, **PostgreSQL 17**, **Vanilla HTML/CSS/JavaScript**, and **Docker**.

---

## Features

### Role-Based Access Control (Cookie Authentication)
- **Cashier (`cashier` / `cashier123`)**:
  - Browse and filter the product catalog by category, stock status, composition, or ID.
  - Inspect detailed product specifications (ingredients, calories per 100 g, storage conditions).
  - Open multiple concurrent customer receipts bound to a specific store branch and customer.
  - Scan items, adjust line quantities, process cash payments with automatic change calculation, or cancel open receipts with automatic stock restoration.
  - Register new customers directly from the POS screen (with quick search by phone digits or name) and print/preview fiscal receipts.
- **Administrator (`admin` / `admin123`)**:
  - Full CRUD management for products (including full metadata editing), categories, store branches, and registered customers.
  - Warehouse restocking, pricing updates, and bulk cleanup safeguards.
  - On-demand test dataset seeding (`MockData`) into an empty catalog.
  - Network-wide receipt history, revenue KPIs (total revenue, paid receipts count, average check, canceled receipts), and filtering by branch/status.
  - Live in-memory **Serilog** console viewer with `.txt` log export.

---

## Architecture & Project Structure

```text
StoreAutomatization/
├── Controllers/
│   └── ApiControllers.cs          # REST API & Cookie Auth endpoints (/api/auth, /api/*)
├── Data/
│   └── MockData.cs                # Initial sample dataset seeder (categories, products, receipts)
├── Infrastructure/
│   ├── Logging/
│   │   ├── InMemoryLogSink.cs     # Thread-safe circular Serilog sink for the web console
│   │   └── Logger.cs              # Serilog configuration (console & Docker JSON output)
│   └── Security/
│       ├── SecurityManager.cs     # Credential verification helper
│       └── UserRole.cs            # Role definitions (None, Cashier, Admin)
├── Models/
│   ├── BaseEntity.cs              # Abstract base entity with primary key ID
│   ├── Category.cs                # Product category model
│   ├── Customer.cs                # Registered customer model
│   ├── Product.cs                 # Product model with stock & price
│   ├── ProductInfo.cs             # 1-to-1 nutritional & storage metadata
│   ├── Receipt.cs                 # Fiscal receipt aggregate with lifecycle transitions
│   ├── ReceiptItem.cs             # Receipt line item snapshot
│   ├── ReceiptState.cs            # Enum: Open (1), Paid (2), Canceled (3)
│   └── Shop.cs                    # Store branch model
├── Properties/
│   └── launchSettings.json        # Local development launch profiles
├── Repositories/
│   ├── IStoreRepository.cs        # Persistence contract
│   └── PostgresStoreRepository.cs # Npgsql repository with transactions & parameterized SQL
├── Services/
│   ├── IStoreService.cs           # Business logic contract
│   └── StoreService.cs            # Validation, stock reservation, and audit logging
├── db/
│   └── init.sql                   # Normalized PostgreSQL DDL schema (3NF)
├── wwwroot/
│   ├── index.html                 # Single-page POS & Admin interface
│   ├── style.css                  # Responsive UI styling & print receipt layout
│   └── app.js                     # Frontend state management & REST API client
├── Dockerfile                     # Multi-stage .NET 10 container build
├── docker-compose.yml             # Orchestration for PostgreSQL 17 + ASP.NET Core app
├── Program.cs                     # Application entry point & DI/middleware pipeline
└── StoreAutomatization.csproj     # Project dependencies (Npgsql, Serilog)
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

### Run with Docker Compose (Recommended)

1. Clone the repository and navigate to the project root:
   ```bash
   git clone https://github.com/Protsj/StoreAutomatization.git
   cd StoreAutomatization
   ```
2. Build and start the containers in detached mode:
   ```bash
   docker compose up --build -d
   ```
3. Open your browser at:
   ```text
   http://localhost:8080
   ```
4. Sign in using the built-in test accounts:
   - **Cashier**: `cashier` / `cashier123`
   - **Administrator**: `admin` / `admin123` *(use the **"Тестові дані"** button in the warehouse tab to populate sample data)*.

### Stop & Reset
- Stop containers while preserving PostgreSQL volume data:
  ```bash
  docker compose down
  ```
- Stop containers and wipe the database volume completely:
  ```bash
  docker compose down -v
  ```