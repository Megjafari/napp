export type JobSummary = {
  id: number
  title: string
  employer: string
  city: string | null
  publishedAt: string
  matchScore: number | null
  isSelected: boolean
  hasLetter: boolean
  appliedAt: string | null
  status: Status | null
}

export type Job = JobSummary & {
  description: string
  url: string
  applyUrl: string | null
  applyEmail: string | null
  matchedAt: string | null
  letterRequestedAt: string | null
  letter: string | null
  cv: string | null
  seniorQuote: string | null
  requirements: Requirement[]
  statusHistory: { status: Status; at: string }[]
}

export const statuses = {
  applied: 'Sökt',
  interview: 'Intervju',
  offer: 'Erbjudande',
  rejected: 'Avslag',
}

export type Status = keyof typeof statuses

export type Requirement = {
  name: string
  quote: string
  isRequired: boolean
  profileLine: string | null
}

export type SearchStatus = {
  isRunning: boolean
  matched: number
  total: number
}

export type SearchFilter = {
  regions: string[]
  includeRemote: boolean
}

export type Cv = {
  language: string
  text: string
  fileName: string | null
}

export type Profile = {
  content: string
}

export async function getJson<T>(url: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch(url, { signal })
  if (!response.ok) throw new Error(`${response.status}`)
  return response.json()
}

export function formatMeta(job: JobSummary) {
  const date = new Date(job.publishedAt).toLocaleDateString('sv-SE', { day: 'numeric', month: 'short' })
  return [job.employer, job.city, date].filter(Boolean).join(' · ')
}
