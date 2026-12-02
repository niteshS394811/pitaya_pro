# 1. Use the .NET SDK image to build the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the solution and project files first to cache dependencies
COPY ["PitayaPro.slnx", "./"]
COPY ["PitayaPro.Api/PitayaPro.Api.csproj", "PitayaPro.Api/"]
COPY ["PitayaPro.Core/PitayaPro.Core.csproj", "PitayaPro.Core/"]
COPY ["PitayaPro.Infrastructure/PitayaPro.Infrastructure.csproj", "PitayaPro.Infrastructure/"]
COPY ["PitayaPro.Tests/PitayaPro.Tests.csproj", "PitayaPro.Tests/"]

# Restore NuGet packages
RUN dotnet restore

# Copy the rest of the code and build the release version
COPY . .
WORKDIR "/src/PitayaPro.Api"
RUN dotnet publish -c Release -o /app/publish

# 2. Use the lighter ASP.NET runtime image for the final container
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

# Copy the published files from the build stage
COPY --from=build /app/publish .

# Start the API
ENTRYPOINT ["dotnet", "PitayaPro.Api.dll"]