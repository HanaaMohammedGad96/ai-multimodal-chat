FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["AiMultimodalChat.API/AiMultimodalChat.API.csproj", "AiMultimodalChat.API/"]
COPY ["AiMultimodalChat.Core/AiMultimodalChat.Core.csproj", "AiMultimodalChat.Core/"]
COPY ["AiMultimodalChat.Infrastructure/AiMultimodalChat.Infrastructure.csproj", "AiMultimodalChat.Infrastructure/"]
RUN dotnet restore "AiMultimodalChat.API/AiMultimodalChat.API.csproj"
COPY . .
WORKDIR "/src/AiMultimodalChat.API"
RUN dotnet build "AiMultimodalChat.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AiMultimodalChat.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AiMultimodalChat.API.dll"]
