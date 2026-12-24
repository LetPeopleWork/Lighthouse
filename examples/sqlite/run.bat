@echo off

docker pull ghcr.io/letpeoplework/lighthouse:latest

REM Docker volumes, not folders from this directory: the image runs as a non-root user and cannot
REM write a directory owned by whoever ran this script.
docker run -v lighthouse-data:/app/data -v lighthouse-logs:/app/logs -e "Database__ConnectionString=Data Source=/app/data/LighthouseAppContext.db" -p 8080:80 -d --restart always ghcr.io/letpeoplework/lighthouse:latest
