FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Project files first, so the package restore layer is cached until a dependency changes.
COPY givingWithLove.sln ./
COPY Web/Web.csproj Web/
COPY Bl/Bl.csproj Bl/
COPY Dal/Dal.csproj Dal/
COPY Bl.Tests/Bl.Tests.csproj Bl.Tests/
RUN dotnet restore Web/Web.csproj

COPY . .
RUN dotnet publish Web/Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# The image listens on plain HTTP inside the container network; the reverse proxy terminates TLS.
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Https__Redirect=false
EXPOSE 8080

# The aspnet image runs as root by default; the built-in non-root user is available from .NET 8.
USER $APP_UID
ENTRYPOINT ["dotnet", "Web.dll"]
