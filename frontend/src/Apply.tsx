import { useState } from 'react'
import { statuses, type Job, type Status } from './api'

function formatDate(date: string) {
  return new Date(date).toLocaleDateString('sv-SE', { day: 'numeric', month: 'short' })
}

export default function Apply({ job, onChanged }: { job: Job; onChanged: () => void }) {
  const [busy, setBusy] = useState(false)
  const [failed, setFailed] = useState(false)

  const email = job.applyEmail && `mailto:${job.applyEmail}?subject=${encodeURIComponent(`Ansökan: ${job.title}`)}`

  async function setStatus(status: Status | null) {
    if (status === null && !window.confirm('Vill du ta bort ansökan och dess historik?')) return
    setBusy(true)
    const response = await fetch(`/api/jobs/${job.id}/status`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ status }),
    }).catch(() => undefined)
    setBusy(false)
    setFailed(!response?.ok)
    if (response?.ok) onChanged()
  }

  return (
    <>
      <div className="actions apply">
        {job.applyUrl ? (
          <a className="button" href={job.applyUrl} target="_blank" rel="noreferrer">
            Sök jobbet
          </a>
        ) : (
          email && (
            <a className="button" href={email}>
              Sök via mejl
            </a>
          )
        )}
        <a className={job.applyUrl || email ? 'button secondary' : 'button'} href={job.url} target="_blank" rel="noreferrer">
          Öppna hos Arbetsförmedlingen
        </a>
        {job.status ? (
          <label className="status">
            Status
            <select
              value={job.status}
              disabled={busy}
              onChange={(event) => setStatus(event.target.value === '' ? null : (event.target.value as Status))}
            >
              {Object.entries(statuses).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
              <option value="">Inte sökt</option>
            </select>
          </label>
        ) : (
          <button type="button" className="button secondary" disabled={busy} onClick={() => setStatus('applied')}>
            Markera som sökt
          </button>
        )}
        <span role="status">{failed && 'Det gick inte. Försök igen.'}</span>
      </div>
      {job.statusHistory.length > 0 && (
        <p className="muted history">
          {job.statusHistory.map((change) => `${statuses[change.status]} ${formatDate(change.at)}`).join(' · ')}
        </p>
      )}
    </>
  )
}
