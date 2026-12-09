# syntax=docker/dockerfile:1

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Restore first and copy the source after it, so the NuGet layer is cached.
COPY UI/UI.csproj UI/
RUN dotnet restore UI/UI.csproj

COPY UI/ UI/
RUN dotnet publish UI/UI.csproj -c Release -o /publish --no-restore

FROM nginx:alpine
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY docker/ui-entrypoint.sh /docker-entrypoint.d/40-appsettings.sh
RUN chmod +x /docker-entrypoint.d/40-appsettings.sh
COPY --from=build /publish/wwwroot /usr/share/nginx/html
EXPOSE 80
