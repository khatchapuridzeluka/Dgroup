FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY Directory.Build.props stylecop.json .editorconfig global.json ./
COPY src/Dgroup.Domain/Dgroup.Domain.csproj src/Dgroup.Domain/
COPY src/Dgroup.Application/Dgroup.Application.csproj src/Dgroup.Application/
COPY src/Dgroup.Infrastructure/Dgroup.Infrastructure.csproj src/Dgroup.Infrastructure/
COPY src/Dgroup.WebAPI/Dgroup.WebAPI.csproj src/Dgroup.WebAPI/
RUN dotnet restore src/Dgroup.WebAPI/Dgroup.WebAPI.csproj
COPY src/ src/
RUN dotnet publish src/Dgroup.WebAPI/Dgroup.WebAPI.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN mkdir -p /data && chown $APP_UID /data
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Dgroup.WebAPI.dll"]
