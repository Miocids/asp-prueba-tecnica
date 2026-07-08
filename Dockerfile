FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore as distinct layers
COPY ["PruebaTecnica.csproj", "./"]
RUN dotnet restore "PruebaTecnica.csproj"

# Copy everything else and build website
COPY . .
RUN dotnet publish "PruebaTecnica.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Expose port 8080 (ASP.NET Core 8.0+ uses 8080 by default)
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "PruebaTecnica.dll"]
