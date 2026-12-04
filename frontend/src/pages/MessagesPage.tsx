import { useCallback, useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { getContacts, getConversations, getMessages, MAX_MESSAGE_LENGTH, sendMessage } from '../api/messages'
import { ApiError, errorMessage } from '../api/client'
import { useAuth } from '../auth/useAuth'
import type { Contact, Conversation, Message } from '../types'

// How often the open conversation and the list are refreshed while the tab is visible.
const POLL_MS = 5000

// Conversation list on the left and the chat with the selected person in the middle.
export function MessagesPage() {
  const { token, user, logout } = useAuth()
  const navigate = useNavigate()
  const { userId } = useParams()
  const activeId = userId === undefined ? null : Number(userId)

  const [conversations, setConversations] = useState<Conversation[]>([])
  const [contacts, setContacts] = useState<Contact[] | null>(null)
  const [picking, setPicking] = useState(false)
  const [messages, setMessages] = useState<Message[]>([])
  const [loadedFor, setLoadedFor] = useState<number | null>(null)
  const [draft, setDraft] = useState('')
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const endRef = useRef<HTMLDivElement>(null)
  const lastId = useRef<number | undefined>(undefined)

  const handleFailure = useCallback((err: unknown, fallback: string) => {
    if (err instanceof ApiError && err.status === 401) logout('Your session ended. Please log in again.')
    else setError(errorMessage(err, fallback))
  }, [logout])

  const refreshConversations = useCallback(async () => {
    if (!token) return
    try { setConversations(await getConversations(token)) } catch (err) { handleFailure(err, 'Unable to load your conversations.') }
  }, [token, handleFailure])

  const fetchMessages = useCallback(async (initial: boolean) => {
    if (!token || activeId === null || !Number.isInteger(activeId)) return
    try {
      const incoming = await getMessages(token, activeId, initial ? undefined : lastId.current)
      if (initial) {
        setMessages(incoming)
        setLoadedFor(activeId)
        lastId.current = incoming.at(-1)?.id
      } else if (incoming.length > 0) {
        setMessages((current) => [...current, ...incoming.filter((m) => !current.some((c) => c.id === m.id))])
        lastId.current = incoming.at(-1)?.id
      }
    } catch (err) {
      handleFailure(err, 'Unable to load the messages.')
    }
  }, [token, activeId, handleFailure])

  // Initial load of the list, and of the chat whenever another person is selected.
  useEffect(() => {
    void refreshConversations()
  }, [refreshConversations])
  useEffect(() => {
    lastId.current = undefined
    void fetchMessages(true)
  }, [fetchMessages])

  // Cheap polling: only newer messages are requested, and nothing runs while the tab is hidden.
  useEffect(() => {
    const timer = setInterval(() => {
      if (document.hidden) return
      void refreshConversations()
      void fetchMessages(false)
    }, POLL_MS)
    return () => clearInterval(timer)
  }, [refreshConversations, fetchMessages])

  useEffect(() => { endRef.current?.scrollIntoView({ block: 'end' }) }, [messages])

  async function openPicker() {
    setPicking((open) => !open)
    if (!token || contacts) return
    try { setContacts(await getContacts(token)) } catch (err) { handleFailure(err, 'Unable to load your contacts.') }
  }

  function select(id: number) {
    setPicking(false)
    setError(null)
    setDraft('')
    navigate(`/messages/${id}`)
  }

  async function handleSend() {
    if (!token || activeId === null || !draft.trim()) return
    setSending(true)
    setError(null)
    try {
      const sent = await sendMessage(token, activeId, draft)
      setMessages((current) => [...current, sent])
      lastId.current = sent.id
      setDraft('')
      void refreshConversations()
    } catch (err) {
      handleFailure(err, 'Unable to send the message.')
    } finally {
      setSending(false)
    }
  }

  const known = new Map<number, string>([
    ...(contacts ?? []).map((c) => [c.id, c.name] as const),
    ...conversations.map((c) => [c.with.id, c.with.name] as const),
  ])
  const activeName = activeId === null ? null : (known.get(activeId) ?? messages.find((m) => m.senderId === activeId)?.senderName ?? 'Conversation')
  const ready = activeId !== null && loadedFor === activeId
  const startable = (contacts ?? []).filter((c) => !conversations.some((v) => v.with.id === c.id))

  return (
    <div className="messages">
      <aside className="conversation-panel">
        <button type="button" onClick={openPicker}>{picking ? 'Close' : 'New message'}</button>
        {picking && (
          <ul className="conversation-list">
            {contacts === null && <li className="muted">Loading…</li>}
            {contacts !== null && startable.length === 0 && <li className="muted">Nobody new to message. You can only message people you share a course with.</li>}
            {startable.map((c) => (
              <li key={c.id}><button type="button" className="conversation-item" onClick={() => select(c.id)}>{c.name}</button></li>
            ))}
          </ul>
        )}
        <ul className="conversation-list">
          {conversations.length === 0 && !picking && <li className="muted">No conversations yet.</li>}
          {conversations.map((c) => (
            <li key={c.with.id}>
              <button type="button" className={`conversation-item${c.with.id === activeId ? ' conversation-active' : ''}`} onClick={() => select(c.with.id)}>
                {c.with.role === 'Instructor' ? 'Prof. ' : ''}{c.with.name}
                <span className="conversation-preview">{c.lastMessage.text}</span>
              </button>
            </li>
          ))}
        </ul>
      </aside>

      <section className="chat">
        {activeId === null || !Number.isInteger(activeId) ? (
          <p className="muted chat-empty">Select a conversation or start a new message.</p>
        ) : (
          <>
            <h2 className="chat-title">{activeName}</h2>
            <div className="chat-log" aria-live="polite">
              {ready && messages.length === 0 && <p className="muted">No messages yet. Say hello below.</p>}
              {messages.map((m) => {
                const mine = m.senderId === user?.id
                return (
                  <div key={m.id} className={`bubble ${mine ? 'bubble-mine' : 'bubble-theirs'}`}>
                    <span className="bubble-text">{m.text}</span>
                    <span className="bubble-meta">
                      {new Date(m.sentAt).toLocaleString()}{mine && ` · ${m.isRead ? 'Read' : 'Sent'}`}
                    </span>
                  </div>
                )
              })}
              <div ref={endRef} />
            </div>

            {error && <p className="error" role="alert">{error}</p>}
            <textarea
              className="chat-input"
              rows={3}
              maxLength={MAX_MESSAGE_LENGTH}
              placeholder="Write a message…"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); void handleSend() }
              }}
            />
            <div className="chat-actions">
              <span className="muted" aria-label="Characters used">{draft.length}/{MAX_MESSAGE_LENGTH}</span>
              <button type="button" disabled={sending || !draft.trim()} onClick={handleSend}>Send</button>
            </div>
          </>
        )}
      </section>
    </div>
  )
}
