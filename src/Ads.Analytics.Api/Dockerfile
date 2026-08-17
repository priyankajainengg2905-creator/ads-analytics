FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Ads.Analytics.Api/Ads.Analytics.Api.csproj src/Ads.Analytics.Api/
RUN dotnet restore src/Ads.Analytics.Api/Ads.Analytics.Api.csproj
COPY src/ src/
RUN dotnet publish src/Ads.Analytics.Api/Ads.Analytics.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0-jammy-chiseled AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_gcServer=1
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Ads.Analytics.Api.dll"]
