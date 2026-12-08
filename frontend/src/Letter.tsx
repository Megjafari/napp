import { useState } from 'react'
import Draft from './Draft'
import type { Job } from './api'

export default function Letter({ job, onRequested }: { job: Job; onRequested: () => void }) {
  const [busy, setBusy] = useState(false)
  const [failed, setFailed] = useState(false)

  async function write() {
    if (job.letter !== null && !window.confirm('Vill du ersätta brevet och CV:t med nya utkast?')) return
    setBusy(true)
    const response = await fetch(`/api/jobs/${job.id}/letter`, { method: 'POST' }).catch(() => undefined)
    setBusy(false)
    setFailed(!response?.ok)
    if (response?.ok) onRequested()
  }

  if (job.letter === null && job.letterRequestedAt) return <p className="muted letter">Brev och CV skrivs …</p>

  return (
    <section className="letter">
      {job.letter !== null && (
        <>
          <p className="muted">Läs igenom noga. AI:n kan ha fel eller överdriva. Spara innan du skapar en PDF.</p>
          <h3>Personligt brev</h3>
          <Draft label="Personligt brev" url={`/api/jobs/${job.id}/letter`} text={job.letter}>
            <a className="button secondary" href={`#brev-${job.id}`}>
              Skapa PDF
            </a>
          </Draft>
        </>
      )}
      {job.cv && (
        <>
          <h3>CV</h3>
          <Draft label="CV" url={`/api/jobs/${job.id}/cv`} text={job.cv}>
            <a className="button secondary" href={`#cv-${job.id}`}>
              Skapa PDF
            </a>
          </Draft>
        </>
      )}
      <div className="actions">
        <button type="button" className={job.letter === null ? 'button' : 'button secondary'} disabled={busy} onClick={write}>
          {job.letter === null ? 'Skriv brev och CV' : 'Skriv nya utkast'}
        </button>
        <span role="status">{failed && 'Det gick inte. Försök igen.'}</span>
      </div>
    </section>
  )
}
