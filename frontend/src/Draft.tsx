import { useState, useRef, type ReactNode } from 'react'

type Props = {
  label: string
  url: string
  text: string
  placeholder?: string
  readFile?: (file: File) => Promise<string>
  children?: ReactNode
}

export default function Draft({ label, url, text, placeholder, readFile, children }: Props) {
  const textarea = useRef<HTMLTextAreaElement>(null)
  const fileInput = useRef<HTMLInputElement>(null)
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState('')

  async function save() {
    setSaving(true)
    setMessage('')
    const response = await fetch(url, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text: textarea.current?.value }),
    }).catch(() => undefined)
    setSaving(false)
    setMessage(response?.ok ? 'Sparat' : 'Det gick inte att spara. Försök igen.')
  }

  async function attach(file: File) {
    if (!readFile || !textarea.current) return
    if (textarea.current.value && !window.confirm('Vill du ersätta texten med filen?')) return
    setSaving(true)
    setMessage('Läser filen …')
    try {
      textarea.current.value = await readFile(file)
      setMessage('Filen är inläst. Kontrollera texten och tryck på Spara.')
    } catch {
      setMessage('Filen kunde inte läsas. Välj en PDF med text, eller en .md- eller .txt-fil.')
    }
    setSaving(false)
  }

  function copy() {
    textarea.current?.select()
    setMessage(document.execCommand('copy') ? 'Kopierat' : 'Det gick inte att kopiera.')
  }

  return (
    <>
      <textarea
        key={text}
        ref={textarea}
        rows={18}
        aria-label={label}
        defaultValue={text}
        placeholder={placeholder}
        readOnly={saving}
        onChange={() => setMessage('')}
      />
      <div className="actions">
        <button type="button" className="button" disabled={saving} onClick={save}>
          Spara
        </button>
        <button type="button" className="button secondary" onClick={copy}>
          Kopiera
        </button>
        {readFile && (
          <>
            <button type="button" className="button secondary" disabled={saving} onClick={() => fileInput.current?.click()}>
              Bifoga fil
            </button>
            <input
              ref={fileInput}
              type="file"
              accept=".pdf,.md,.txt"
              aria-label={`Bifoga fil till ${label}`}
              hidden
              onChange={(event) => {
                const file = event.target.files?.[0]
                if (file) attach(file)
                event.target.value = ''
              }}
            />
          </>
        )}
        {children}
        <span role="status">{message}</span>
      </div>
    </>
  )
}
