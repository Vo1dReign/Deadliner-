FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["Deadliner.API/Deadliner.API.csproj", "Deadliner.API/"]
COPY ["Deadliner.Tests/Deadliner.Tests.csproj", "Deadliner.Tests/"]
COPY ["Deadliner.slnx", "./"]

RUN dotnet restore "Deadliner.API/Deadliner.API.csproj"

COPY . .
WORKDIR "/src/Deadliner.API"
RUN dotnet publish "Deadliner.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

RUN dotnet dev-certs https -ep /app/publish/deadliner.pfx -p deadlinerpass

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS="http://+:5216;https://+:7145"
ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_Kestrel__Certificates__Default__Password="deadlinerpass"
ENV ASPNETCORE_Kestrel__Certificates__Default__Path="/app/deadliner.pfx"

EXPOSE 5216
EXPOSE 7145

ENTRYPOINT ["dotnet", "Deadliner.API.dll"]
