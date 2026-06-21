# Deployment Guide

1. Provision SQL Server and create a production database.
2. Set `ConnectionStrings__DefaultConnection`, `OpenAI__ApiKey`, and ASP.NET Core environment variables in the target host.
3. Run EF migrations during deployment with `dotnet ef database update` or a generated SQL migration script.
4. Store uploaded files and generated reports on durable storage for multi-instance deployments.
5. Configure HTTPS, secure cookies, password policy, SMTP email verification, and a real secret store before production use.
6. Deploy the Python forecasting service beside the web app or replace `ForecastingService` with a direct HTTP client integration to the Python API.
