import { useState, useRef, type ReactNode } from 'react'

type Props = {
  label: string
  url: string
  text: string
  placeholder?: string
  onSaved?: () => void
  children?: ReactNode
}

export default function Draft({ label, url, text, placeholder, onSaved, children }: Props) {
  const textarea = useRef<HTMLTextAreaElement>(null)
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
    if (response?.ok) onSaved?.()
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
        onChange={() => setMessage('')}
      />
      <div className="actions">
        <button type="button" className="button" disabled={saving} onClick={save}>
          Spara
        </button>
        <button type="button" className="button secondary" onClick={copy}>
          Kopiera
        </button>
        {children}
        <span role="status">{message}</span>
      </div>
    </>
  )
}
