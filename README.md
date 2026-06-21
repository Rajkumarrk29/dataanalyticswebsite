# InsightFlow AI Analytics Platform

InsightFlow is an ASP.NET Core MVC analytics application for uploading CSV/XLSX business datasets, detecting metadata, calculating KPIs, rendering dashboards, generating AI-style insights, answering dataset questions, forecasting trends, and exporting reports.

## Stack

- ASP.NET Core 9 MVC, Razor Views, Bootstrap 5, jQuery, Chart.js, DataTables
- Entity Framework Core, SQL Server, ASP.NET Core Identity roles
- Repository and Unit of Work abstractions
- QuestPDF, ClosedXML, EPPlus
- Python FastAPI forecasting service scaffold with Pandas, NumPy, Scikit-Learn

## Run locally

```powershell
cd DataAnalytics
dotnet restore
dotnet ef database update
dotnet run
```

Seeded admin account:

- Email: `admin@insightflow.local`
- Password: `Admin12345`

## Configuration

Set `ConnectionStrings:DefaultConnection` for SQL Server. Set `OpenAI:ApiKey` when replacing the local deterministic insight fallback with live OpenAI insights.

## Docker

```powershell
docker compose up --build
```

The web app runs on `http://localhost:8080`, SQL Server on `localhost:1433`, and the Python forecasting scaffold on `http://localhost:8001`.
