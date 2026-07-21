FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["ApiRequestZuir/ApiRequestZuir.csproj", "ApiRequestZuir/"]
RUN dotnet restore "ApiRequestZuir/ApiRequestZuir.csproj"

COPY . .
WORKDIR /src/ApiRequestZuir
RUN dotnet publish "ApiRequestZuir.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
COPY README.md /README.md

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ApiRequestZuir.dll"]
