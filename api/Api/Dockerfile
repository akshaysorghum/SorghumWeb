FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Sorghum.sln ./
COPY api/Domain/Sorghum.Domain.csproj api/Domain/
COPY api/Application/Sorghum.Application.csproj api/Application/
COPY api/Infrastructure/Sorghum.Infrastructure.csproj api/Infrastructure/
COPY api/Api/Sorghum.Api.csproj api/Api/
RUN dotnet restore api/Api/Sorghum.Api.csproj
COPY api/ api/
RUN dotnet publish api/Api/Sorghum.Api.csproj --configuration Release --output /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sorghum.Api.dll"]
