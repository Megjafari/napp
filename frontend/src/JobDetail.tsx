import { useEffect, useState } from 'react'
import { formatMeta, getJson, type Job } from './api'
import Apply from './Apply'
import Letter from './Letter'
import Match from './Match'

export default function JobDetail({ id }: { id: string }) {
  const [job, setJob] = useState<Job>()
  const [failed, setFailed] = useState(false)
  const [version, setVersion] = useState(0)
  const writing = job?.letter === null && job.letterRequestedAt !== null

  useEffect(() => {
    const controller = new AbortController()
    getJson<Job>(`/api/jobs/${encodeURIComponent(id)}`, controller.signal)
      .then(setJob)
      .catch(() => !controller.signal.aborted && setFailed(true))
    return () => controller.abort()
  }, [id, version])

  useEffect(() => {
    if (!writing) return
    const timer = setInterval(() => setVersion((current) => current + 1), 5000)
    return () => clearInterval(timer)
  }, [writing])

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
          <Apply job={job} onChanged={() => setVersion((current) => current + 1)} />
          <Letter job={job} onRequested={() => setVersion((current) => current + 1)} />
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
