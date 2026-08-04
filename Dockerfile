# Multi-stage build. Works on the ARM instances Oracle Cloud gives out for free
# as well as on x86 — the SDK image picks the right runtime identifier itself.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, as its own layer, so code edits do not re-download packages.
COPY TripSplit.Common/*.csproj TripSplit.Common/
COPY TripSplit.Service/*.csproj TripSplit.Service/
COPY TripSplit.Api/*.csproj TripSplit.Api/
RUN dotnet restore TripSplit.Api/TripSplit.Api.csproj

COPY . .
RUN dotnet publish TripSplit.Api/TripSplit.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Kestrel listens on 8080; TLS is terminated by the reverse proxy in front.
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Run as a non-root user — a container that only serves HTTP needs nothing more.
RUN adduser --system --group --no-create-home tripsplit
USER tripsplit

ENTRYPOINT ["dotnet", "TripSplit.Api.dll"]
