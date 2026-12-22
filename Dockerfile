# The site. The host supplies the database's connection string as ConnectionStrings__PoolSite.
FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute AS build
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/PoolSite.Core/PoolSite.Core.csproj src/PoolSite.Core/
COPY src/PoolSite.Data/PoolSite.Data.csproj src/PoolSite.Data/
COPY src/PoolSite.Web/PoolSite.Web.csproj src/PoolSite.Web/
RUN dotnet restore src/PoolSite.Web -r linux-x64 -p:PublishReadyToRun=true
COPY src/PoolSite.Core src/PoolSite.Core
COPY src/PoolSite.Data src/PoolSite.Data
COPY src/PoolSite.Web src/PoolSite.Web
# ReadyToRun compiles ahead of time, so a cold start spends less of it in the JIT.
RUN dotnet publish src/PoolSite.Web -c Release -r linux-x64 --self-contained false \
    -p:PublishReadyToRun=true --no-restore -o /app

# "extra" carries the time zones that Central needs.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app .
# Vercel sends traffic to port 80.
ENV ASPNETCORE_HTTP_PORTS=80
ENTRYPOINT ["dotnet", "PoolSite.Web.dll"]
