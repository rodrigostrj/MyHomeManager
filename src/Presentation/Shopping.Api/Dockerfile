# syntax=docker/dockerfile:1
#
# API image for linux/amd64 and linux/arm64. Build from the repository root:
#   docker buildx build --platform linux/arm64 -f src/Presentation/Shopping.Api/Dockerfile -t myhomemanager-api .
#
# The build stage always runs on the build machine's own CPU ($BUILDPLATFORM) and cross-compiles for the
# target ($TARGETARCH), so arm64 images build on an x86 machine without QEMU emulation.

ARG DOTNET_VERSION=10.0

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG TARGETARCH
WORKDIR /src

# Project files first: the restore layer is reused until a project file changes.
COPY src/Shopping.Domain/Shopping.Domain.csproj src/Shopping.Domain/
COPY src/Shopping.Application/Shopping.Application.csproj src/Shopping.Application/
COPY src/Infrastructure/Shopping.Repository/Shopping.Repository.csproj src/Infrastructure/Shopping.Repository/
COPY src/Presentation/Shopping.Api/Shopping.Api.csproj src/Presentation/Shopping.Api/

# .NET runtime identifiers: linux-x64 and linux-arm64 (Docker calls them amd64 and arm64).
RUN case "$TARGETARCH" in \
      amd64) echo linux-x64 ;; \
      arm64) echo linux-arm64 ;; \
      *) echo "Unsupported TARGETARCH: $TARGETARCH" >&2; exit 1 ;; \
    esac > /tmp/rid \
 && dotnet restore src/Presentation/Shopping.Api/Shopping.Api.csproj -r "$(cat /tmp/rid)"

COPY src/ src/
RUN dotnet publish src/Presentation/Shopping.Api/Shopping.Api.csproj \
      -c Release -r "$(cat /tmp/rid)" --self-contained false --no-restore \
      -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
COPY --from=build /app/publish .

# Production by default: Swagger is only mapped in Development. Secrets and the connection string come
# from the environment at run time (ConnectionStrings__Shopping, Authentication__Google__ClientId).
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080

# The aspnet image ships a non-root user (uid 1654).
USER app

ENTRYPOINT ["dotnet", "Shopping.Api.dll"]
