FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY CloneEbay.Admin.sln ./
COPY src/CloneEbay.Admin.BusinessObjects/CloneEbay.Admin.BusinessObjects.csproj src/CloneEbay.Admin.BusinessObjects/
COPY src/CloneEbay.Admin.DataAccess/CloneEbay.Admin.DataAccess.csproj src/CloneEbay.Admin.DataAccess/
COPY src/CloneEbay.Admin.Services/CloneEbay.Admin.Services.csproj src/CloneEbay.Admin.Services/
COPY src/CloneEbay.Admin.Web/CloneEbay.Admin.Web.csproj src/CloneEbay.Admin.Web/

RUN dotnet restore CloneEbay.Admin.sln

COPY . .
RUN dotnet publish src/CloneEbay.Admin.Web/CloneEbay.Admin.Web.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CloneEbay.Admin.Web.dll"]
