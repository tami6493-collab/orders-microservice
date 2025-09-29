
---

# Orders Microservice – .NET 8

## Overview

A simple **Orders Microservice** with REST APIs, WebSocket updates, background price refresh, and SQL persistence. Built with .NET 8 and containerized with Docker.

## Features

* REST API for orders & items (CRUD + confirm/cancel)
* Real-time updates via WebSocket
* Background worker simulating periodic price refresh
* SQL Server with EF Core migrations
* Health checks (`/health/ready`, `/health/live`)
* Structured logging (Serilog with correlation IDs)

## Quickstart

```bash
# Clone & build
git clone <repo-url>
cd ordersService-microservice
dotnet build

# Run SQL Server
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=Your_strong_P@ssw0rd" -p 1433:1433 --name sqlserver -d mcr.microsoft.com/mssql/server:2022-latest

# Apply migrations
dotnet ef database update

# Run service
dotnet run
```

## API Endpoints

* `POST /api/orders` – Create order
* `POST /api/orders/{id}/items` – Add item
* `POST /api/orders/{id}/confirm` – Confirm order
* `POST /api/orders/{id}/cancel` – Cancel order
* `GET /api/orders/{id}` – Get by ID

### WebSocket

* `GET /ws/orders` → Streams order status & price updates

---
