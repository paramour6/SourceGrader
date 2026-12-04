import type { SubmissionFile } from '../types'

/** One row of the file browser: a folder header or a file, indented by depth. */
export type TreeRow =
  | { kind: 'folder'; name: string; path: string; depth: number }
  | { kind: 'file'; name: string; file: SubmissionFile; depth: number }

const byName = (a: string, b: string) => a.localeCompare(b, undefined, { sensitivity: 'base' })

/** Flattens file paths into the rows of an indented tree, with folders before files at every level. */
export function buildTreeRows(files: SubmissionFile[]): TreeRow[] {
  const rows: TreeRow[] = []

  const walk = (group: { file: SubmissionFile; rest: string[] }[], depth: number, parent: string) => {
    const folders = new Map<string, { file: SubmissionFile; rest: string[] }[]>()
    const here: { file: SubmissionFile; name: string }[] = []

    for (const item of group) {
      if (item.rest.length === 1) {
        here.push({ file: item.file, name: item.rest[0] })
      } else {
        const [folder, ...rest] = item.rest
        folders.set(folder, [...(folders.get(folder) ?? []), { file: item.file, rest }])
      }
    }

    for (const folder of [...folders.keys()].sort(byName)) {
      const path = parent ? `${parent}/${folder}` : folder
      rows.push({ kind: 'folder', name: folder, path, depth })
      walk(folders.get(folder)!, depth + 1, path)
    }
    for (const item of here.sort((a, b) => byName(a.name, b.name))) {
      rows.push({ kind: 'file', name: item.name, file: item.file, depth })
    }
  }

  walk(files.map((file) => ({ file, rest: file.path.split('/') })), 0, '')
  return rows
}

/** The first file shown in the tree, which is selected by default. */
export function firstFile(rows: TreeRow[]): SubmissionFile | null {
  const row = rows.find((r) => r.kind === 'file')
  return row?.kind === 'file' ? row.file : null
}
