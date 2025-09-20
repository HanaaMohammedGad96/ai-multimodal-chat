#!/bin/bash

# AI Multimodal Chat Application Startup Script

echo "🚀 Starting AI Multimodal Chat Application..."

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker first."
    exit 1
fi

# Check if .env file exists
if [ ! -f .env ]; then
    echo "⚠️  .env file not found. Creating from template..."
    cp env.example .env
    echo "📝 Please edit .env file with your API keys before continuing."
    echo "   Required API keys:"
    echo "   - OPENAI_API_KEY"
    echo "   - ANTHROPIC_API_KEY"
    echo "   - GOOGLE_API_KEY"
    echo "   - DEEPSEEK_API_KEY"
    read -p "Press Enter when you've configured the .env file..."
fi

# Load environment variables
export $(cat .env | grep -v '#' | awk '/=/ {print $1}')

echo "🔧 Building and starting services..."

# Build and start all services
docker-compose up --build -d

echo "⏳ Waiting for services to start..."

# Wait for database to be ready
echo "📊 Waiting for PostgreSQL to be ready..."
sleep 10

# Wait for API to be ready
echo "🔌 Waiting for API to be ready..."
until curl -f http://localhost:7001/health > /dev/null 2>&1; do
    echo "   API not ready yet, waiting..."
    sleep 5
done

echo "✅ All services are running!"
echo ""
echo "🌐 Application URLs:"
echo "   Frontend: http://localhost:3000"
echo "   API:      http://localhost:7001"
echo "   Swagger:  http://localhost:7001/swagger"
echo ""
echo "👤 Default Admin Credentials:"
echo "   Email:    admin@aimultimodalchat.com"
echo "   Password: Admin123!"
echo ""
echo "📚 Available AI Models:"
echo "   • GPT-4 (OpenAI)"
echo "   • GPT-4 Turbo (OpenAI)"
echo "   • GPT-3.5 Turbo (OpenAI)"
echo "   • Claude 3 Sonnet (Anthropic)"
echo "   • Claude 3 Haiku (Anthropic)"
echo "   • Gemini Pro (Google)"
echo "   • DeepSeek Chat (DeepSeek)"
echo "   • DALL-E 3 (OpenAI)"
echo ""
echo "🎉 Ready to chat with AI!"
echo ""
echo "To stop the application, run: docker-compose down"
