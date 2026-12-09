import { useEffect, useState, useSyncExternalStore } from 'react'
import { formatMeta, getJson, statuses, type JobSummary, type SearchStatus } from './api'
import JobDetail from './JobDetail'
import Profile from './Profile'
import PrintPage from './PrintPage'
import Progress from './Progress'

function subscribe(onChange: () => void) {
  window.addEventListener('hashchange', onChange)
  return () => window.removeEventListener('hashchange', onChange)
}

export default function App() {
  const selectedId = useSyncExternalStore(subscribe, () => window.location.hash.slice(1))
  const [jobs, setJobs] = useState<JobSummary[]>()
  const [failed, setFailed] = useState(false)
  const [search, setSearch] = useState<SearchStatus>({ isRunning: false, matched: 0, total: 0 })
  const [searchFailed, setSearchFailed] = useState(false)
  const [query, setQuery] = useState('')
  const [listVersion, setListVersion] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    const load = () =>
      Promise.all([
        getJson<JobSummary[]>('/api/jobs', controller.signal),
        getJson<SearchStatus>('/api/search', controller.signal),
      ])
        .then(([jobs, search]) => {
          setJobs(jobs)
          setSearch(search)
          setFailed(false)
        })
        .catch(() => !controller.signal.aborted && setFailed(true))

    load()
    const timer = search.isRunning ? setInterval(load, 3000) : undefined
    return () => {
      controller.abort()
      clearInterval(timer)
    }
  }, [search.isRunning, listVersion])

  async function searchNow() {
    const response = await fetch('/api/search', { method: 'POST' }).catch(() => undefined)
    setSearchFailed(!response?.ok)
    if (response?.ok) setSearch({ isRunning: true, matched: 0, total: 0 })
  }

  const visible = jobs?.filter((job) =>
    `${job.title} ${job.employer}`.toLowerCase().includes(query.trim().toLowerCase()),
  )

  const print = selectedId.match(/^(cv|brev)-(\d+)$/)
  if (print) return <PrintPage kind={print[1] as 'cv' | 'brev'} id={print[2]} />

  return (
    <div className={selectedId ? 'layout has-selection' : 'layout'}>
      <aside>
        <header>
          <h1>
            <img src="/logo.png" alt="" width="36" height="36" />
            Napp
          </h1>
          <a className="profile-link" href="#profil" aria-current={selectedId === 'profil' ? 'page' : undefined}>
            Min profil
          </a>
          <input
            type="search"
            aria-label="Sök på titel eller företag"
            placeholder="Sök på titel eller företag"
            value={query}
            onChange={(event) => setQuery(event.target.value)}
          />
          <p className="muted" role="status">
            {visible ? `${visible.length} jobb` : !failed && 'Hämtar jobb …'}
          </p>
          <Progress search={search} />
        </header>
        {failed && <p role="alert">Jobben kunde inte hämtas. Ladda om sidan.</p>}
        <ul>
          {visible?.map((job) => (
            <li key={job.id}>
              <a href={`#${job.id}`} aria-current={String(job.id) === selectedId || undefined}>
                <strong>{job.title}</strong>
                <span className="muted">{formatMeta(job)}</span>
                <span className="score">
                  {[job.matchScore !== null && `${job.matchScore} % match`, job.status ? statuses[job.status] : job.hasLetter ? 'Brev klart' : job.isSelected && 'Vald'].filter(Boolean).join(' · ')}
                </span>
              </a>
            </li>
          ))}
        </ul>
      </aside>
      <main>
        {!selectedId && <p className="muted empty">Välj ett jobb i listan</p>}
        {selectedId === 'profil' && <Profile search={search} searchFailed={searchFailed} onSearch={searchNow} />}
        {selectedId && selectedId !== 'profil' && <JobDetail key={selectedId} id={selectedId} onChanged={() => setListVersion((current) => current + 1)} />}
      </main>
    </div>
  )
}
