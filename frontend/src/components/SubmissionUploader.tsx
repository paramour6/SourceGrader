import { useRef, useState, type DragEvent } from 'react'
import { submitAssignment, type UploadItem } from '../api/submissions'
import { errorMessage } from '../api/client'
import { formatSize } from '../lib/format'
import { isIgnoredPath, uploadProblem } from '../lib/uploads'
import type { Submission } from '../types'

/** Props for SubmissionUploader. */
interface Props {
  /** JWT of the logged in student. */
  token: string
  /** Id of the assignment being submitted to. */
  assignmentId: number
  /** The student's existing submission, if any (it is replaced on submit). */
  submission: Submission | null
  /** Called with the saved submission after a successful upload. */
  onSubmitted: (submission: Submission) => void
}

/** Minimal shape of the non-standard FileSystemEntry API used to read dropped folders. */
interface FsEntry {
  /** True for files. */
  isFile: boolean
  /** True for folders. */
  isDirectory: boolean
  /** Full path of the entry starting with "/". */
  fullPath: string
  /** Reads a file entry. */
  file?: (callback: (file: File) => void, error: (err: unknown) => void) => void
  /** Creates a reader for a folder entry. */
  createReader?: () => { readEntries: (callback: (entries: FsEntry[]) => void, error: (err: unknown) => void) => void }
}

/** Reads every file below a dropped file or folder entry. */
async function readEntry(entry: FsEntry): Promise<UploadItem[]> {
  if (entry.isFile) {
    const file = await new Promise<File>((resolve, reject) => entry.file?.(resolve, reject))
    return [{ file, path: entry.fullPath.replace(/^\//, '') }]
  }

  const reader = entry.createReader?.()
  const items: UploadItem[] = []
  // readEntries returns results in batches until it returns an empty list.
  for (;;) {
    const batch = await new Promise<FsEntry[]>((resolve, reject) => reader?.readEntries(resolve, reject))
    if (batch.length === 0) return items
    for (const child of batch) items.push(...await readEntry(child))
  }
}

/** Drop zone and pickers for the source code files of a submission, with optional notes. */
export function SubmissionUploader({ token, assignmentId, submission, onSubmitted }: Props) {
  const filesInput = useRef<HTMLInputElement>(null)
  const folderInput = useRef<HTMLInputElement>(null)
  const [items, setItems] = useState<UploadItem[]>([])
  const [notes, setNotes] = useState(submission?.notes ?? '')
  const [dragging, setDragging] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [justSubmitted, setJustSubmitted] = useState(false)

  // Notes are only editable while files are chosen for a (re)submit.
  const locked = submission !== null && items.length === 0
  const problem = uploadProblem(items)
  const totalSize = items.reduce((sum, item) => sum + item.file.size, 0)

  const addItems = (incoming: UploadItem[]) => {
    setItems((current) => {
      const known = new Set(current.map((i) => i.path))
      return [...current, ...incoming.filter((i) => !isIgnoredPath(i.path) && !known.has(i.path))]
    })
    setJustSubmitted(false)
    setError(null)
  }

  const addFromInput = (list: FileList | null) => {
    if (!list) return
    addItems(Array.from(list).map((file) => ({ file, path: file.webkitRelativePath || file.name })))
  }

  async function handleDrop(event: DragEvent) {
    event.preventDefault()
    setDragging(false)
    const entries = Array.from(event.dataTransfer.items)
      .map((item) => item.webkitGetAsEntry() as FsEntry | null)
      .filter((entry): entry is FsEntry => entry !== null)
    try {
      addItems((await Promise.all(entries.map(readEntry))).flat())
    } catch {
      setError('Unable to read the dropped files.')
    }
  }

  async function handleSubmit() {
    setSubmitting(true)
    setError(null)
    try {
      onSubmitted(await submitAssignment(token, assignmentId, items, notes.trim() || undefined))
      setItems([])
      setJustSubmitted(true)
    } catch (err) {
      setError(errorMessage(err, 'Unable to submit the assignment.'))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <>
      <div
        className={`dropzone${dragging ? ' dropzone-active' : ''}`}
        onDragOver={(e) => { e.preventDefault(); setDragging(true) }}
        onDragLeave={() => setDragging(false)}
        onDrop={handleDrop}
      >
        <p>Drag and drop your source code files, a folder, or a .zip here</p>
        <p className="muted">or</p>
        <div className="button-row">
          <button type="button" className="button-plain" onClick={() => filesInput.current?.click()}>Choose files</button>
          <button type="button" className="button-plain" onClick={() => folderInput.current?.click()}>Choose folder</button>
        </div>
        <input ref={filesInput} type="file" multiple hidden onChange={(e) => { addFromInput(e.target.files); e.target.value = '' }} />
        <input
          ref={folderInput}
          type="file"
          hidden
          // webkitdirectory is not in React's typings but is supported by all major browsers.
          {...{ webkitdirectory: '' }}
          onChange={(e) => { addFromInput(e.target.files); e.target.value = '' }}
        />
      </div>

      {items.length > 0 && (
        <>
          <p className="muted">{items.length} file{items.length === 1 ? '' : 's'}, {formatSize(totalSize)}</p>
          <ul className="file-list">
            {items.map((item) => (
              <li key={item.path}>
                <span className="file-name">{item.path}</span>
                <span className="muted">{formatSize(item.file.size)}</span>
                <button
                  type="button"
                  className="button-icon"
                  aria-label={`Remove ${item.path}`}
                  onClick={() => setItems((current) => current.filter((i) => i !== item))}
                >
                  ×
                </button>
              </li>
            ))}
          </ul>
        </>
      )}

      <label>
        Notes for your instructor (optional)
        <textarea
          rows={3}
          maxLength={2000}
          value={notes}
          readOnly={locked}
          tabIndex={locked ? -1 : undefined}
          className={locked ? 'notes-locked' : undefined}
          onChange={(e) => setNotes(e.target.value)}
        />
      </label>

      {(problem || error) && <p className="error" role="alert">{problem ?? error}</p>}
      {justSubmitted && <p className="notice" role="status">Assignment submitted.</p>}

      <div className="button-row">
        <button type="button" disabled={submitting || items.length === 0 || problem !== null} onClick={handleSubmit}>
          {submission ? 'Resubmit' : 'Submit assignment'}
        </button>
      </div>
      <p className="muted">Plain-text source files only, up to 200 files and 10 MB. Resubmitting replaces your previous files.</p>
    </>
  )
}
