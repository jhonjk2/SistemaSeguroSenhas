# Etapa 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["SistemaSeguroSenhas.Web/SistemaSeguroSenhas.Web.csproj", "SistemaSeguroSenhas.Web/"]
COPY ["SistemaSeguroSenhas.Infrastructure/SistemaSeguroSenhas.Infrastructure.csproj", "SistemaSeguroSenhas.Infrastructure/"]
COPY ["SistemaSeguroSenhas.Core/SistemaSeguroSenhas.Core.csproj", "SistemaSeguroSenhas.Core/"]
RUN dotnet restore "SistemaSeguroSenhas.Web/SistemaSeguroSenhas.Web.csproj"

COPY . .
WORKDIR "/src/SistemaSeguroSenhas.Web"
RUN dotnet publish "SistemaSeguroSenhas.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SistemaSeguroSenhas.Web.dll"]
