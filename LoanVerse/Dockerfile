# Stage 1: Build and publish using the official .NET 10 SDK image
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file first to maximize Docker layer caching for NuGet restore
COPY LoanVerse.csproj ./
RUN dotnet restore LoanVerse.csproj

# Copy the remaining backend source files (filtered by .dockerignore)
COPY . ./

# Build and publish the Release output without regenerating the native apphost
RUN dotnet publish LoanVerse.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Stage 2: Lightweight official ASP.NET Core 10 runtime image (no SDK or dev tools)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Listen on HTTP port 8080 inside the container
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Copy only the published application files from the build stage (read-only to non-root user)
COPY --from=build /app/publish ./

# Run the application as the built-in non-root user (app, UID 1654)
USER $APP_UID

# Start the ASP.NET Core Web API
ENTRYPOINT ["dotnet", "LoanVerse.dll"]
