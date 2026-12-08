import { useRef, useState } from 'react'
import type { Job } from './api'

export default function Letter({ job, onRequested }: { job: Job; onRequested: () => void }) {
  const textarea = useRef<HTMLTextAreaElement>(null)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')

  async function send(method: 'POST' | 'PUT', body?: object) {
    setBusy(true)
    setMessage('')
    const response = await fetch(`/api/jobs/${job.id}/letter`, {
      method,
      headers: { 'Content-Type': 'application/json' },
      body: body && JSON.stringify(body),
    }).catch(() => undefined)
    setBusy(false)
    if (!response?.ok) setMessage('Det gick inte. Försök igen.')
    return response?.ok
  }

  async function write() {
    if (job.letter && !window.confirm('Vill du ersätta brevet med ett nytt utkast?')) return
    if (await send('POST')) onRequested()
  }

  async function save() {
    if (await send('PUT', { text: textarea.current?.value })) setMessage('Sparat')
  }

  function copy() {
    textarea.current?.select()
    setMessage(document.execCommand('copy') ? 'Kopierat' : 'Det gick inte att kopiera.')
  }

  return (
    <section className="letter">
      <h3>Personligt brev</h3>
      {job.letter !== null && (
        <>
          <p className="muted">Läs igenom noga. AI:n kan ha fel eller överdriva.</p>
          <textarea
            key={job.letter}
            ref={textarea}
            rows={18}
            aria-label="Personligt brev"
            defaultValue={job.letter}
            onChange={() => setMessage('')}
          />
        </>
      )}
      {job.letter === null && job.letterRequestedAt && <p className="muted">Brevet skrivs …</p>}
      <div className="actions">
        {job.letter !== null && (
          <>
            <button type="button" className="button" disabled={busy} onClick={save}>
              Spara
            </button>
            <button type="button" className="button secondary" onClick={copy}>
              Kopiera
            </button>
          </>
        )}
        {(job.letter !== null || !job.letterRequestedAt) && (
          <button type="button" className="button secondary" disabled={busy} onClick={write}>
            {job.letter === null ? 'Skriv brev' : 'Skriv om'}
          </button>
        )}
        <span role="status">{message}</span>
      </div>
    </section>
  )
}
