import { useEffect, useState } from 'react'
import { formatMeta, getJson, type Job } from './api'
import Match from './Match'

export default function JobDetail({ id }: { id: string }) {
  const [job, setJob] = useState<Job>()
  const [failed, setFailed] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    getJson<Job>(`/api/jobs/${encodeURIComponent(id)}`, controller.signal)
      .then(setJob)
      .catch(() => !controller.signal.aborted && setFailed(true))
    return () => controller.abort()
  }, [id])

  return (
    <article>
      <a className="back" href="#">
        ← Alla jobb
      </a>
      {failed && <p role="alert">Jobbet kunde inte hämtas.</p>}
      {!job && !failed && <p className="muted">Hämtar jobbet …</p>}
      {job && (
        <>
          <h2>{job.title}</h2>
          <p className="muted">{formatMeta(job)}</p>
          <a className="button" href={job.url} target="_blank" rel="noreferrer">
            Öppna hos Arbetsförmedlingen
          </a>
          <Match job={job} />
          <div className="description">
            {job.description.split('\n').map((line, index) => (
              <p key={index}>{line}</p>
            ))}
          </div>
        </>
      )}
    </article>
  )
}
