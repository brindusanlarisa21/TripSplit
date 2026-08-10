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

# Uploads land here. The directory has to exist in the image, owned by the user
# the process runs as: Docker seeds a fresh named volume from the image path,
# and a path that is not there yet yields a root-owned volume the app cannot
# write to.
RUN mkdir -p /app/documents && chown app:app /app/documents

# The .NET runtime images already ship a non-root user called `app`; the image
# no longer carries adduser, so use what is there rather than creating one.
USER app

ENTRYPOINT ["dotnet", "TripSplit.Api.dll"]
