FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

# Npgsql requiere libgssapi_krb5 para autenticación GSSAPI/SSPI en Linux
USER root
RUN apt-get update && apt-get install -y --no-install-recommends libkrb5-3 curl && rm -rf /var/lib/apt/lists/*
USER $APP_UID

WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY nuget.config .
COPY build/LocalPackages ./build/LocalPackages

COPY Mikaela.Prestamos.slnx .
COPY Mikaela.Prestamos.Core.Domain/Mikaela.Prestamos.Core.Domain.csproj Mikaela.Prestamos.Core.Domain/
COPY Mikaela.Prestamos.Core.Infrastructure/Mikaela.Prestamos.Core.Infrastructure.csproj Mikaela.Prestamos.Core.Infrastructure/
COPY Mikaela.Prestamos.Core.Application/Mikaela.Prestamos.Core.Application.csproj Mikaela.Prestamos.Core.Application/
COPY Mikaela.Prestamos.Api/Mikaela.Prestamos.Api.csproj Mikaela.Prestamos.Api/

RUN dotnet restore "Mikaela.Prestamos.Api/Mikaela.Prestamos.Api.csproj"

COPY . .
WORKDIR "/src/Mikaela.Prestamos.Api"
RUN dotnet build "./Mikaela.Prestamos.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Mikaela.Prestamos.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Mikaela.Prestamos.Api.dll"]
