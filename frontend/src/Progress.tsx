import type { SearchStatus } from './api'

export default function Progress({ search }: { search: SearchStatus }) {
  if (!search.isRunning) return null

  const matching = search.total > 0 && search.matched < search.total
  const text = matching ? `Matchar jobb ${search.matched + 1} av ${search.total}` : search.total > 0 ? 'Blir klar …' : 'Söker efter jobb …'

  return (
    <label className="progress">
      {text}
      {search.total > 0 ? <progress value={search.matched} max={search.total} /> : <progress />}
    </label>
  )
}
