# Етап збирання застосунку
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY WineCellar.Domain/WineCellar.Domain.csproj WineCellar.Domain/
COPY WineCellar.Infrastructure/WineCellar.Infrastructure.csproj WineCellar.Infrastructure/
COPY WineCellar.Services/WineCellar.Services.csproj WineCellar.Services/
COPY WineCellar.API/WineCellar.API.csproj WineCellar.API/
RUN dotnet restore WineCellar.API/WineCellar.API.csproj

COPY . .
WORKDIR /src/WineCellar.API
RUN dotnet publish WineCellar.API.csproj -c Release -o /app/publish --no-restore

# Етап виконання (налаштовано для Render / хмарного хостингу)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WineCellar.API.dll"]
