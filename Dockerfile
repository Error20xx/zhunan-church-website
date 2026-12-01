# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore only the production API project. The repository currently has no
# ProjectReference dependencies; keeping this explicit makes the restore layer
# cacheable without copying secrets or local build output.
COPY backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj backend/ZhunanChurch.Api/
RUN dotnet restore backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj

COPY backend/ZhunanChurch.Api/ backend/ZhunanChurch.Api/
RUN dotnet publish backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false \
    && for file in /app/publish/appsettings.example.json /app/publish/web.config; do \
        if [ -f "$file" ]; then rm "$file"; fi; \
    done

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
COPY --from=build /app/publish .
USER app

# Render supplies PORT at runtime. Falling back to 8080 keeps local container
# execution predictable without baking a deployment-specific port into code.
ENTRYPOINT ["/bin/sh", "-c", "ASPNETCORE_URLS=\"http://0.0.0.0:${PORT:-8080}\" exec dotnet ZhunanChurch.Api.dll"]
