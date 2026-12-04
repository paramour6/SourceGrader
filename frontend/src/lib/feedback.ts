/** What a new comment is attached to; lines and columns are 1-based, columns are only set for one line. */
export interface FeedbackTarget {
  /** First line. */
  lineStart: number
  /** Last line. */
  lineEnd: number
  /** First character of the line, for character feedback. */
  columnStart?: number
  /** Last character (inclusive), for character feedback. */
  columnEnd?: number
}

/** A position in the code: a 1-based line and a 0-based character offset within it. */
export interface CodePosition {
  /** The line. */
  line: number
  /** Characters before the position on the line. */
  offset: number
}

/** Turns a text selection (or a click, when both ends are equal) into what the comment applies to. */
export function selectionToTarget(from: CodePosition, to: CodePosition, lineLengths: number[]): FeedbackTarget {
  const [start, end] = from.line < to.line || (from.line === to.line && from.offset <= to.offset) ? [from, to] : [to, from]

  if (start.line !== end.line) {
    // A selection that stops at the very start of a line does not include that line.
    const lineEnd = end.offset === 0 ? end.line - 1 : end.line
    return { lineStart: start.line, lineEnd }
  }

  const length = lineLengths[start.line - 1] ?? 0
  if (start.offset === end.offset) {
    return start.offset < length
      ? { lineStart: start.line, lineEnd: start.line, columnStart: start.offset + 1, columnEnd: start.offset + 1 }
      : { lineStart: start.line, lineEnd: start.line }
  }

  return {
    lineStart: start.line,
    lineEnd: start.line,
    columnStart: start.offset + 1,
    columnEnd: Math.min(end.offset, length),
  }
}

/** Describes the target for the comment box, for example "line 3" or "line 3, characters 5-9". */
export function describeTarget(target: FeedbackTarget) {
  const lines = target.lineStart === target.lineEnd ? `line ${target.lineStart}` : `lines ${target.lineStart}-${target.lineEnd}`
  if (target.columnStart === undefined) return lines
  const columnEnd = target.columnEnd ?? target.columnStart
  return columnEnd === target.columnStart
    ? `${lines}, character ${target.columnStart}`
    : `${lines}, characters ${target.columnStart}-${columnEnd}`
}

/** A run of a line's text, marked when a comment points at it. */
export interface Segment {
  /** The text of the run. */
  text: string
  /** Whether a comment is attached to these characters. */
  marked: boolean
}

/** Splits a line into runs so the characters that comments point at (1-based, inclusive ranges) can be highlighted. */
export function highlightSegments(text: string, ranges: { columnStart: number; columnEnd: number }[]): Segment[] {
  const marked = Array.from(text, () => false)
  for (const range of ranges) {
    for (let column = Math.max(range.columnStart, 1); column <= Math.min(range.columnEnd, text.length); column++) {
      marked[column - 1] = true
    }
  }

  const segments: Segment[] = []
  for (let i = 0; i < text.length; i++) {
    const last = segments.at(-1)
    if (last && last.marked === marked[i]) last.text += text[i]
    else segments.push({ text: text[i], marked: marked[i] })
  }
  return segments
}
