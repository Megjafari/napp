import { useEffect, useState } from 'react'
import { getJson, type Job } from './api'

function Line({ text }: { text: string }) {
  if (text.startsWith('### ')) return <h3>{text.slice(4)}</h3>
  if (text.startsWith('## ')) return <h2>{text.slice(3)}</h2>
  if (text.startsWith('# ')) return <h1>{text.slice(2)}</h1>
  if (text.startsWith('- ')) return <p className="bullet">{text.slice(2)}</p>
  return <p>{text}</p>
}

export default function PrintPage({ kind, id }: { kind: 'cv' | 'brev'; id: string }) {
  const [job, setJob] = useState<Job>()
  const [failed, setFailed] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    getJson<Job>(`/api/jobs/${encodeURIComponent(id)}`, controller.signal)
      .then(setJob)
      .catch(() => !controller.signal.aborted && setFailed(true))
    return () => controller.abort()
  }, [id])

  useEffect(() => {
    if (!job) return
    document.title = `${kind === 'cv' ? 'CV' : 'Personligt brev'} - ${job.employer}`
    return () => {
      document.title = 'Napp'
    }
  }, [job, kind])

  const text = (kind === 'cv' ? job?.cv : job?.letter) ?? ''

  return (
    <div className="print-page">
      <div className="actions no-print">
        <a className="button secondary" href={`#${id}`}>
          Tillbaka
        </a>
        <button type="button" className="button" disabled={!text} onClick={() => window.print()}>
          Spara som PDF
        </button>
        <span role="status">{failed ? 'Kunde inte hämtas. Ladda om sidan.' : 'Välj Spara som PDF i utskriftsrutan.'}</span>
      </div>
      <div className={`paper ${kind}`}>
        {text
          .split('\n')
          .filter((line) => line.trim())
          .map((line, index) => (
            <Line key={index} text={line.trim()} />
          ))}
      </div>
    </div>
  )
}
