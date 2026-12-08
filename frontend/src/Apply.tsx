import { useState } from 'react'
import type { Job } from './api'

export default function Apply({ job, onChanged }: { job: Job; onChanged: () => void }) {
  const [busy, setBusy] = useState(false)
  const [failed, setFailed] = useState(false)

  const email = job.applyEmail && `mailto:${job.applyEmail}?subject=${encodeURIComponent(`Ansökan: ${job.title}`)}`

  async function toggle() {
    setBusy(true)
    const response = await fetch(`/api/jobs/${job.id}/applied`, { method: job.appliedAt ? 'DELETE' : 'PUT' }).catch(() => undefined)
    setBusy(false)
    setFailed(!response?.ok)
    if (response?.ok) onChanged()
  }

  return (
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
      <button type="button" className="button secondary" disabled={busy} onClick={toggle}>
        {job.appliedAt ? 'Ångra sökt' : 'Markera som sökt'}
      </button>
      <span role="status">
        {failed ? 'Det gick inte. Försök igen.' : job.appliedAt && `Sökt ${new Date(job.appliedAt).toLocaleDateString('sv-SE')}`}
      </span>
    </div>
  )
}
