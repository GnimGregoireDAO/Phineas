import type { PagedResult } from '../vehicles/types'

export interface Message {
  id: string
  conversationId: string
  senderId: string
  content: string
  createdAt: string
  sequenceNumber: number
}

export interface Conversation {
  id: string
  recipientId: string
  recipientDisplayName: string
  createdAt: string
  lastMessage: Message | null
  lastReadSequence: number
  unreadCount: number
}

export interface MessagingUser {
  id: string
  displayName: string
}

export interface CreateConversationInput {
  recipientId: string
}

export interface SendMessageInput {
  content: string
}

export interface MarkAsReadInput {
  lastReadSequence: number
}

export interface MarkAsReadResponse {
  conversationId: string
  lastReadSequence: number
}

export interface PaginationParams {
  page?: number
  pageSize?: number
}

export interface MessagingUserSearchParams extends PaginationParams {
  search?: string
}

export type PagedConversations = PagedResult<Conversation>

export type PagedMessages = PagedResult<Message>

export type PagedMessagingUsers = PagedResult<MessagingUser>

export interface MessageReceivedEvent {
  messageId: string
  conversationId: string
  sequenceNumber: number
}

export interface ConversationCreatedEvent {
  conversationId: string
}

export interface ReadStateUpdatedEvent {
  conversationId: string
  lastReadSequence: number
}

export type MessagingConnectionStatus =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected'

export const MAX_MESSAGE_LENGTH = 4000
