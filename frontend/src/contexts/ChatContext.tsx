import React, { createContext, useContext, useState, ReactNode } from 'react';
import { Conversation, Message, AiModel, ChatRequest } from '../types';
import apiService from '../services/api';

interface ChatContextType {
  conversations: Conversation[];
  currentConversation: Conversation | null;
  messages: Message[];
  availableModels: AiModel[];
  selectedModel: AiModel | null;
  loading: boolean;
  error: string | null;
  
  // Actions
  loadConversations: () => Promise<void>;
  loadMessages: (conversationId: string) => Promise<void>;
  loadAvailableModels: () => Promise<void>;
  selectConversation: (conversation: Conversation | null) => void;
  selectModel: (model: AiModel) => void;
  sendMessage: (request: ChatRequest) => Promise<void>;
  sendMessageStream: (
    request: ChatRequest,
    onMessage: (content: string) => void,
    onComplete: () => void,
    onError: (error: Error) => void
  ) => void;
  clearError: () => void;
}

const ChatContext = createContext<ChatContextType | undefined>(undefined);

export const useChat = () => {
  const context = useContext(ChatContext);
  if (context === undefined) {
    throw new Error('useChat must be used within a ChatProvider');
  }
  return context;
};

interface ChatProviderProps {
  children: ReactNode;
}

export const ChatProvider: React.FC<ChatProviderProps> = ({ children }) => {
  const [conversations, setConversations] = useState<Conversation[]>([]);
  const [currentConversation, setCurrentConversation] = useState<Conversation | null>(null);
  const [messages, setMessages] = useState<Message[]>([]);
  const [availableModels, setAvailableModels] = useState<AiModel[]>([]);
  const [selectedModel, setSelectedModel] = useState<AiModel | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadConversations = async () => {
    try {
      setLoading(true);
      const data = await apiService.getConversations();
      setConversations(data);
    } catch (err) {
      setError(apiService.handleError(err).message);
    } finally {
      setLoading(false);
    }
  };

  const loadMessages = async (conversationId: string) => {
    try {
      setLoading(true);
      const data = await apiService.getMessages(conversationId);
      setMessages(data);
    } catch (err) {
      setError(apiService.handleError(err).message);
    } finally {
      setLoading(false);
    }
  };

  const loadAvailableModels = async () => {
    try {
      setLoading(true);
      const data = await apiService.getAvailableModels();
      setAvailableModels(data);
      
      // Select first model by default
      if (data.length > 0 && !selectedModel) {
        setSelectedModel(data[0]);
      }
    } catch (err) {
      setError(apiService.handleError(err).message);
    } finally {
      setLoading(false);
    }
  };

  const selectConversation = async (conversation: Conversation | null) => {
    setCurrentConversation(conversation);
    
    if (conversation) {
      await loadMessages(conversation.id);
    } else {
      setMessages([]);
    }
  };

  const selectModel = (model: AiModel) => {
    setSelectedModel(model);
  };

  const sendMessage = async (request: ChatRequest) => {
    try {
      setLoading(true);
      setError(null);
      
      const response = await apiService.sendMessage(request);
      
      // Add user message
      const userMessage: Message = {
        id: crypto.randomUUID(),
        role: 'User',
        content: request.prompt,
        inputType: request.inputType as any,
        createdAt: new Date().toISOString(),
      };
      
      // Add assistant response
      const assistantMessage: Message = {
        id: response.messageId,
        role: 'Assistant',
        content: response.content,
        model: response.model,
        createdAt: new Date().toISOString(),
      };
      
      setMessages(prev => [...prev, userMessage, assistantMessage]);
      
      // Reload conversations to update message count
      await loadConversations();
    } catch (err) {
      setError(apiService.handleError(err).message);
    } finally {
      setLoading(false);
    }
  };

  const sendMessageStream = (
    request: ChatRequest,
    onMessage: (content: string) => void,
    onComplete: () => void,
    onError: (error: Error) => void
  ) => {
    setLoading(true);
    setError(null);
    
    // Add user message immediately
    const userMessage: Message = {
      id: crypto.randomUUID(),
      role: 'User',
      content: request.prompt,
      inputType: request.inputType as any,
      createdAt: new Date().toISOString(),
    };
    
    setMessages(prev => [...prev, userMessage]);
    
    // Add placeholder for assistant message
    const assistantMessageId = crypto.randomUUID();
    const assistantMessage: Message = {
      id: assistantMessageId,
      role: 'Assistant',
      content: '',
      model: selectedModel?.modelId,
      createdAt: new Date().toISOString(),
    };
    
    setMessages(prev => [...prev, assistantMessage]);
    
    apiService.sendMessageStream(
      request,
      (response) => {
        setMessages(prev => 
          prev.map(msg => 
            msg.id === assistantMessageId 
              ? { ...msg, content: msg.content + response.content }
              : msg
          )
        );
        onMessage(response.content);
      },
      () => {
        setLoading(false);
        onComplete();
        // Reload conversations to update message count
        loadConversations();
      },
      (error) => {
        setLoading(false);
        setError(error.message);
        onError(error);
      }
    );
  };

  const clearError = () => {
    setError(null);
  };

  const value: ChatContextType = {
    conversations,
    currentConversation,
    messages,
    availableModels,
    selectedModel,
    loading,
    error,
    loadConversations,
    loadMessages,
    loadAvailableModels,
    selectConversation,
    selectModel,
    sendMessage,
    sendMessageStream,
    clearError,
  };

  return <ChatContext.Provider value={value}>{children}</ChatContext.Provider>;
};
