import type { Contact, Conversation, Message } from '../types'
import { request } from './client'

// Longest allowed message text (also enforced by the server).
export const MAX_MESSAGE_LENGTH = 2500

// Fetches the user's conversations with the latest message of each, newest first.
export const getConversations = (token: string) =>
  request<Conversation[]>('GET', '/api/messages/conversations', { token })

// Fetches the people the user may start a conversation with.
export const getContacts = (token: string) =>
  request<Contact[]>('GET', '/api/messages/contacts', { token })

// Fetches the messages exchanged with a user; with afterId only newer messages are returned. Marks received messages as read.
export const getMessages = (token: string, userId: number, afterId?: number) =>
  request<Message[]>('GET', `/api/messages/conversations/${userId}${afterId === undefined ? '' : `?after=${afterId}`}`, { token })

// Sends a message to a user.
export const sendMessage = (token: string, userId: number, text: string) =>
  request<Message>('POST', `/api/messages/conversations/${userId}`, { token, body: { text } })
