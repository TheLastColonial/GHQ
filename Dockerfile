# Build the client
FROM node:22-alpine AS client
WORKDIR /src/client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

# Build and publish the server
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src
COPY GHQ.slnx ./
COPY src/GHQ.Core/GHQ.Core.csproj src/GHQ.Core/
COPY src/GHQ.Server/GHQ.Server.csproj src/GHQ.Server/
RUN dotnet restore src/GHQ.Server/GHQ.Server.csproj
COPY src/ src/
COPY --from=client /src/src/GHQ.Server/wwwroot src/GHQ.Server/wwwroot
RUN dotnet publish src/GHQ.Server/GHQ.Server.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=server /app ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "GHQ.Server.dll"]
