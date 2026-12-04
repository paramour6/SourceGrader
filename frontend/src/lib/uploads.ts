/** The most files one submission may contain (also enforced by the server). */
export const MAX_FILES = 200

/** The most bytes one submission may contain (also enforced by the server). */
export const MAX_TOTAL_BYTES = 10 * 1024 * 1024

const IGNORED_FOLDERS = new Set(['__macosx', '.git', 'node_modules'])
const IGNORED_FILES = new Set(['.ds_store', 'thumbs.db'])

/** Whether a path is inside a folder such as node_modules, or is a file such as .DS_Store, that is never submitted. */
export function isIgnoredPath(path: string) {
  const segments = path.replace(/\\/g, '/').split('/').filter(Boolean)
  const name = segments.at(-1)?.toLowerCase() ?? ''
  return IGNORED_FILES.has(name) || segments.slice(0, -1).some((s) => IGNORED_FOLDERS.has(s.toLowerCase()))
}

/** Describes why the chosen files cannot be submitted, or null when they are fine. */
export function uploadProblem(items: { file: { size: number } }[]): string | null {
  if (items.length > MAX_FILES) return `Too many files: ${items.length} (the limit is ${MAX_FILES}).`
  const total = items.reduce((sum, item) => sum + item.file.size, 0)
  if (total > MAX_TOTAL_BYTES) return 'The files are larger than the 10 MB limit.'
  return null
}
