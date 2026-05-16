FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files trước để cache layer
COPY ["SIFTSentinel.API/SIFTSentinel.API.csproj", "SIFTSentinel.API/"]
COPY ["SIFTSentinel.Agent/SIFTSentinel.Agent.csproj", "SIFTSentinel.Agent/"]
COPY ["SIFTSentinel.MCP/SIFTSentinel.MCP.csproj", "SIFTSentinel.MCP/"]
COPY ["SIFTSentinel.Logging/SIFTSentinel.Logging.csproj", "SIFTSentinel.Logging/"]
COPY ["SIFTSentinel.Shared/SIFTSentinel.Shared.csproj", "SIFTSentinel.Shared/"]
RUN dotnet restore "SIFTSentinel.API/SIFTSentinel.API.csproj"

# Copy toàn bộ source
COPY . .
RUN dotnet build "SIFTSentinel.API/SIFTSentinel.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SIFTSentinel.API/SIFTSentinel.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SIFTSentinel.API.dll"]
