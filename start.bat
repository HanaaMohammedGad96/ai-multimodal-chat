@echo off
echo 🚀 Starting AI Multimodal Chat Application...

REM Check if Docker is running
docker info >nul 2>&1
if %errorlevel% neq 0 (
    echo ❌ Docker is not running. Please start Docker first.
    pause
    exit /b 1
)

REM Check if .env file exists
if not exist .env (
    echo ⚠️  .env file not found. Creating from template...
    copy env.example .env
    echo 📝 Please edit .env file with your API keys before continuing.
    echo    Required API keys:
    echo    - OPENAI_API_KEY
    echo    - ANTHROPIC_API_KEY
    echo    - GOOGLE_API_KEY
    echo    - DEEPSEEK_API_KEY
    pause
)

echo 🔧 Building and starting services...

REM Build and start all services
docker-compose up --build -d

echo ⏳ Waiting for services to start...
timeout /t 15 /nobreak >nul

echo ✅ All services are running!
echo.
echo 🌐 Application URLs:
echo    Frontend: http://localhost:3000
echo    API:      http://localhost:7001
echo    Swagger:  http://localhost:7001/swagger
echo.
echo 👤 Default Admin Credentials:
echo    Email:    admin@aimultimodalchat.com
echo    Password: Admin123!
echo.
echo 📚 Available AI Models:
echo    • GPT-4 (OpenAI)
echo    • GPT-4 Turbo (OpenAI)
echo    • GPT-3.5 Turbo (OpenAI)
echo    • Claude 3 Sonnet (Anthropic)
echo    • Claude 3 Haiku (Anthropic)
echo    • Gemini Pro (Google)
echo    • DeepSeek Chat (DeepSeek)
echo    • DALL-E 3 (OpenAI)
echo.
echo 🎉 Ready to chat with AI!
echo.
echo To stop the application, run: docker-compose down
pause
