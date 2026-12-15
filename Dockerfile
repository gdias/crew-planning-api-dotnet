# ---------- DEV : SDK complet + hot reload ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dev
WORKDIR /app

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_USE_POLLING_FILE_WATCHER=1 \
    ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Development

# Outils globaux (EF Core CLI, etc.)
RUN dotnet tool install --global dotnet-ef
ENV PATH="${PATH}:/root/.dotnet/tools"

EXPOSE 8080
CMD ["dotnet", "watch", "run", "--project", "src/Api", "--no-launch-profile"]

# ---------- BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Api/*.csproj src/Api/
RUN dotnet restore src/Api
COPY . .
RUN dotnet publish src/Api -c Release -o /out --no-restore

# ---------- PROD ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS prod
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]