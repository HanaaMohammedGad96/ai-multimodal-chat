export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
}

export interface AuthResponse {
  token: string;
  user: User;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
}

export interface AiModel {
  id: string;
  name: string;
  modelId: string;
  provider: string;
  description: string;
  maxTokens: number;
  costPerToken: number;
  capabilities: string[];
}

export interface Conversation {
  id: string;
  title: string;
  createdAt: string;
  updatedAt?: string;
  messageCount: number;
}

export interface Message {
  id: string;
  role: 'User' | 'Assistant' | 'System';
  content: string;
  inputType?: 'Text' | 'Image' | 'Audio' | 'Video';
  model?: string;
  fileName?: string;
  mimeType?: string;
  createdAt: string;
}

export interface ChatRequest {
  model: string;
  prompt: string;
  inputType: string;
  conversationId?: string;
  file?: File;
  parameters?: Record<string, any>;
}

export interface ChatResponse {
  content: string;
  model?: string;
  messageId: string;
  conversationId: string;
  cost?: number;
  tokensUsed?: number;
  isComplete: boolean;
  error?: string;
}

export interface ApiError {
  message: string;
  errors?: Record<string, string[]>;
}
