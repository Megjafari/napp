export type JobSummary = {
  id: number
  title: string
  employer: string
  city: string | null
  publishedAt: string
}

export type Job = JobSummary & {
  description: string
  url: string
}

export type Profile = {
  content: string
}

export async function getJson<T>(url: string, signal: AbortSignal): Promise<T> {
  const response = await fetch(url, { signal })
  if (!response.ok) throw new Error(`${response.status}`)
  return response.json()
}

export function formatMeta(job: JobSummary) {
  const date = new Date(job.publishedAt).toLocaleDateString('sv-SE', { day: 'numeric', month: 'short' })
  return [job.employer, job.city, date].filter(Boolean).join(' · ')
}
