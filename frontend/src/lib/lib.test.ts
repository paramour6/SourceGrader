import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { SubmissionFile } from '../types.ts'
import { describeTarget, highlightSegments, selectionToTarget } from './feedback.ts'
import { buildTreeRows, firstFile } from './fileTree.ts'
import { formatSize } from './format.ts'
import { isIgnoredPath, uploadProblem } from './uploads.ts'

const file = (id: number, path: string): SubmissionFile => ({ id, path, sizeBytes: 1, fileUrl: `blob/${path}` })

test('buildTreeRows lists folders before files and indents by depth', () => {
  const rows = buildTreeRows([file(1, 'README.md'), file(2, 'src/index.ts'), file(3, 'src/lib/util.ts'), file(4, 'src/api.ts'), file(5, 'public/favicon.ico')])

  assert.deepEqual(
    rows.map((r) => `${r.depth}:${r.kind}:${r.name}`),
    ['0:folder:public', '1:file:favicon.ico', '0:folder:src', '1:folder:lib', '2:file:util.ts', '1:file:api.ts', '1:file:index.ts', '0:file:README.md'],
  )
  assert.equal(firstFile(rows)?.path, 'public/favicon.ico')
  assert.equal(firstFile([]), null)
})

test('selectionToTarget maps clicks, selections within a line, and multi-line selections', () => {
  const lengths = [10, 0, 6]

  assert.deepEqual(selectionToTarget({ line: 1, offset: 4 }, { line: 1, offset: 4 }, lengths), { lineStart: 1, lineEnd: 1, columnStart: 5, columnEnd: 5 })
  assert.deepEqual(selectionToTarget({ line: 1, offset: 10 }, { line: 1, offset: 10 }, lengths), { lineStart: 1, lineEnd: 1 })
  assert.deepEqual(selectionToTarget({ line: 1, offset: 8 }, { line: 1, offset: 2 }, lengths), { lineStart: 1, lineEnd: 1, columnStart: 3, columnEnd: 8 })
  assert.deepEqual(selectionToTarget({ line: 1, offset: 3 }, { line: 3, offset: 2 }, lengths), { lineStart: 1, lineEnd: 3 })
  assert.deepEqual(selectionToTarget({ line: 1, offset: 3 }, { line: 3, offset: 0 }, lengths), { lineStart: 1, lineEnd: 2 })
})

test('describeTarget words lines and characters', () => {
  assert.equal(describeTarget({ lineStart: 3, lineEnd: 3 }), 'line 3')
  assert.equal(describeTarget({ lineStart: 3, lineEnd: 5 }), 'lines 3-5')
  assert.equal(describeTarget({ lineStart: 3, lineEnd: 3, columnStart: 5, columnEnd: 5 }), 'line 3, character 5')
  assert.equal(describeTarget({ lineStart: 3, lineEnd: 3, columnStart: 5, columnEnd: 9 }), 'line 3, characters 5-9')
})

test('highlightSegments marks the commented characters', () => {
  assert.deepEqual(highlightSegments('abcdef', [{ columnStart: 2, columnEnd: 3 }, { columnStart: 6, columnEnd: 9 }]), [
    { text: 'a', marked: false },
    { text: 'bc', marked: true },
    { text: 'de', marked: false },
    { text: 'f', marked: true },
  ])
  assert.deepEqual(highlightSegments('', [{ columnStart: 1, columnEnd: 1 }]), [])
})

test('upload helpers ignore junk folders and enforce the limits', () => {
  assert.equal(isIgnoredPath('proj/node_modules/x/index.js'), true)
  assert.equal(isIgnoredPath('src/.DS_Store'), true)
  assert.equal(isIgnoredPath('src/index.ts'), false)

  assert.equal(uploadProblem([{ file: { size: 5 } }]), null)
  assert.match(uploadProblem([{ file: { size: 11 * 1024 * 1024 } }]) ?? '', /10 MB/)
  assert.match(uploadProblem(Array.from({ length: 201 }, () => ({ file: { size: 1 } }))) ?? '', /Too many/)
})

test('formatSize picks a readable unit', () => {
  assert.equal(formatSize(512), '512 B')
  assert.equal(formatSize(1536), '1.5 KB')
  assert.equal(formatSize(3 * 1024 * 1024), '3.0 MB')
})
