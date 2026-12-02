FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY WebApp.csproj ./
RUN dotnet restore WebApp.csproj

COPY . ./
RUN dotnet publish WebApp.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:80

EXPOSE 80 6061

ENTRYPOINT ["dotnet", "WebApp.dll"]
