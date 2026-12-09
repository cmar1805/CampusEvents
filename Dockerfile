FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["CampusEvents.csproj", "./"]
RUN dotnet restore "./CampusEvents.csproj"
COPY . .
RUN dotnet publish "./CampusEvents.csproj" --configuration Release --output /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["sh", "-c", "dotnet CampusEvents.dll --urls http://0.0.0.0:${PORT:-8080}"]
