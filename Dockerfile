# Reproducible headless test & CI container for LongTimer.Core
# Note: LongTimer.App targets Windows (WinForms + WinRT Toast APIs) and builds natively on Windows.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution, build props, and project files first for Docker layer caching
COPY LongTimer.sln ./
COPY Directory.Build.props ./
COPY src/LongTimer.Core/LongTimer.Core.csproj src/LongTimer.Core/
COPY tests/LongTimer.Core.Tests/LongTimer.Core.Tests.csproj tests/LongTimer.Core.Tests/

# Restore only the cross-platform Core and Test projects
RUN dotnet restore tests/LongTimer.Core.Tests/LongTimer.Core.Tests.csproj

# Copy source and test code
COPY src/LongTimer.Core/ src/LongTimer.Core/
COPY tests/LongTimer.Core.Tests/ tests/LongTimer.Core.Tests/

# Build and execute the xUnit test suite in Release configuration
RUN dotnet build tests/LongTimer.Core.Tests/LongTimer.Core.Tests.csproj -c Release --no-restore
ENTRYPOINT ["dotnet", "test", "tests/LongTimer.Core.Tests/LongTimer.Core.Tests.csproj", "-c", "Release", "--no-build", "--verbosity", "normal"]
