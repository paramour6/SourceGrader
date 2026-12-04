import { useMemo, type MouseEvent } from 'react'
import { highlightSegments, selectionToTarget, type FeedbackTarget } from '../lib/feedback'
import type { Feedback } from '../types'

/** Props for CodeView. */
interface Props {
  /** The text of the file. */
  text: string
  /** Comments on this file. */
  feedback: Feedback[]
  /** The part of the code a new comment would be attached to. */
  target: FeedbackTarget | null
  /** Called when the reviewer picks lines or characters; omit for a read-only view. */
  onTargetChange?: (target: FeedbackTarget) => void
  /** Called when the reviewer deletes a comment; omit to hide the delete buttons. */
  onDeleteFeedback?: (feedback: Feedback) => void
}

/** The element of a line's text that a DOM node is inside, if any. */
function lineElementOf(node: Node | null): HTMLElement | null {
  const element = node instanceof Element ? node : node?.parentElement
  return element?.closest<HTMLElement>('[data-line]') ?? null
}

/** Number of characters between the start of the line element and a point inside it. */
function offsetInLine(line: HTMLElement, node: Node, offset: number) {
  const range = document.createRange()
  range.selectNodeContents(line)
  range.setEnd(node, offset)
  return range.toString().length
}

/** Line-numbered source code with inline comments; lines and characters can be picked to attach a new comment. */
export function CodeView({ text, feedback, target, onTargetChange, onDeleteFeedback }: Props) {
  const lines = useMemo(() => {
    const split = text.split(/\r?\n/)
    // A trailing newline does not start another line.
    return split.length > 1 && split.at(-1) === '' ? split.slice(0, -1) : split
  }, [text])

  const fileComments = feedback.filter((f) => f.lineStart === null)

  function handleMouseUp() {
    if (!onTargetChange) return
    const selection = window.getSelection()
    if (!selection || !selection.anchorNode || !selection.focusNode) return
    const anchorLine = lineElementOf(selection.anchorNode)
    const focusLine = lineElementOf(selection.focusNode)
    if (!anchorLine || !focusLine) return

    onTargetChange(selectionToTarget(
      { line: Number(anchorLine.dataset.line), offset: offsetInLine(anchorLine, selection.anchorNode, selection.anchorOffset) },
      { line: Number(focusLine.dataset.line), offset: offsetInLine(focusLine, selection.focusNode, selection.focusOffset) },
      lines.map((l) => l.length),
    ))
  }

  function handleGutterClick(event: MouseEvent, line: number) {
    if (!onTargetChange) return
    window.getSelection()?.removeAllRanges()
    onTargetChange(event.shiftKey && target
      ? { lineStart: Math.min(target.lineStart, line), lineEnd: Math.max(target.lineEnd, line) }
      : { lineStart: line, lineEnd: line })
  }

  const renderComment = (comment: Feedback) => (
    <div key={comment.id} className="comment">
      <div className="comment-body">
        <span className="comment-location">
          {comment.lineStart === null ? 'File' : comment.lineStart === comment.lineEnd ? `Line ${comment.lineStart}` : `Lines ${comment.lineStart}-${comment.lineEnd}`}
          {comment.columnStart !== null && ` · char ${comment.columnStart}${comment.columnEnd !== comment.columnStart ? `-${comment.columnEnd}` : ''}`}
        </span>
        <span>{comment.message}</span>
      </div>
      {onDeleteFeedback && (
        <button type="button" className="button-icon" aria-label="Delete comment" title="Delete comment" onClick={() => onDeleteFeedback(comment)}>×</button>
      )}
    </div>
  )

  return (
    <div className="code-view" onMouseUp={handleMouseUp}>
      {fileComments.length > 0 && <div className="comment-group">{fileComments.map(renderComment)}</div>}
      {lines.map((line, index) => {
        const number = index + 1
        const selected = target !== null && number >= target.lineStart && number <= target.lineEnd
        const ranges = feedback
          .filter((f) => f.lineStart === number && f.columnStart !== null)
          .map((f) => ({ columnStart: f.columnStart!, columnEnd: f.columnEnd ?? f.columnStart! }))
        const comments = feedback.filter((f) => f.lineStart !== null && (f.lineEnd ?? f.lineStart) === number)

        return (
          <div key={number}>
            <div className={`code-line${selected ? ' code-line-selected' : ''}${comments.length > 0 ? ' code-line-commented' : ''}`}>
              <button
                type="button"
                className="line-number"
                disabled={!onTargetChange}
                aria-label={`Select line ${number}`}
                onClick={(e) => handleGutterClick(e, number)}
              >
                {number}
              </button>
              <code className="line-text" data-line={number}>
                {highlightSegments(line, ranges).map((segment, i) =>
                  segment.marked ? <mark key={i}>{segment.text}</mark> : <span key={i}>{segment.text}</span>)}
              </code>
            </div>
            {comments.length > 0 && <div className="comment-group">{comments.map(renderComment)}</div>}
          </div>
        )
      })}
    </div>
  )
}
