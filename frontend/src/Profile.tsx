import { useEffect, useRef, useState, type SubmitEvent } from 'react'
import Draft from './Draft'
import Filter from './Filter'
import { getJson, type Profile as ProfileData, type SearchStatus } from './api'
import Progress from './Progress'

const template = `# Om mig
Kort om vem jag är

# Det här söker jag
Roller, ort och typ av jobb, till exempel LIA eller juniorjobb

# Det här vill jag inte ha
Sådant jag vill slippa

# Kan bra
- Teknik jag är trygg med

# Har testat
- Teknik jag bara har provat

# Projekt
- Namn: vad jag byggde och med vilken teknik

# Utbildning och jobb
- Plats, år och vad jag gjorde

# Språk
- Svenska, engelska`

const cvTemplate = `# Ditt namn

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

async function readCv(file: File) {
  if (/\.(md|txt)$/i.test(file.name)) return file.text()
  const response = await fetch('/api/profile/cv/pdf', {
    method: 'POST',
    headers: { 'Content-Type': 'application/pdf' },
    body: file,
  })
  if (!response.ok) throw new Error()
  const { text }: { text: string } = await response.json()
  return text
}

type Props = {
  search: SearchStatus
  searchFailed: boolean
  onSearch: () => void
}

export default function Profile({ search, searchFailed, onSearch }: Props) {
  const fileInput = useRef<HTMLInputElement>(null)
  const [cv, setCv] = useState('')
  const [content, setContent] = useState<string>()
  const [failed, setFailed] = useState(false)
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    getJson<ProfileData>('/api/profile', controller.signal)
      .then((profile) => {
        setContent(profile.content)
        setCv(profile.cv)
      })
      .catch(() => !controller.signal.aborted && setFailed(true))
    return () => controller.abort()
  }, [])

  async function loadFile(file: File) {
    if (!/\.(md|txt)$/i.test(file.name)) {
      setMessage('Filen måste vara .md eller .txt.')
      return
    }
    setContent(await file.text())
    setMessage('Filen är inläst. Tryck på Spara.')
  }

  async function save(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setMessage('')
    try {
      const response = await fetch('/api/profile', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ content }),
      })
      setMessage(response.ok ? 'Sparat' : 'Profilen kunde inte sparas. Försök igen.')
    } catch {
      setMessage('Profilen kunde inte sparas. Försök igen.')
    }
    setSaving(false)
  }

  return (
    <article>
      <a className="back" href="#">
        ← Alla jobb
      </a>
      <h2>Min profil</h2>
      <Filter />
      {failed && <p role="alert">Profilen kunde inte hämtas. Ladda om sidan.</p>}
      {content === undefined && !failed && <p className="muted">Hämtar profilen …</p>}
      {content !== undefined && (
        <form onSubmit={save}>
          <label>
            Klistra in text eller fil
            <textarea
              rows={24}
              value={content}
              placeholder={template}
              disabled={saving}
              onChange={(event) => {
                setContent(event.target.value)
                setMessage('')
              }}
              onPaste={(event) => {
                const file = event.clipboardData.files[0]
                if (!file) return
                event.preventDefault()
                loadFile(file)
              }}
              onDragOver={(event) => event.preventDefault()}
              onDrop={(event) => {
                const file = event.dataTransfer.files[0]
                if (!file) return
                event.preventDefault()
                loadFile(file)
              }}
            />
          </label>
          <div className="actions">
            <button className="button" disabled={saving}>
              Spara
            </button>
            <button type="button" className="button secondary" disabled={saving} onClick={() => fileInput.current?.click()}>
              Bifoga fil
            </button>
            <input
              ref={fileInput}
              type="file"
              accept=".md,.txt"
              aria-label="Bifoga fil"
              hidden
              onChange={(event) => {
                const file = event.target.files?.[0]
                if (file) loadFile(file)
                event.target.value = ''
              }}
            />
            <span role="status">{message}</span>
          </div>
        </form>
      )}
      {content !== undefined && (
        <section className="search-now">
          <h3>Mitt CV</h3>
          <p className="muted">AI:n skriver om sammanfattningen och ändrar ordningen för varje jobb. Resten lämnas som det är.</p>
          <Draft label="Mitt CV" url="/api/profile/cv" text={cv} placeholder={cvTemplate} readFile={readCv} />
        </section>
      )}
      <section className="search-now">
        <h3>Sök och matcha</h3>
        <p className="muted">Napp söker varje natt kl. 01. Du kan också starta nu med det du har sparat.</p>
        <div className="actions">
          <button type="button" className="button" disabled={search.isRunning} onClick={onSearch}>
            Sök och matcha
          </button>
          <span role="status">{searchFailed && 'Sökningen kunde inte starta. Försök igen.'}</span>
        </div>
        <Progress search={search} />
      </section>
    </article>
  )
}
