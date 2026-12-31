FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
COPY NetGearLTE/*.csproj ./NetGearLTE/
COPY NetGearLTE.Library/*.csproj ./NetGearLTE.Library/
RUN dotnet restore NetGearLTE
COPY NetGearLTE/ ./NetGearLTE/
COPY NetGearLTE.Library/ ./NetGearLTE.Library/
RUN dotnet publish NetGearLTE -c Release -o out

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/out ./
ENTRYPOINT ["dotnet", "NetGearLTE.dll"]
