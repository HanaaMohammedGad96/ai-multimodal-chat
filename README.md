# AI Multimodal Chat Application

A full-stack web application similar to ChatGPT that supports multiple AI models (OpenAI, Anthropic, Gemini, DeepSeek) with multimodal capabilities including text, image, audio, and video processing.

## Architecture

- **Backend**: .NET 9 Web API (C#)
- **Database**: PostgreSQL with Entity Framework Core
- **Frontend**: React with TypeScript and Tailwind CSS
- **Authentication**: JWT with ASP.NET Identity
- **AI Providers**: OpenAI, Anthropic, Google Gemini, DeepSeek
- **Deployment**: Docker containers

## Features

### Core Functionality
- ✅ User authentication and authorization
- ✅ Multi-model AI chat interface
- ✅ File upload support (images, audio, video)
- ✅ Streaming responses
- ✅ Conversation history
- ✅ Model selection and switching
- ✅ Responsive web interface

### AI Models Supported
- **OpenAI**: GPT-4, GPT-4 Turbo, GPT-3.5 Turbo, DALL-E 3
- **Anthropic**: Claude 3 Sonnet, Claude 3 Haiku
- **Google**: Gemini Pro
- **DeepSeek**: DeepSeek Chat

### Technical Features
- JWT-based authentication
- PostgreSQL database with EF Core
- Real-time streaming responses
- File upload and processing
- Role-based access control
- Docker containerization
- RESTful API design

## Quick Start

### Prerequisites
- Docker and Docker Compose
- .NET 9 SDK (for local development)
- Node.js 18+ (for local development)

### Environment Setup

1. Clone the repository:
```bash
git clone <repository-url>
cd ai-multimodal-chat
```

2. Create environment file:
```bash
cp .env.example .env
```

3. Edit `.env` file with your API keys:
```env
OPENAI_API_KEY=your_openai_api_key_here
ANTHROPIC_API_KEY=your_anthropic_api_key_here
GOOGLE_API_KEY=your_google_api_key_here
DEEPSEEK_API_KEY=your_deepseek_api_key_here
```

### Running with Docker

1. Start all services:
```bash
docker-compose up -d
```

2. Access the application:
- Frontend: http://localhost:3000
- API: http://localhost:7001
- Database: localhost:5432

3. Default admin credentials:
- Email: admin@aimultimodalchat.com
- Password: Admin123!

### Local Development

#### Backend Setup
```bash
cd src/AiMultimodalChat.API
dotnet restore
dotnet ef database update
dotnet run
```

#### Frontend Setup
```bash
cd frontend
npm install
npm start
```

## Project Structure

```
ai-multimodal-chat/
├── src/
│   ├── AiMultimodalChat.Core/          # Core entities and interfaces
│   ├── AiMultimodalChat.Infrastructure/ # Data access and AI providers
│   └── AiMultimodalChat.API/           # Web API controllers and services
├── frontend/                           # React TypeScript frontend
├── docker-compose.yml                  # Docker orchestration
├── README.md                          # This file
└── .env.example                       # Environment variables template
```

## API Endpoints

### Authentication
- `POST /api/auth/register` - User registration
- `POST /api/auth/login` - User login
- `POST /api/auth/logout` - User logout

### Chat
- `POST /api/chat` - Send message (non-streaming)
- `POST /api/chat/stream` - Send message (streaming)
- `GET /api/chat/conversations` - Get user conversations
- `GET /api/chat/conversations/{id}/messages` - Get conversation messages
- `GET /api/chat/models` - Get available AI models

## Database Schema

### Tables
- **Users** - User accounts and authentication
- **Conversations** - Chat conversation metadata
- **Messages** - Individual chat messages
- **AiModels** - Available AI models configuration

## Configuration

### Backend Configuration
Key settings in `appsettings.json`:
- Database connection string
- JWT settings
- AI provider API keys
- File upload limits

### Frontend Configuration
Key settings in `package.json`:
- API base URL
- Build and development scripts

## Development

### Adding New AI Providers

1. Implement `IAiProvider` interface in `Infrastructure/AiProviders/`
2. Register provider in `Program.cs`
3. Add provider to `AiProviderService`
4. Update seed data with new models

### Database Migrations

```bash
# Create migration
dotnet ef migrations add MigrationName

# Update database
dotnet ef database update

# Remove migration
dotnet ef migrations remove
```

## Deployment

### Production Considerations
- Use environment variables for secrets
- Configure proper CORS policies
- Set up SSL/TLS certificates
- Configure production database
- Set up monitoring and logging
- Configure backup strategies

### Docker Production
```bash
docker-compose -f docker-compose.prod.yml up -d
```

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Support

For support and questions:
- Create an issue in the repository
- Check the documentation
- Review the API documentation at `/swagger` when running locally

## Roadmap

### Planned Features
- [ ] RAG (Retrieval Augmented Generation) support
- [ ] Vector database integration (pgvector)
- [ ] Video generation API support
- [ ] Fine-tuned model support
- [ ] Advanced file processing
- [ ] Conversation export/import
- [ ] API rate limiting
- [ ] Usage analytics and billing
- [ ] Multi-language support
- [ ] Mobile app support
