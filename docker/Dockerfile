FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS base
WORKDIR /app
EXPOSE 8080

RUN addgroup -S logitrack && adduser -S logitrack -G logitrack
USER logitrack

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src

COPY ["src/LogiTrack.Api/LogiTrack.Api.csproj", "src/LogiTrack.Api/"]
COPY ["src/LogiTrack.Application/LogiTrack.Application.csproj", "src/LogiTrack.Application/"]
COPY ["src/LogiTrack.Domain/LogiTrack.Domain.csproj", "src/LogiTrack.Domain/"]
COPY ["src/LogiTrack.Infrastructure/LogiTrack.Infrastructure.csproj", "src/LogiTrack.Infrastructure/"]
COPY ["src/LogiTrack.SharedKernel/LogiTrack.SharedKernel.csproj", "src/LogiTrack.SharedKernel/"]

RUN dotnet restore "src/LogiTrack.Api/LogiTrack.Api.csproj" --runtime linux-musl-x64

COPY src/ src/

RUN dotnet build "src/LogiTrack.Api/LogiTrack.Api.csproj" --configuration Release --no-restore --runtime linux-musl-x64 --self-contained false

FROM build AS publish
RUN dotnet publish "src/LogiTrack.Api/LogiTrack.Api.csproj" --configuration Release --no-build --runtime linux-musl-x64 --self-contained false --output /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 CMD wget -qO- http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "LogiTrack.Api.dll"]
