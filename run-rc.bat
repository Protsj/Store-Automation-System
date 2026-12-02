@echo off
docker compose -f docker-compose.yml -f docker-compose.mainline.yml down
docker compose up --build -d
echo RC build is running at http://localhost:8080
pause