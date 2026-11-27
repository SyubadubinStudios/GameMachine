FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/GameMachine.Services/GameMachine.Services.csproj src/GameMachine.Services/
RUN dotnet restore src/GameMachine.Services/GameMachine.Services.csproj
COPY src/GameMachine.Services/ src/GameMachine.Services/
RUN dotnet publish src/GameMachine.Services/GameMachine.Services.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5180
ENV ASPNETCORE_URLS=http://+:5180
ENTRYPOINT ["dotnet", "GameMachine.Services.dll"]
