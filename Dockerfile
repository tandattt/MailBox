FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Mailbox.csproj ./
RUN dotnet restore Mailbox.csproj
COPY . ./
RUN dotnet publish Mailbox.csproj -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN mkdir -p /app/App_Data/keys && chown -R app:app /app/App_Data
COPY --from=build --chown=app:app /out ./
USER app

ENV ASPNETCORE_URLS=http://+:5010
EXPOSE 5010
ENTRYPOINT ["dotnet", "Mailbox.dll"]
