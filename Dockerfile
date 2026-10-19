FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY InventorySystemBackend.sln ./
COPY InventorySystemBackend/*.csproj ./InventorySystemBackend/
RUN dotnet restore

COPY . ./
RUN dotnet publish InventorySystemBackend/InventorySystemBackend.csproj -c Release -o out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/out ./
ENTRYPOINT ["dotnet", "InventorySystemBackend.dll"]