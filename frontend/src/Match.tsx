import type { Job } from './api'

export default function Match({ job }: { job: Job }) {
  if (!job.matchedAt) return null
  if (job.matchScore === null) return <p className="muted match">AI:n hittade för få krav för att kunna ge poäng.</p>

  const met = job.requirements.filter((requirement) => requirement.profileLine)

  return (
    <section className="match">
      <h3>{job.matchScore} % match</h3>
      <p>
        Du uppfyller {met.length} av {job.requirements.length} krav.
      </p>
      {job.seniorQuote && <p>Söker troligen någon mer erfaren: ”{job.seniorQuote}”</p>}
      <ul>
        {job.requirements.map((requirement, index) => (
          <li key={index}>
            <strong>
              {requirement.profileLine ? '✓' : '✗'} {requirement.name}
              {!requirement.isRequired && ' (meriterande)'}
            </strong>
            <span className="muted">Annonsen: ”{requirement.quote}”</span>
            <span className="muted">
              {requirement.profileLine ? `Din profil: ”${requirement.profileLine}”` : 'Finns inte i din profil'}
            </span>
          </li>
        ))}
      </ul>
    </section>
  )
}
