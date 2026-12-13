# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Dumbo.Api/Dumbo.Api.csproj src/Dumbo.Api/
RUN dotnet restore src/Dumbo.Api/Dumbo.Api.csproj

COPY src/Dumbo.Api/ src/Dumbo.Api/
RUN dotnet publish src/Dumbo.Api/Dumbo.Api.csproj \
    --configuration Release --no-restore --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish ./

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Dumbo.Api.dll"]
