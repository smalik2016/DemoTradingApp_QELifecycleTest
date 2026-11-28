FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/backend/Trading.Api/Trading.Api.csproj src/backend/Trading.Api/
RUN dotnet restore src/backend/Trading.Api/Trading.Api.csproj
COPY src/backend/Trading.Api/ src/backend/Trading.Api/
RUN dotnet publish src/backend/Trading.Api/Trading.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Trading.Api.dll"]
