# syntax=docker/dockerfile:1

# Build stage runs on the host CPU, publishes for the target architecture (cross-compile).
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
ARG TARGETARCH
WORKDIR /src

# Docker arch names do not match .NET RID names: amd64 -> x64, arm64 -> arm64.
RUN case "$TARGETARCH" in amd64) echo x64 > /rid ;; *) echo "$TARGETARCH" > /rid ;; esac

# Restore first and copy the source after it, so the NuGet layer is cached.
COPY Worker/PartsOrderTracker.Worker/PartsOrderTracker.Worker.csproj Worker/PartsOrderTracker.Worker/
RUN dotnet restore Worker/PartsOrderTracker.Worker/PartsOrderTracker.Worker.csproj -r linux-musl-$(cat /rid)

COPY Worker/ Worker/
RUN dotnet publish Worker/PartsOrderTracker.Worker/PartsOrderTracker.Worker.csproj \
      -c Release -o /app --no-restore \
      -r linux-musl-$(cat /rid) --self-contained true

# Self-contained: only the native runtime dependencies are needed.
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-alpine
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
ENTRYPOINT ["./PartsOrderTracker.Worker"]
