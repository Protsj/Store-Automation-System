@echo off
docker compose down
docker compose -f docker-compose.yml -f docker-compose.mainline.yml up --build -d
echo Mainline build is running at http://localhost:8080
pause