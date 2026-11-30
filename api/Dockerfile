FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Restore first, in its own layer, so code changes don't re-download packages.
COPY Lattice.Api/Lattice.Api.csproj Lattice.Api/
RUN dotnet restore Lattice.Api/Lattice.Api.csproj
COPY Lattice.Api/ Lattice.Api/
RUN dotnet publish Lattice.Api/Lattice.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Lattice.Api.dll"]
