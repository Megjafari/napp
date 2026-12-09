import { useRef, useState } from 'react'
import Draft from './Draft'
import type { Cv } from './api'

const template = `# Ditt namn

E-post · LinkedIn · GitHub

## Sammanfattning

Kort om dig

## Kompetenser

- Backend: C#, .NET

## Projekt

### Projektets namn
- Vad du byggde

## Arbetslivserfarenhet

### Roll, företag, år
- Vad du gjorde

## Utbildning

### Utbildning, skola, år`

type Props = {
  language: 'sv' | 'en'
  title: string
  cv?: Cv
  onChanged: () => void
}

export default function CvSlot({ language, title, cv, onChanged }: Props) {
  const fileInput = useRef<HTMLInputElement>(null)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')

  async function attach(file: File) {
    const type = /\.pdf$/i.test(file.name) ? 'application/pdf' : /\.(md|txt)$/i.test(file.name) ? 'text/plain' : ''
    if (!type) {
      setMessage('Välj en PDF, .md eller .txt.')
      return
    }
    setBusy(true)
    setMessage('Läser filen. Det kan ta en minut …')
    const response = await fetch(`/api/cvs/${language}/file?name=${encodeURIComponent(file.name)}`, {
      method: 'POST',
      headers: { 'Content-Type': type },
      body: file,
    }).catch(() => undefined)
    setBusy(false)
    setMessage(response?.ok ? 'Sparat. Kontrollera gärna texten.' : 'Filen kunde inte läsas. Välj en PDF med text, eller en .md- eller .txt-fil.')
    if (response?.ok) onChanged()
  }

  async function remove() {
    if (!window.confirm(`Vill du ta bort ${title.toLowerCase()}?`)) return
    const response = await fetch(`/api/cvs/${language}`, { method: 'DELETE' }).catch(() => undefined)
    setMessage(response?.ok ? '' : 'Det gick inte att ta bort.')
    if (response?.ok) onChanged()
  }

  return (
    <div className="cv-slot">
      <h4>{title}</h4>
      <p className="muted">
        {cv?.fileName ? (
          <>
            {cv.fileName} ·{' '}
            <a href={`/api/cvs/${language}/file`} target="_blank" rel="noreferrer">
              Öppna
            </a>
          </>
        ) : cv?.text ? (
          'Inklistrad text'
        ) : (
          'Inget CV än'
        )}
      </p>
      <div className="actions">
        <button type="button" className="button secondary" disabled={busy} onClick={() => fileInput.current?.click()}>
          {cv?.fileName ? 'Byt fil' : 'Bifoga fil'}
        </button>
        {cv?.text && (
          <button type="button" className="button secondary" disabled={busy} onClick={remove}>
            Ta bort
          </button>
        )}
        <input
          ref={fileInput}
          type="file"
          accept=".pdf,.md,.txt"
          aria-label={`Bifoga ${title.toLowerCase()}`}
          hidden
          onChange={(event) => {
            const file = event.target.files?.[0]
            if (file) attach(file)
            event.target.value = ''
          }}
        />
        <span role="status">{message}</span>
      </div>
      <details>
        <summary>{cv?.text ? 'Visa text' : 'Klistra in text i stället'}</summary>
        <Draft label={title} url={`/api/cvs/${language}`} text={cv?.text ?? ''} placeholder={template} onSaved={onChanged} />
      </details>
    </div>
  )
}
