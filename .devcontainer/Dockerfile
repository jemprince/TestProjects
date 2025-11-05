FROM mcr.microsoft.com/dotnet/sdk:8.0

RUN apt-get update && apt-get install -y git zsh curl && \
    curl -fsSL https://deb.nodesource.com/setup_18.x | bash - && \
    apt-get install -y nodejs && \
    rm -rf /var/lib/apt/lists/*

# Install EF Core CLI globally inside dev container
RUN dotnet tool install --global dotnet-ef \
 && echo 'export PATH="$PATH:/root/.dotnet/tools"' >> /root/.bashrc
