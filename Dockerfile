FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY UserManagementApp.csproj ./
RUN dotnet restore UserManagementApp.csproj

COPY . .
RUN dotnet publish UserManagementApp.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "UserManagementApp.dll"]
