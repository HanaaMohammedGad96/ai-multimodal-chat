import axios, { AxiosInstance, AxiosResponse } from 'axios';
import { 
  AuthResponse, 
  LoginRequest, 
  RegisterRequest, 
  AiModel, 
  Conversation, 
  Message, 
  ChatRequest, 
  ChatResponse,
  ApiError 
} from '../types';

class ApiService {
  private api: AxiosInstance;

  constructor() {
    this.api = axios.create({
      baseURL: process.env.REACT_APP_API_URL || 'https://localhost:7001/api',
      headers: {
        'Content-Type': 'application/json',
      },
    });

    // Add request interceptor to include auth token
    this.api.interceptors.request.use(
      (config) => {
        const token = localStorage.getItem('authToken');
        if (token) {
          config.headers.Authorization = `Bearer ${token}`;
        }
        return config;
      },
      (error) => {
        return Promise.reject(error);
      }
    );

    // Add response interceptor to handle auth errors
    this.api.interceptors.response.use(
      (response) => response,
      (error) => {
        if (error.response?.status === 401) {
          localStorage.removeItem('authToken');
          localStorage.removeItem('user');
          window.location.href = '/login';
        }
        return Promise.reject(error);
      }
    );
  }

  // Auth endpoints
  async login(credentials: LoginRequest): Promise<AuthResponse> {
    const response: AxiosResponse<AuthResponse> = await this.api.post('/auth/login', credentials);
    return response.data;
  }

  async register(userData: RegisterRequest): Promise<AuthResponse> {
    const response: AxiosResponse<AuthResponse> = await this.api.post('/auth/register', userData);
    return response.data;
  }

  async logout(): Promise<void> {
    await this.api.post('/auth/logout');
  }

  // Chat endpoints
  async sendMessage(request: ChatRequest): Promise<ChatResponse> {
    const formData = new FormData();
    formData.append('model', request.model);
    formData.append('prompt', request.prompt);
    formData.append('inputType', request.inputType);
    
    if (request.conversationId) {
      formData.append('conversationId', request.conversationId);
    }
    
    if (request.file) {
      formData.append('file', request.file);
    }
    
    if (request.parameters) {
      formData.append('parameters', JSON.stringify(request.parameters));
    }

    const response: AxiosResponse<ChatResponse> = await this.api.post('/chat', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    });
    
    return response.data;
  }

  async sendMessageStream(
    request: ChatRequest,
    onMessage: (response: ChatResponse) => void,
    onComplete: () => void,
    onError: (error: Error) => void
  ): Promise<void> {
    const formData = new FormData();
    formData.append('model', request.model);
    formData.append('prompt', request.prompt);
    formData.append('inputType', request.inputType);
    
    if (request.conversationId) {
      formData.append('conversationId', request.conversationId);
    }
    
    if (request.file) {
      formData.append('file', request.file);
    }
    
    if (request.parameters) {
      formData.append('parameters', JSON.stringify(request.parameters));
    }

    const token = localStorage.getItem('authToken');
    
    try {
      const response = await fetch(`${process.env.REACT_APP_API_URL || 'https://localhost:7001/api'}/chat/stream`, {
        method: 'POST',
        headers: {
          'Authorization': token ? `Bearer ${token}` : '',
        },
        body: formData,
      });

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      const reader = response.body?.getReader();
      if (!reader) {
        throw new Error('No reader available');
      }

      const decoder = new TextDecoder();
      let buffer = '';

      while (true) {
        const { done, value } = await reader.read();
        
        if (done) break;
        
        buffer += decoder.decode(value, { stream: true });
        const lines = buffer.split('\n');
        buffer = lines.pop() || '';

        for (const line of lines) {
          if (line.startsWith('data: ')) {
            const data = line.slice(6);
            
            if (data === '[DONE]') {
              onComplete();
              return;
            }

            try {
              const chatResponse: ChatResponse = JSON.parse(data);
              onMessage(chatResponse);
            } catch (parseError) {
              console.error('Error parsing SSE data:', parseError);
            }
          }
        }
      }
    } catch (error) {
      onError(error as Error);
    }
  }

  // Conversation endpoints
  async getConversations(): Promise<Conversation[]> {
    const response: AxiosResponse<Conversation[]> = await this.api.get('/chat/conversations');
    return response.data;
  }

  async getMessages(conversationId: string): Promise<Message[]> {
    const response: AxiosResponse<Message[]> = await this.api.get(`/chat/conversations/${conversationId}/messages`);
    return response.data;
  }

  // Model endpoints
  async getAvailableModels(): Promise<AiModel[]> {
    const response: AxiosResponse<AiModel[]> = await this.api.get('/chat/models');
    return response.data;
  }

  // Error handling
  handleError(error: any): ApiError {
    if (error.response?.data) {
      return error.response.data;
    }
    
    return {
      message: error.message || 'An unexpected error occurred',
    };
  }
}

export const apiService = new ApiService();
export default apiService;
