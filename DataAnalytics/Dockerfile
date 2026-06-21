FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["DataAnalytics.csproj", "."]
RUN dotnet restore "DataAnalytics.csproj"
COPY . .
RUN dotnet publish "DataAnalytics.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DataAnalytics.dll"]
