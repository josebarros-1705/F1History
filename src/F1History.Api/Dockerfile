# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files and restore first so the NuGet cache layer survives
# source-only changes.
COPY ["Directory.Build.props", "Directory.Packages.props", "global.json", "./"]
COPY ["src/F1History.Api/F1History.Api.csproj", "src/F1History.Api/"]
RUN dotnet restore "src/F1History.Api/F1History.Api.csproj"

COPY . .
RUN dotnet publish "src/F1History.Api/F1History.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root user built into the .NET 8+ images
USER app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "F1History.Api.dll"]
