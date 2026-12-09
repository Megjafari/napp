import { useState } from 'react'
import Draft from './Draft'
import type { Job } from './api'

function mentions(text: string, word: string) {
  const escaped = word.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  return new RegExp(`(^|[^\\p{L}\\p{N}])${escaped}($|[^\\p{L}\\p{N}])`, 'iu').test(text)
}

function findRisks(job: Job) {
  if (!job.letter) return []
  const letter = job.letter
  const missing = job.requirements
    .filter((requirement) => requirement.profileLine === null && mentions(letter, requirement.name))
    .map((requirement) => `Brevet nämner ${requirement.name}, som saknas i din profil.`)
  const production = /produktion|production/i.test(letter) ? ['Brevet nämner produktion. Kontrollera att det stämmer.'] : []
  return [...missing, ...production]
}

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
          {findRisks(job).length > 0 && (
            <ul className="warning" role="alert">
              {findRisks(job).map((risk) => (
                <li key={risk}>{risk}</li>
              ))}
            </ul>
          )}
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
