import React, { useState } from 'react';
import { useChat } from '../contexts/ChatContext';
import { ChevronDownIcon } from '@heroicons/react/20/solid';

const ModelSelector: React.FC = () => {
  const { availableModels, selectedModel, selectModel } = useChat();
  const [isOpen, setIsOpen] = useState(false);

  if (availableModels.length === 0) {
    return null;
  }

  return (
    <div className="relative">
      <button
        type="button"
        className="inline-flex items-center px-3 py-2 border border-gray-300 shadow-sm text-sm leading-4 font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
        onClick={() => setIsOpen(!isOpen)}
      >
        {selectedModel ? selectedModel.name : 'Select Model'}
        <ChevronDownIcon className="ml-2 h-4 w-4" />
      </button>

      {isOpen && (
        <>
          <div
            className="fixed inset-0 z-10"
            onClick={() => setIsOpen(false)}
          />
          <div className="absolute right-0 mt-2 w-80 rounded-md shadow-lg bg-white ring-1 ring-black ring-opacity-5 z-20">
            <div className="py-1 max-h-96 overflow-y-auto">
              {availableModels.map((model) => (
                <button
                  key={model.id}
                  className={`w-full text-left px-4 py-3 text-sm hover:bg-gray-100 ${
                    selectedModel?.id === model.id ? 'bg-primary-50 text-primary-700' : 'text-gray-900'
                  }`}
                  onClick={() => {
                    selectModel(model);
                    setIsOpen(false);
                  }}
                >
                  <div className="flex items-center justify-between">
                    <div>
                      <div className="font-medium">{model.name}</div>
                      <div className="text-xs text-gray-500 mt-1">
                        {model.description}
                      </div>
                      <div className="text-xs text-gray-400 mt-1">
                        Provider: {model.provider} • Max tokens: {model.maxTokens.toLocaleString()}
                      </div>
                    </div>
                    {selectedModel?.id === model.id && (
                      <div className="flex-shrink-0">
                        <svg className="h-4 w-4 text-primary-600" fill="currentColor" viewBox="0 0 20 20">
                          <path fillRule="evenodd" d="M16.707 5.293a1 1 0 010 1.414l-8 8a1 1 0 01-1.414 0l-4-4a1 1 0 011.414-1.414L8 12.586l7.293-7.293a1 1 0 011.414 0z" clipRule="evenodd" />
                        </svg>
                      </div>
                    )}
                  </div>
                </button>
              ))}
            </div>
          </div>
        </>
      )}
    </div>
  );
};

export default ModelSelector;
